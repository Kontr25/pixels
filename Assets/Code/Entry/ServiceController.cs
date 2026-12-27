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

        /// <summary>Выбор товара и взаимодействие со складом.</summary>
        private readonly ProductSelection _products;

        /// <summary>Проигрывание диалогов и реакции.</summary>
        private readonly ServiceDialogue _dialogue;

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
            _resourceShopController = resourceShopController
                ?? throw new ArgumentNullException(nameof(resourceShopController));
            _products = new ProductSelection(host, ingredientCatalog, economyConfig, ingredientLooks, _resourceShopController);
            _dialogue = new ServiceDialogue(host);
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
            var session = new ServiceSession(visit.Order, visit.Guest, campaignConfig, parameters, _random);
            using var timing = new ServiceTiming(_host, session, view, _resourceShopController,
                campaignConfig.MaxTimerTickDeltaSeconds, exitToken);
            var timeoutToken = timing.TimeoutToken;
            var phaseToken = timing.PhaseToken;

            try
            {
                AppearanceSceneVariablesSync.WriteAppearance(_host, campaignConfig, horneySkinId, horneyOutfitId);
                AppearanceSceneVariablesSync.WritePreferenceFlags(
                    _host,
                    campaignConfig,
                    preferenceFlags.HasGreenFlag,
                    preferenceFlags.HasRedFlag);
                view.ShowGuest(visit.Guest.Id, visit.SkinId);
                timing.Start();

                if (!await _dialogue.RunDialogAsync(session, visit, campaignConfig, view, exitToken, timeoutToken, phaseToken))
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
                    if (!await _products.RunProductsAsync(session, biomeIndex, dayIndex, view, exitToken, timeoutToken, phaseToken))
                        return null;
                }

                if (session.Phase == ServicePhase.Crafting)
                {
                    if (!await RunCraftAsync(session, parameters, biomeIndex, dayIndex, craftMode, exitToken, timeoutToken, phaseToken))
                        return null;
                }

                if (session.Phase == ServicePhase.Reaction)
                {
                    if (!await _dialogue.RunReactionAsync(session, view, exitToken))
                        return null;
                }

                return exitToken.IsCancellationRequested ? null : session.Outcome;
            }
            finally
            {
                try
                {
                    _resourceShopController.Close();
                    _wardrobeController?.Close();
                    TooltipController.HideAll();
                }
                finally
                {
                    AppearanceSceneVariablesSync.ResetPreferenceFlags(_host, campaignConfig);
                }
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
                view.ShowHypotheses(items, session.CanConfirmHypothesis);
            }

            void OnSlotClicked(int index) => session.SelectHypothesis(index);
            void OnConfirmClicked() => session.ConfirmHypothesis();

            try
            {
                session.StateChanged += Refresh;
                view.HypothesisPanel.SlotClicked += OnSlotClicked;
                view.HypothesisPanel.ConfirmClicked += OnConfirmClicked;
                Refresh();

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
                view.HypothesisPanel.SlotClicked -= OnSlotClicked;
                view.HypothesisPanel.ConfirmClicked -= OnConfirmClicked;
            }
        }

        /// <summary>
        /// Преобразует состояние гипотез модели в данные отображения слотов вида.
        /// </summary>
        private static List<HypothesisSlotViewData> BuildHypothesisViewData(ServiceSession session)
        {
            var hypotheses = session.Order.Hypotheses;
            var items = new List<HypothesisSlotViewData>(hypotheses.Count);

            for (var index = 0; index < hypotheses.Count; index++)
            {
                var state = session.IsHypothesisRejected(index)
                    ? HypothesisSlotState.Rejected
                    : session.SelectedHypothesisIndex == index
                        ? HypothesisSlotState.Selected
                        : HypothesisSlotState.Available;
                items.Add(new HypothesisSlotViewData(hypotheses[index].TextKey, state));
            }

            return items;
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
    }
}
