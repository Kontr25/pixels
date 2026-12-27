using System;
using System.Threading;
using Game.Host;
using Game.Shop;
using Game.ShopView;
using UnityEngine;

namespace Game.Entry
{
    /// <summary>Ведёт диалог и реакцию гостя через сцену или панель-заглушку.</summary>
    internal sealed class ServiceDialogue
    {
        /// <summary>
        /// Хозяин игры для запуска и прерывания сцен, проверки паузы, чтения состояния и валют.
        /// </summary>
        private readonly GameHost _host;

        /// <summary>Подключает проигрыватель хозяина.</summary>
        public ServiceDialogue(GameHost host) => _host = host;

        /// <summary>
        /// Проводит фазу диалога: сбрасывает переменную отказа, играет сцену или показывает заглушку,
        /// при таймауте прерывает активную сцену через <see cref="GameHost.InterruptSceneAsync"/> без сброса переменных.
        /// </summary>
        public async Awaitable<bool> RunDialogAsync(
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

            try
            {
                view.DialogStub.ContinueToHypothesesClicked += OnContinue;
                view.DialogStub.RefuseClicked += OnRefuse;
                view.ShowDialogStub(visit.Guest.Id, visit.SkinId, visit.Order.CanRefuse);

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
                view.DialogStub.ContinueToHypothesesClicked -= OnContinue;
                view.DialogStub.RefuseClicked -= OnRefuse;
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
        /// Проигрывает сцену реакции и дополнительный диалог (или сцену/заглушку ухода) и завершает сессию.
        /// </summary>
        public async Awaitable<bool> RunReactionAsync(
            ServiceSession session,
            ShopDayView view,
            CancellationToken exitToken)
        {
            var outcome = session.Outcome;
            if (outcome.IsSuccess)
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

            try
            {
                view.ReactionStub.ContinueClicked += OnContinue;
                view.ShowReactionStub(kind, messageKey);

                using (cancellationToken.Register(() => completion.TrySetResult(false)))
                {
                    var completed = await completion.Awaitable;
                    return completed && !cancellationToken.IsCancellationRequested;
                }
            }
            finally
            {
                view.ReactionStub.ContinueClicked -= OnContinue;
            }
        }
    }
}
