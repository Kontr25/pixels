using System;
using System.Collections.Generic;
using System.Threading;
using Game.Economy;
using Game.Host;
using Game.Modifiers;
using Game.Shop;
using Game.ShopView;
using StarterKit.Tooltips;
using UnityEngine;

namespace Game.Entry
{
    /// <summary>
    /// Контроллер обслуживания одного гостя: собирает модификаторы визита, ведёт чистые модели
    /// <see cref="ServiceSession"/> и <see cref="ServiceTimer"/>, связывает их с экраном <see cref="ShopDayView"/>,
    /// проигрывателем сцен <see cref="GameHost"/>, магазином ресурсов и швом <see cref="ICraftMode"/>.
    /// При отмене дня возвращает пустой итог без начисления наград, штрафов и списания рецепта.
    /// </summary>
    public sealed class ServiceController
    {
        /// <summary>
        /// Хозяин игры для запуска и прерывания сцен, проверки паузы, чтения состояния и валют.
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
        /// Реестр активных источников модификаторов параметров визита.
        /// </summary>
        private readonly VisitModifierRegistry _modifierRegistry;

        /// <summary>
        /// Опциональный контроллер гардероба Хорни для чтения текущего надетого облика.
        /// </summary>
        private readonly WardrobeController _wardrobeController;

        /// <summary>
        /// Создаёт контроллер обслуживания.
        /// </summary>
        public ServiceController(
            GameHost host,
            IngredientCatalog ingredientCatalog,
            EconomyConfig economyConfig,
            IngredientLookCatalog ingredientLooks,
            ResourceShopController resourceShopController,
            System.Random random,
            VisitModifierRegistry modifierRegistry = null,
            WardrobeController wardrobeController = null)
        {
            _host = host != null ? host : throw new ArgumentNullException(nameof(host));
            _ingredientCatalog = ingredientCatalog;
            _economyConfig = economyConfig;
            _ingredientLooks = ingredientLooks;
            _resourceShopController = resourceShopController
                ?? throw new ArgumentNullException(nameof(resourceShopController));
            _random = random ?? new System.Random();
            _modifierRegistry = modifierRegistry ?? new VisitModifierRegistry();
            _wardrobeController = wardrobeController;
        }

        /// <summary>
        /// Проводит один полный визит гостя с расчётом модификаторов и таймером обслуживания.
        /// Возвращает неизменяемый <see cref="ServiceOutcome"/> или пусто, если визит прерван выходом в меню.
        /// </summary>
        public async Awaitable<ServiceOutcome> RunVisitAsync(
            PlannedVisit visit,
            CampaignConfig campaignConfig,
            BiomeConfig biomeConfig,
            int biomeIndex,
            string dayId,
            int dayIndex,
            ShopDayView view,
            ICraftMode craftMode,
            CancellationToken exitToken)
        {
            if (exitToken.IsCancellationRequested)
                return null;

            var horneySkinId = _wardrobeController != null ? _wardrobeController.EquippedSkinId : string.Empty;
            var horneyOutfitId = _wardrobeController != null ? _wardrobeController.EquippedOutfitId : string.Empty;
            var parameters = BuildVisitParameters(
                visit,
                campaignConfig,
                biomeConfig,
                biomeIndex,
                dayId,
                dayIndex,
                horneySkinId,
                horneyOutfitId);
            var preferenceFlags = GuestPreferenceModifierSource.Evaluate(
                campaignConfig,
                visit.Guest,
                visit.Order,
                horneySkinId,
                horneyOutfitId);
            AppearanceSceneVariablesSync.WriteAppearance(_host, campaignConfig, horneySkinId, horneyOutfitId);
            AppearanceSceneVariablesSync.WritePreferenceFlags(
                _host,
                campaignConfig,
                preferenceFlags.HasGreenFlag,
                preferenceFlags.HasRedFlag);

            var session = new ServiceSession(visit.Order, visit.Guest, campaignConfig, parameters, _random);
            var timer = new ServiceTimer(
                parameters.HasTimer,
                parameters.ServiceTimeSeconds,
                campaignConfig.MaxTimerTickDeltaSeconds);

            using var timeoutCts = new CancellationTokenSource();
            using var phaseCts = CancellationTokenSource.CreateLinkedTokenSource(exitToken, timeoutCts.Token);
            var timeoutToken = timeoutCts.Token;
            var phaseToken = phaseCts.Token;

            void OnSessionStateChanged()
            {
                if (!exitToken.IsCancellationRequested)
                    view.SetMood(session.Mood, session.MoodMax);

                if (!IsTimedPhase(session.Phase))
                {
                    timer.Stop();

                    if (!exitToken.IsCancellationRequested)
                        view.HideTimer();
                }
            }

            void OnFrameTicked(float deltaSeconds)
            {
                if (exitToken.IsCancellationRequested
                    || _host.IsPaused
                    || !timer.IsRunning
                    || !IsTimedPhase(session.Phase))
                {
                    return;
                }

                timer.Tick(deltaSeconds);

                if (timer.IsRunning && !exitToken.IsCancellationRequested)
                    view.SetTimer(timer.Remaining, timer.TotalDuration);
            }

            void OnTimerExpired()
            {
                timer.Stop();
                _resourceShopController.Close();
                TooltipController.HideAll();

                if (!exitToken.IsCancellationRequested)
                    view.HideTimer();

                if (!session.FailByTimeout())
                    return;

                if (!timeoutCts.IsCancellationRequested)
                    timeoutCts.Cancel();
            }

            session.StateChanged += OnSessionStateChanged;
            timer.Expired += OnTimerExpired;
            view.FrameTicked += OnFrameTicked;
            view.ShowGuest(visit.Guest.Id, visit.SkinId);
            view.SetMood(session.Mood, session.MoodMax);

            if (timer.IsEnabled)
            {
                timer.Start();
                view.SetTimer(timer.Remaining, timer.TotalDuration);
            }
            else
            {
                view.HideTimer();
            }

            try
            {
                if (!await RunDialogAsync(session, visit, campaignConfig, view, exitToken, timeoutToken, phaseToken))
                    return null;

                if (session.Phase == ServicePhase.Refused)
                    return exitToken.IsCancellationRequested ? null : session.Outcome;

                if (session.Phase == ServicePhase.HypothesisSelection)
                {
                    if (!await RunHypothesesAsync(session, view, exitToken, timeoutToken, phaseToken))
                        return null;
                }

                if (session.Phase == ServicePhase.ProductSelection)
                {
                    if (!await RunProductsAsync(session, parameters, biomeIndex, dayIndex, view, exitToken, timeoutToken, phaseToken))
                        return null;
                }

                if (session.Phase == ServicePhase.Crafting)
                {
                    if (!await RunCraftAsync(session, parameters, biomeIndex, dayIndex, craftMode, exitToken, timeoutToken, phaseToken))
                        return null;
                }

                if (session.Phase == ServicePhase.Reaction)
                {
                    timer.Stop();

                    if (!exitToken.IsCancellationRequested)
                        view.HideTimer();

                    if (!await RunReactionAsync(session, view, exitToken))
                        return null;
                }

                return exitToken.IsCancellationRequested ? null : session.Outcome;
            }
            finally
            {
                timer.Stop();
                view.FrameTicked -= OnFrameTicked;
                timer.Expired -= OnTimerExpired;
                session.StateChanged -= OnSessionStateChanged;

                if (!exitToken.IsCancellationRequested)
                    view.HideTimer();

                _resourceShopController.Close();
                _wardrobeController?.Close();
                TooltipController.HideAll();
                AppearanceSceneVariablesSync.ResetPreferenceFlags(_host, campaignConfig);
            }
        }

        /// <summary>
        /// Собирает модификаторы из конфига визита и реестра источников и рассчитывает снимок параметров визита.
        /// </summary>
        private VisitParameters BuildVisitParameters(
            PlannedVisit visit,
            CampaignConfig campaignConfig,
            BiomeConfig biomeConfig,
            int biomeIndex,
            string dayId,
            int dayIndex,
            string horneySkinId,
            string horneyOutfitId)
        {
            var context = new VisitModifierContext(
                biomeConfig != null ? biomeConfig.BiomeId : string.Empty,
                biomeIndex,
                dayId ?? string.Empty,
                dayIndex,
                visit.Guest.Id,
                visit.SkinId,
                visit.Order.Id,
                visit.ScriptedVisitId,
                horneySkinId,
                horneyOutfitId);
            var modifiers = new List<ModifierEntry>();
            var configSource = new VisitConfigModifierSource(visit);
            configSource.CollectModifiers(context, modifiers);
            _modifierRegistry.CollectAll(context, modifiers);
            return VisitParametersCalculator.Calculate(campaignConfig, biomeConfig, visit, modifiers);
        }

        /// <summary>
        /// Проверяет, относится ли фаза обслуживания к активным фазам хода таймера.
        /// </summary>
        private static bool IsTimedPhase(ServicePhase phase)
        {
            return phase == ServicePhase.Dialog
                || phase == ServicePhase.HypothesisSelection
                || phase == ServicePhase.ProductSelection
                || phase == ServicePhase.Crafting;
        }

        /// <summary>
        /// Проводит фазу диалога: сбрасывает переменную отказа, играет сцену или показывает заглушку,
        /// при таймауте прерывает активную сцену через <see cref="GameHost.InterruptSceneAsync"/> без сброса переменных.
        /// </summary>
        private async Awaitable<bool> RunDialogAsync(
            ServiceSession session,
            PlannedVisit visit,
            CampaignConfig campaignConfig,
            ShopDayView view,
            CancellationToken exitToken,
            CancellationToken timeoutToken,
            CancellationToken phaseToken)
        {
            _host.WriteSceneVariable(new SceneVariable(
                campaignConfig.RefuseVariableName,
                SceneVariableKind.Flag,
                bool.FalseString));

            if (!string.IsNullOrWhiteSpace(visit.Order.DialogScene))
            {
                view.HidePanels();
                Awaitable interruptAwaitable = null;

                using (timeoutToken.Register(() => interruptAwaitable = _host.InterruptSceneAsync()))
                {
                    var completed = await _host.PlayScene(visit.Order.DialogScene);

                    if (interruptAwaitable != null)
                        await interruptAwaitable;

                    if (exitToken.IsCancellationRequested)
                        return false;

                    if (timeoutToken.IsCancellationRequested)
                        return true;

                    if (!completed)
                        return false;
                }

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
                using (phaseToken.Register(() => completion.TrySetResult(null)))
                {
                    var refusedChoice = await completion.Awaitable;

                    if (exitToken.IsCancellationRequested)
                        return false;

                    if (timeoutToken.IsCancellationRequested)
                        return true;

                    if (!refusedChoice.HasValue)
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
        /// Проводит этап 1 дедукции (выбор и подтверждение гипотезы) до перехода к товарам, ухода или таймаута.
        /// </summary>
        private async Awaitable<bool> RunHypothesesAsync(
            ServiceSession session,
            ShopDayView view,
            CancellationToken exitToken,
            CancellationToken timeoutToken,
            CancellationToken phaseToken)
        {
            var phaseDone = new AwaitableCompletionSource<bool>();

            void Refresh()
            {
                if (exitToken.IsCancellationRequested)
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
                using (phaseToken.Register(() => phaseDone.TrySetResult(false)))
                {
                    var completed = await phaseDone.Awaitable;

                    if (exitToken.IsCancellationRequested)
                        return false;

                    if (timeoutToken.IsCancellationRequested)
                        return true;

                    return completed;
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
        /// Проводит этап 2 дедукции (выбор товара с проверкой ингредиентов по детерминированному рецепту после
        /// множителя расхода без вероятностной экономии, докупкой и защитой от тупика).
        /// </summary>
        private async Awaitable<bool> RunProductsAsync(
            ServiceSession session,
            VisitParameters parameters,
            int biomeIndex,
            int dayIndex,
            ShopDayView view,
            CancellationToken exitToken,
            CancellationToken timeoutToken,
            CancellationToken phaseToken)
        {
            var phaseDone = new AwaitableCompletionSource<bool>();
            var consumptionMultiplier = parameters.ResourceConsumptionMultiplier;

            void Refresh()
            {
                if (exitToken.IsCancellationRequested)
                    return;

                if (session.Phase != ServicePhase.ProductSelection)
                {
                    _resourceShopController.Close();
                    TooltipController.HideAll();
                    phaseDone.TrySetResult(true);
                    return;
                }

                var inventory = ReadInventory();
                var items = BuildProductViewData(session, inventory, consumptionMultiplier);
                var isDeadlock = IsDeadlock(session, inventory, biomeIndex, dayIndex, consumptionMultiplier);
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
                var effectiveAmounts = ExtractEffectiveRecipeAmounts(option, consumptionMultiplier);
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

                if (!IsDeadlock(session, inventory, biomeIndex, dayIndex, consumptionMultiplier))
                    return;

                _resourceShopController.Close();
                session.FailByNoResources();
            }

            session.StateChanged += Refresh;
            _resourceShopController.InventoryOrCurrenciesChanged += Refresh;
            _host.CurrenciesChanged += OnCurrenciesChanged;
            view.ProductSlotClicked += OnSlotClicked;
            view.ResourceShopClicked += OnResourceShopClicked;
            view.ReleaseGuestClicked += OnReleaseGuestClicked;
            view.SetResourceShopAvailable(true);
            Refresh();

            try
            {
                using (phaseToken.Register(() => phaseDone.TrySetResult(false)))
                {
                    var completed = await phaseDone.Awaitable;

                    if (exitToken.IsCancellationRequested)
                        return false;

                    if (timeoutToken.IsCancellationRequested)
                        return true;

                    return completed;
                }
            }
            finally
            {
                _resourceShopController.Close();
                TooltipController.HideAll();
                view.SetResourceShopAvailable(false);
                session.StateChanged -= Refresh;
                _resourceShopController.InventoryOrCurrenciesChanged -= Refresh;
                _host.CurrenciesChanged -= OnCurrenciesChanged;
                view.ProductSlotClicked -= OnSlotClicked;
                view.ResourceShopClicked -= OnResourceShopClicked;
                view.ReleaseGuestClicked -= OnReleaseGuestClicked;
            }
        }

        /// <summary>
        /// Запускает режим изготовления товара через шов <see cref="ICraftMode"/> с передачей параметров расхода
        /// и вероятностной экономии, разделяя отмену по выходу в меню и отмену по таймауту.
        /// </summary>
        private async Awaitable<bool> RunCraftAsync(
            ServiceSession session,
            VisitParameters parameters,
            int biomeIndex,
            int dayIndex,
            ICraftMode craftMode,
            CancellationToken exitToken,
            CancellationToken timeoutToken,
            CancellationToken phaseToken)
        {
            var option = session.ChosenProductOption;
            var effectiveRecipe = option.Product.GetEffectiveRecipe(option.VariantId);
            var request = new CraftRequest(
                option.Product.Id,
                option.VariantId,
                effectiveRecipe,
                ct => _resourceShopController.OpenAndWaitClosedAsync(biomeIndex, dayIndex, ct),
                parameters.ResourceConsumptionMultiplier,
                parameters.FreeIngredientChancePercent);

            var result = await craftMode.Run(request, phaseToken);
            _resourceShopController.Close();

            if (exitToken.IsCancellationRequested)
                return false;

            if (timeoutToken.IsCancellationRequested)
                return true;

            if (result.Outcome == CraftOutcomeKind.Cancelled)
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
            CancellationToken exitToken)
        {
            var outcome = session.Outcome;
            var isSuccess = outcome.ResultKind == ServiceResultKind.SuccessRegular
                || outcome.ResultKind == ServiceResultKind.SuccessIdeal;

            if (isSuccess)
            {
                if (!string.IsNullOrWhiteSpace(outcome.ReactionScene))
                {
                    view.HidePanels();

                    if (!await _host.PlayScene(outcome.ReactionScene) || exitToken.IsCancellationRequested)
                        return false;
                }
                else
                {
                    var kind = outcome.ResultKind == ServiceResultKind.SuccessIdeal
                        ? ReactionStubKind.SuccessIdeal
                        : ReactionStubKind.SuccessRegular;

                    if (!await WaitReactionStubAsync(view, kind, string.Empty, exitToken))
                        return false;
                }

                if (!string.IsNullOrWhiteSpace(outcome.ExtraDialogScene))
                {
                    view.HidePanels();

                    if (!await _host.PlayScene(outcome.ExtraDialogScene) || exitToken.IsCancellationRequested)
                        return false;
                }
            }
            else if (!string.IsNullOrWhiteSpace(outcome.LeaveScene))
            {
                view.HidePanels();

                if (!await _host.PlayScene(outcome.LeaveScene) || exitToken.IsCancellationRequested)
                    return false;
            }
            else
            {
                if (!await WaitReactionStubAsync(view, ReactionStubKind.Failure, outcome.LeaveTextKey, exitToken))
                    return false;
            }

            if (exitToken.IsCancellationRequested)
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
        /// Проверяет ресурсный тупик для всех не отброшенных товаров на столе по детерминированному рецепту (Inv-7).
        /// </summary>
        private bool IsDeadlock(
            ServiceSession session,
            InventorySection inventory,
            int biomeIndex,
            int dayIndex,
            float consumptionMultiplier)
        {
            var options = session.ActiveProducts;
            var rejected = session.RejectedProductIndices;
            var nonRejectedRecipes = new List<IReadOnlyList<IngredientAmount>>(options.Count);

            for (var index = 0; index < options.Count; index++)
            {
                if (ContainsIndex(rejected, index))
                    continue;

                nonRejectedRecipes.Add(ExtractEffectiveRecipeAmounts(options[index], consumptionMultiplier));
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
        /// Преобразует активные товары модели в данные отображения слотов с учётом нехватки ингредиентов
        /// и детерминированного множителя расхода (без вероятностной экономии, Inv-7).
        /// </summary>
        private List<ProductSlotViewData> BuildProductViewData(
            ServiceSession session,
            InventorySection inventory,
            float consumptionMultiplier)
        {
            var options = session.ActiveProducts;
            var items = new List<ProductSlotViewData>(options.Count);
            var rejected = session.RejectedProductIndices;

            for (var index = 0; index < options.Count; index++)
            {
                var option = options[index];
                var effectiveAmounts = ExtractEffectiveRecipeAmounts(option, consumptionMultiplier);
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
        /// Вычисляет детерминированный рецепт опции товара в формате экономики с учётом множителя расхода
        /// и без вероятностной экономии (Inv-7).
        /// </summary>
        private static List<IngredientAmount> ExtractEffectiveRecipeAmounts(
            OrderProductOption option,
            float consumptionMultiplier)
        {
            var recipe = option.Product.GetEffectiveRecipe(option.VariantId);
            var baseAmounts = new List<IngredientAmount>(recipe.Count);

            for (var index = 0; index < recipe.Count; index++)
            {
                var line = recipe[index];

                if (line != null && !string.IsNullOrWhiteSpace(line.IngredientId) && line.Amount > 0)
                    baseAmounts.Add(new IngredientAmount(line.IngredientId, line.Amount));
            }

            return ResourceConsumptionCalculator.CalculateConsumption(
                baseAmounts,
                consumptionMultiplier,
                ResourceRoundingMode.RoundUp);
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
