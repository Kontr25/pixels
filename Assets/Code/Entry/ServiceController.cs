using System;
using System.Collections.Generic;
using System.Threading;
using Game.Economy;
using Game.Host;
using Game.Shop;
using Game.ShopView;
using StarterKit.Tooltips;
using UnityEngine;

namespace Game.Entry
{
    /// <summary>
    /// Контроллер обслуживания одного гостя: связывает чистую модель <see cref="ServiceSession"/>
    /// с экраном <see cref="ShopDayView"/>, проигрывателем сцен <see cref="GameHost"/>,
    /// контроллером магазина ресурсов <see cref="ResourceShopController"/> и швом <see cref="ICraftMode"/>.
    /// При отмене возвращает пустой итог без начисления наград, штрафов и списания рецепта.
    /// </summary>
    public sealed class ServiceController
    {
        /// <summary>
        /// Хозяин игры для запуска сцен, чтения состояния и валют.
        /// </summary>
        private readonly GameHost _host;

        /// <summary>
        /// Каталог ингредиентов экономики для расчёта нехватки и тупика.
        /// </summary>
        private readonly IngredientCatalog _ingredientCatalog;

        /// <summary>
        /// Конфиг экономики для учёта курсов обмена при проверке тупика.
        /// </summary>
        private readonly EconomyConfig _economyConfig;

        /// <summary>
        /// Каталог вида ингредиентов для ключей названий в подсказках рецепта.
        /// </summary>
        private readonly IngredientLookCatalog _ingredientLooks;

        /// <summary>
        /// Контроллер всплывающего окна магазина ресурсов и обмена валют.
        /// </summary>
        private readonly ResourceShopController _resourceShopController;

        /// <summary>
        /// Источник случайных чисел для выбора сцен и реплик ухода.
        /// </summary>
        private readonly System.Random _random;

        /// <summary>
        /// Создаёт контроллер обслуживания.
        /// </summary>
        public ServiceController(
            GameHost host,
            IngredientCatalog ingredientCatalog,
            EconomyConfig economyConfig,
            IngredientLookCatalog ingredientLooks,
            ResourceShopController resourceShopController,
            System.Random random)
        {
            _host = host != null ? host : throw new ArgumentNullException(nameof(host));
            _ingredientCatalog = ingredientCatalog;
            _economyConfig = economyConfig;
            _ingredientLooks = ingredientLooks;
            _resourceShopController = resourceShopController
                ?? throw new ArgumentNullException(nameof(resourceShopController));
            _random = random ?? new System.Random();
        }

        /// <summary>
        /// Проводит один полный визит гостя и возвращает неизменяемый <see cref="ServiceOutcome"/>
        /// или пусто, если визит был прерван (выход в главное меню).
        /// </summary>
        public async Awaitable<ServiceOutcome> RunVisitAsync(
            PlannedVisit visit,
            CampaignConfig campaignConfig,
            int biomeIndex,
            int dayIndex,
            ShopDayView view,
            ICraftMode craftMode,
            CancellationToken cancellationToken)
        {
            var session = new ServiceSession(visit.Order, visit.Guest, campaignConfig, _random);

            void SyncMood()
            {
                if (!cancellationToken.IsCancellationRequested)
                    view.SetMood(session.Mood, session.MoodMax);
            }

            session.StateChanged += SyncMood;
            view.ShowGuest(visit.Guest.Id, visit.SkinId);
            view.SetMood(session.Mood, session.MoodMax);

            try
            {
                if (!await RunDialogAsync(session, visit, campaignConfig, view, cancellationToken))
                    return null;

                if (session.Phase == ServicePhase.Refused)
                    return session.Outcome;

                if (!await RunHypothesesAsync(session, view, cancellationToken))
                    return null;

                if (session.Phase == ServicePhase.ProductSelection)
                {
                    if (!await RunProductsAsync(session, biomeIndex, dayIndex, view, cancellationToken))
                        return null;
                }

                if (session.Phase == ServicePhase.Crafting)
                {
                    if (!await RunCraftAsync(session, biomeIndex, dayIndex, craftMode, cancellationToken))
                        return null;
                }

                if (session.Phase == ServicePhase.Reaction)
                {
                    if (!await RunReactionAsync(session, view, cancellationToken))
                        return null;
                }

                return cancellationToken.IsCancellationRequested ? null : session.Outcome;
            }
            finally
            {
                session.StateChanged -= SyncMood;
                _resourceShopController.Close();
                TooltipController.HideAll();
            }
        }

        /// <summary>
        /// Проводит фазу диалога: сбрасывает переменную отказа, играет сцену или показывает заглушку.
        /// </summary>
        private async Awaitable<bool> RunDialogAsync(
            ServiceSession session,
            PlannedVisit visit,
            CampaignConfig campaignConfig,
            ShopDayView view,
            CancellationToken cancellationToken)
        {
            _host.WriteSceneVariable(new SceneVariable(
                campaignConfig.RefuseVariableName,
                SceneVariableKind.Flag,
                bool.FalseString));

            if (!string.IsNullOrWhiteSpace(visit.Order.DialogScene))
            {
                view.HidePanels();
                var completed = await _host.PlayScene(visit.Order.DialogScene);

                if (!completed || cancellationToken.IsCancellationRequested)
                    return false;

                var refused = ReadRefuseFlag(campaignConfig.RefuseVariableName);
                session.CompleteDialog(refused);
                return true;
            }

            var completion = new AwaitableCompletionSource<bool?>();

            void OnContinue() => completion.TrySetResult(false);
            void OnRefuse() => completion.TrySetResult(true);

            view.DialogContinueClicked += OnContinue;
            view.DialogRefuseClicked += OnRefuse;
            view.ShowDialogStub(visit.Guest.Id, visit.SkinId, visit.Order.CanRefuse);

            try
            {
                using (cancellationToken.Register(() => completion.TrySetResult(null)))
                {
                    var refusedChoice = await completion.Awaitable;

                    if (!refusedChoice.HasValue || cancellationToken.IsCancellationRequested)
                        return false;

                    session.CompleteDialog(refusedChoice.Value);
                    return true;
                }
            }
            finally
            {
                view.DialogContinueClicked -= OnContinue;
                view.DialogRefuseClicked -= OnRefuse;
            }
        }

        /// <summary>
        /// Проводит этап 1 дедукции (выбор и подтверждение гипотезы) до перехода к товарам или ухода гостя.
        /// </summary>
        private async Awaitable<bool> RunHypothesesAsync(
            ServiceSession session,
            ShopDayView view,
            CancellationToken cancellationToken)
        {
            var phaseDone = new AwaitableCompletionSource<bool>();

            void Refresh()
            {
                if (cancellationToken.IsCancellationRequested)
                    return;

                if (session.Phase != ServicePhase.HypothesisSelection)
                {
                    phaseDone.TrySetResult(true);
                    return;
                }

                var items = BuildHypothesisViewData(session);
                view.ShowHypotheses(items, session.SelectedHypothesisIndex >= 0);
            }

            void OnSlotClicked(int index) => session.SelectHypothesis(index);
            void OnConfirmClicked() => session.ConfirmHypothesis();

            session.StateChanged += Refresh;
            view.HypothesisSlotClicked += OnSlotClicked;
            view.HypothesisConfirmClicked += OnConfirmClicked;
            Refresh();

            try
            {
                using (cancellationToken.Register(() => phaseDone.TrySetResult(false)))
                {
                    var completed = await phaseDone.Awaitable;
                    return completed && !cancellationToken.IsCancellationRequested;
                }
            }
            finally
            {
                session.StateChanged -= Refresh;
                view.HypothesisSlotClicked -= OnSlotClicked;
                view.HypothesisConfirmClicked -= OnConfirmClicked;
            }
        }

        /// <summary>
        /// Проводит этап 2 дедукции (выбор товара с проверкой ингредиентов, докупкой и защитой от тупика).
        /// </summary>
        private async Awaitable<bool> RunProductsAsync(
            ServiceSession session,
            int biomeIndex,
            int dayIndex,
            ShopDayView view,
            CancellationToken cancellationToken)
        {
            var phaseDone = new AwaitableCompletionSource<bool>();

            void Refresh()
            {
                if (cancellationToken.IsCancellationRequested)
                    return;

                if (session.Phase != ServicePhase.ProductSelection)
                {
                    _resourceShopController.Close();
                    TooltipController.HideAll();
                    phaseDone.TrySetResult(true);
                    return;
                }

                var inventory = ReadInventory();
                var items = BuildProductViewData(session, inventory);
                var isDeadlock = IsDeadlock(session, inventory, biomeIndex, dayIndex);
                view.ShowProducts(items, isDeadlock);
            }

            void OnCurrenciesChanged(int coins, int lust) => Refresh();

            void OnSlotClicked(int index)
            {
                if (session.Phase != ServicePhase.ProductSelection)
                    return;

                if (index < 0 || index >= session.ActiveProducts.Count)
                    return;

                if (ContainsIndex(session.RejectedProductIndices, index))
                    return;

                var option = session.ActiveProducts[index];
                var effectiveAmounts = ExtractEffectiveRecipeAmounts(option);
                var inventory = ReadInventory();

                if (!RecipeEconomyRules.HasIngredients(effectiveAmounts, inventory))
                {
                    TooltipController.HideAll();
                    _resourceShopController.OpenForMissingIngredients(effectiveAmounts, biomeIndex, dayIndex);
                    return;
                }

                _resourceShopController.Close();
                session.SelectProduct(index);
            }

            void OnResourceShopClicked()
            {
                if (session.Phase != ServicePhase.ProductSelection)
                    return;

                TooltipController.HideAll();
                _resourceShopController.Open(biomeIndex, dayIndex);
            }

            void OnReleaseGuestClicked()
            {
                if (session.Phase != ServicePhase.ProductSelection)
                    return;

                var inventory = ReadInventory();

                if (!IsDeadlock(session, inventory, biomeIndex, dayIndex))
                    return;

                _resourceShopController.Close();
                session.FailByNoResources();
            }

            session.StateChanged += Refresh;
            _resourceShopController.InventoryOrCurrenciesChanged += Refresh;
            _host.CurrenciesChanged += OnCurrenciesChanged;
            view.ProductSlotClicked += OnSlotClicked;
            view.ProductResourceShopClicked += OnResourceShopClicked;
            view.ReleaseGuestClicked += OnReleaseGuestClicked;
            Refresh();

            try
            {
                using (cancellationToken.Register(() => phaseDone.TrySetResult(false)))
                {
                    var completed = await phaseDone.Awaitable;
                    return completed && !cancellationToken.IsCancellationRequested;
                }
            }
            finally
            {
                _resourceShopController.Close();
                TooltipController.HideAll();
                session.StateChanged -= Refresh;
                _resourceShopController.InventoryOrCurrenciesChanged -= Refresh;
                _host.CurrenciesChanged -= OnCurrenciesChanged;
                view.ProductSlotClicked -= OnSlotClicked;
                view.ProductResourceShopClicked -= OnResourceShopClicked;
                view.ReleaseGuestClicked -= OnReleaseGuestClicked;
            }
        }

        /// <summary>
        /// Запускает режим изготовления товара через шов <see cref="ICraftMode"/> и передаёт результат в сессию.
        /// </summary>
        private async Awaitable<bool> RunCraftAsync(
            ServiceSession session,
            int biomeIndex,
            int dayIndex,
            ICraftMode craftMode,
            CancellationToken cancellationToken)
        {
            var option = session.ChosenProductOption;
            var effectiveRecipe = option.Product.GetEffectiveRecipe(option.VariantId);
            var request = new CraftRequest(
                option.Product.Id,
                option.VariantId,
                effectiveRecipe,
                ct => _resourceShopController.OpenAndWaitClosedAsync(biomeIndex, dayIndex, ct));

            var result = await craftMode.Run(request, cancellationToken);
            _resourceShopController.Close();

            if (result.Outcome == CraftOutcomeKind.Cancelled || cancellationToken.IsCancellationRequested)
                return false;

            session.CompleteCraft(result);
            return true;
        }

        /// <summary>
        /// Проигрывает сцену реакции и дополнительный диалог (или сцену/заглушку ухода) и завершает сессию.
        /// </summary>
        private async Awaitable<bool> RunReactionAsync(
            ServiceSession session,
            ShopDayView view,
            CancellationToken cancellationToken)
        {
            var outcome = session.Outcome;
            var isSuccess = outcome.ResultKind == ServiceResultKind.SuccessRegular
                || outcome.ResultKind == ServiceResultKind.SuccessIdeal;

            if (isSuccess)
            {
                if (!string.IsNullOrWhiteSpace(outcome.ReactionScene))
                {
                    view.HidePanels();

                    if (!await _host.PlayScene(outcome.ReactionScene) || cancellationToken.IsCancellationRequested)
                        return false;
                }
                else
                {
                    var kind = outcome.ResultKind == ServiceResultKind.SuccessIdeal
                        ? ReactionStubKind.SuccessIdeal
                        : ReactionStubKind.SuccessRegular;

                    if (!await WaitReactionStubAsync(view, kind, string.Empty, cancellationToken))
                        return false;
                }

                if (!string.IsNullOrWhiteSpace(outcome.ExtraDialogScene))
                {
                    view.HidePanels();

                    if (!await _host.PlayScene(outcome.ExtraDialogScene) || cancellationToken.IsCancellationRequested)
                        return false;
                }
            }
            else if (!string.IsNullOrWhiteSpace(outcome.LeaveScene))
            {
                view.HidePanels();

                if (!await _host.PlayScene(outcome.LeaveScene) || cancellationToken.IsCancellationRequested)
                    return false;
            }
            else
            {
                if (!await WaitReactionStubAsync(view, ReactionStubKind.Failure, outcome.LeaveTextKey, cancellationToken))
                    return false;
            }

            if (cancellationToken.IsCancellationRequested)
                return false;

            session.CompleteReaction();
            return true;
        }

        /// <summary>
        /// Показывает панель-заглушку реакции или ухода и ждёт нажатия «Продолжить» или отмены.
        /// </summary>
        private static async Awaitable<bool> WaitReactionStubAsync(
            ShopDayView view,
            ReactionStubKind kind,
            string messageKey,
            CancellationToken cancellationToken)
        {
            var completion = new AwaitableCompletionSource<bool>();

            void OnContinue() => completion.TrySetResult(true);

            view.ReactionContinueClicked += OnContinue;
            view.ShowReactionStub(kind, messageKey);

            try
            {
                using (cancellationToken.Register(() => completion.TrySetResult(false)))
                {
                    var completed = await completion.Awaitable;
                    return completed && !cancellationToken.IsCancellationRequested;
                }
            }
            finally
            {
                view.ReactionContinueClicked -= OnContinue;
            }
        }

        /// <summary>
        /// Читает подключённую секцию склада из хозяина игры.
        /// </summary>
        private InventorySection ReadInventory()
        {
            return _host.ReadSection<InventorySection, InventorySection>(section => section);
        }

        /// <summary>
        /// Читает булеву переменную отказа из проигрывателя сцен. Отсутствующая или небулева переменная считается ложью.
        /// </summary>
        private bool ReadRefuseFlag(string variableName)
        {
            if (!_host.TryReadSceneVariable(variableName, out var variable))
                return false;

            return variable.Kind == SceneVariableKind.Flag
                && bool.TryParse(variable.Value, out var flag)
                && flag;
        }

        /// <summary>
        /// Проверяет ресурсный тупик для всех не отброшенных товаров на столе (Inv-7).
        /// </summary>
        private bool IsDeadlock(
            ServiceSession session,
            InventorySection inventory,
            int biomeIndex,
            int dayIndex)
        {
            var options = session.ActiveProducts;
            var rejected = session.RejectedProductIndices;
            var nonRejectedRecipes = new List<IReadOnlyList<IngredientAmount>>(options.Count);

            for (var index = 0; index < options.Count; index++)
            {
                if (ContainsIndex(rejected, index))
                    continue;

                nonRejectedRecipes.Add(ExtractEffectiveRecipeAmounts(options[index]));
            }

            return RecipeEconomyRules.IsNoResourcesDeadlock(
                nonRejectedRecipes,
                _ingredientCatalog,
                _economyConfig,
                inventory,
                biomeIndex,
                dayIndex,
                _host.Coins,
                _host.Lust);
        }

        /// <summary>
        /// Преобразует состояние гипотез модели в данные отображения слотов вида.
        /// </summary>
        private static List<HypothesisSlotViewData> BuildHypothesisViewData(ServiceSession session)
        {
            var hypotheses = session.Order.Hypotheses;
            var items = new List<HypothesisSlotViewData>(hypotheses.Count);
            var rejected = session.RejectedHypothesisIndices;

            for (var index = 0; index < hypotheses.Count; index++)
            {
                var state = ContainsIndex(rejected, index)
                    ? HypothesisSlotState.Rejected
                    : session.SelectedHypothesisIndex == index
                        ? HypothesisSlotState.Selected
                        : HypothesisSlotState.Available;
                items.Add(new HypothesisSlotViewData(hypotheses[index].TextKey, state));
            }

            return items;
        }

        /// <summary>
        /// Преобразует активные товары модели в данные отображения слотов с учётом нехватки ингредиентов (Inv-9)
        /// и строк рецепта для всплывающей подсказки.
        /// </summary>
        private List<ProductSlotViewData> BuildProductViewData(
            ServiceSession session,
            InventorySection inventory)
        {
            var options = session.ActiveProducts;
            var items = new List<ProductSlotViewData>(options.Count);
            var rejected = session.RejectedProductIndices;

            for (var index = 0; index < options.Count; index++)
            {
                var option = options[index];
                var effectiveAmounts = ExtractEffectiveRecipeAmounts(option);
                ProductSlotState state;

                if (ContainsIndex(rejected, index))
                    state = ProductSlotState.Rejected;
                else if (!RecipeEconomyRules.HasIngredients(effectiveAmounts, inventory))
                    state = ProductSlotState.InsufficientIngredients;
                else
                    state = ProductSlotState.Available;

                var recipeLines = BuildRecipeLines(effectiveAmounts, inventory);
                items.Add(new ProductSlotViewData(option.Product.Id, state, option.VariantId, recipeLines));
            }

            return items;
        }

        /// <summary>
        /// Собирает строки состава рецепта с локализованными ключами названий и остатками для подсказки.
        /// </summary>
        private IReadOnlyList<ProductRecipeLineViewData> BuildRecipeLines(
            IReadOnlyList<IngredientAmount> recipe,
            InventorySection inventory)
        {
            if (recipe == null || recipe.Count == 0)
                return Array.Empty<ProductRecipeLineViewData>();

            var lines = new List<ProductRecipeLineViewData>(recipe.Count);

            for (var index = 0; index < recipe.Count; index++)
            {
                var item = recipe[index];
                var nameKey = _ingredientLooks != null && _ingredientLooks.TryGetEntry(item.IngredientId, out var look)
                    ? look.NameKey
                    : item.IngredientId;
                var inStock = inventory != null ? inventory.CountOf(item.IngredientId) : 0;
                lines.Add(new ProductRecipeLineViewData(nameKey, inStock, item.Amount));
            }

            return lines;
        }

        /// <summary>
        /// Переводит итоговый рецепт опции товара в формат пар экономики <see cref="IngredientAmount"/>.
        /// </summary>
        private static List<IngredientAmount> ExtractEffectiveRecipeAmounts(OrderProductOption option)
        {
            var recipe = option.Product.GetEffectiveRecipe(option.VariantId);
            var amounts = new List<IngredientAmount>(recipe.Count);

            for (var index = 0; index < recipe.Count; index++)
            {
                var line = recipe[index];

                if (line != null && !string.IsNullOrWhiteSpace(line.IngredientId) && line.Amount > 0)
                    amounts.Add(new IngredientAmount(line.IngredientId, line.Amount));
            }

            return amounts;
        }

        /// <summary>
        /// Проверяет, входит ли индекс в коллекцию отброшенных вариантов.
        /// </summary>
        private static bool ContainsIndex(IReadOnlyCollection<int> collection, int target)
        {
            foreach (var index in collection)
                if (index == target)
                    return true;

            return false;
        }
    }
}
