using System;
using System.Collections.Generic;
using System.Threading;
using Game.Host;
using Game.Shop;
using Game.ShopView;
using StarterKit.Tooltips;
using UnityEngine;

namespace Game.Entry
{
    /// <summary>
    /// Контроллер обслуживания одного гостя: связывает чистую модель <see cref="ServiceSession"/>
    /// с экраном <see cref="ShopDayView"/>, проигрывателем сцен <see cref="GameHost"/> и швом <see cref="ICraftMode"/>.
    /// При отмене возвращает пустой итог без начисления наград и штрафов.
    /// </summary>
    public sealed class ServiceController
    {
        /// <summary>
        /// Хозяин игры для запуска сцен и чтения/записи переменных сценария.
        /// </summary>
        private readonly GameHost _host;

        /// <summary>
        /// Источник случайных чисел для выбора сцен и реплик ухода.
        /// </summary>
        private readonly System.Random _random;

        /// <summary>
        /// Создаёт контроллер обслуживания.
        /// </summary>
        public ServiceController(GameHost host, System.Random random)
        {
            _host = host != null ? host : throw new ArgumentNullException(nameof(host));
            _random = random ?? new System.Random();
        }

        /// <summary>
        /// Проводит один полный визит гостя и возвращает неизменяемый <see cref="ServiceOutcome"/>
        /// или пусто, если визит был прерван (выход в главное меню).
        /// </summary>
        public async Awaitable<ServiceOutcome> RunVisitAsync(
            PlannedVisit visit,
            CampaignConfig campaignConfig,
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
                    if (!await RunProductsAsync(session, view, cancellationToken))
                        return null;
                }

                if (session.Phase == ServicePhase.Crafting)
                {
                    if (!await RunCraftAsync(session, craftMode, cancellationToken))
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
        /// Проводит этап 2 дедукции (выбор товара с подсказками) до перехода к крафту или ухода гостя.
        /// </summary>
        private async Awaitable<bool> RunProductsAsync(
            ServiceSession session,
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
                    TooltipController.HideAll();
                    phaseDone.TrySetResult(true);
                    return;
                }

                var items = BuildProductViewData(session);
                view.ShowProducts(items);
            }

            void OnSlotClicked(int index) => session.SelectProduct(index);

            session.StateChanged += Refresh;
            view.ProductSlotClicked += OnSlotClicked;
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
                TooltipController.HideAll();
                session.StateChanged -= Refresh;
                view.ProductSlotClicked -= OnSlotClicked;
            }
        }

        /// <summary>
        /// Запускает режим изготовления товара через шов <see cref="ICraftMode"/> и передаёт исход в сессию.
        /// </summary>
        private async Awaitable<bool> RunCraftAsync(
            ServiceSession session,
            ICraftMode craftMode,
            CancellationToken cancellationToken)
        {
            var productId = session.ChosenProductOption.Product.Id;
            var result = await craftMode.Run(new CraftRequest(productId), cancellationToken);

            if (result.Outcome == CraftOutcomeKind.Cancelled || cancellationToken.IsCancellationRequested)
                return false;

            session.CompleteCraft(result.Outcome);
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
        /// Преобразует активные товары модели в данные отображения слотов вида.
        /// </summary>
        private static List<ProductSlotViewData> BuildProductViewData(ServiceSession session)
        {
            var options = session.ActiveProducts;
            var items = new List<ProductSlotViewData>(options.Count);
            var rejected = session.RejectedProductIndices;

            for (var index = 0; index < options.Count; index++)
            {
                var state = ContainsIndex(rejected, index)
                    ? ProductSlotState.Rejected
                    : ProductSlotState.Available;
                items.Add(new ProductSlotViewData(options[index].Product.Id, state));
            }

            return items;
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
