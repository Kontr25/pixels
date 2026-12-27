using System.Threading;
using Game.Host;
using Game.Shop;
using Game.ShopView;
using UnityEngine;

namespace Game.Entry
{
    /// <summary>Согласует готовность финала, открытие экрана, утро, визиты и допуск к итогам.</summary>
    internal sealed class ShopDayFlow
    {
        /// <summary>Хозяин игры.</summary>
        private readonly GameHost _host;

        /// <summary>Правила кампании.</summary>
        private readonly CampaignConfig _campaignConfig;

        /// <summary>Гардероб, если включена внешность.</summary>
        private readonly WardrobeController _wardrobeController;

        /// <summary>Запись и восстановление финала.</summary>
        private readonly ShopFinalDayController _finalDay;

        /// <summary>Ожидание ввода игрока.</summary>
        private readonly ShopDayInteraction _interaction;

        /// <summary>Сообщения и подтверждения.</summary>
        private readonly ShopDayDialogs _dialogs;

        /// <summary>Цикл визитов.</summary>
        private readonly ShopVisitLoop _visits;

        /// <summary>Связывает участников работы без запуска дня.</summary>
        public ShopDayFlow(
            GameHost host,
            CampaignConfig campaignConfig,
            WardrobeController wardrobeController,
            ShopFinalDayController finalDay,
            ShopDayInteraction interaction,
            ShopDayDialogs dialogs,
            ShopVisitLoop visits)
        {
            _host = host;
            _campaignConfig = campaignConfig;
            _wardrobeController = wardrobeController;
            _finalDay = finalDay;
            _interaction = interaction;
            _dialogs = dialogs;
            _visits = visits;
        }

        /// <summary>Открывает подготовленный день после подтверждения записи и доводит его до итогов.</summary>
        public async Awaitable<bool> RunPreparedDayAsync(
            ShopDayView view,
            ShopCampaignDayPreparer.PreparedDayContext context, ICraftMode craftMode, CancellationToken cancellationToken)
        {
            if (context.NeedsFinalDayRetry && !await _finalDay.RetryFinalDayStartAsync(view, cancellationToken))
            {
                if (!cancellationToken.IsCancellationRequested)
                    _host.ExitToMenu();

                return false;
            }

            cancellationToken.ThrowIfCancellationRequested();
            var progress = DayProgressState.Read(_host);
            SyncDayHud(view, context, progress.NextVisitIndex);
            SyncHorneyAppearanceAndResetFlags(view);

            if (progress.Stage == DayProgressStage.MorningPending)
            {
                if (!await RunMorningBriefingAsync(view, context.DayConfig, cancellationToken))
                {
                    AbortDayLoopOnUnexpectedStop(
                        $"Утренний инструктаж дня '{context.DayConfig.DayId}' завершился без перехода к рабочему дню.",
                        cancellationToken);
                    return false;
                }

                cancellationToken.ThrowIfCancellationRequested();
                _host.ChangeSection<ProgressionSection>(section => section.MarkMorningCompleted());
            }

            if (!await _visits.RunDayVisitsAsync(view, context, craftMode, cancellationToken))
            {
                AbortDayLoopOnUnexpectedStop(
                    $"Цикл обслуживания дня '{context.DayConfig.DayId}' прервался без выхода в меню.",
                    cancellationToken);
                return false;
            }

            if (cancellationToken.IsCancellationRequested)
                return false;

            var postStage = DayProgressState.Read(_host).Stage;
            if (postStage != DayProgressStage.DayCompleted)
            {
                AbortDayLoopOnUnexpectedStop(
                    $"Рабочий день '{context.DayConfig.DayId}' не перешёл в фазу итогов ({postStage}).",
                    cancellationToken);
                return false;
            }

            return true;
        }

        /// <summary>
        /// Обновляет верхний HUD экрана дня: биом, номер дня, счётчик гостей и очищает окно гостя и таймер.
        /// </summary>
        private void SyncDayHud(ShopDayView view, ShopCampaignDayPreparer.PreparedDayContext context, int completedVisitsCount)
        {
            view.SetBiomeAndDay(context.Biome.BiomeId, context.DayIndex + 1, context.Biome.Days.Count);
            view.SetGuestCounter(completedVisitsCount, context.Session.TotalVisits);
            view.ClearGuest();
            view.HideMood();
            view.HideTimer();
        }

        /// <summary>
        /// Обновляет отображение Хорни и пробрасывает актуальные переменные внешности в Naninovel со сбросом флагов предпочтений.
        /// </summary>
        private void SyncHorneyAppearanceAndResetFlags(ShopDayView view)
        {
            if (_wardrobeController != null)
                SyncAppearance(_host, _campaignConfig, view, _wardrobeController.EquippedSkinId,
                    _wardrobeController.EquippedOutfitId);

            AppearanceSceneVariablesSync.ResetPreferenceFlags(_host, _campaignConfig);
        }

        /// <summary>Передаёт облик сценарию независимо от наличия экрана.</summary>
        public static void SyncAppearance(GameHost host, CampaignConfig campaign, ShopDayView view,
            string skinId, string outfitId)
        {
            AppearanceSceneVariablesSync.WriteAppearance(host, campaign, skinId, outfitId);
            if (view != null)
                view.SetHorneyAppearance(skinId, outfitId);
        }

        /// <summary>
        /// Проводит утренний инструктаж Делайлы (сцену новеллы или панель-заглушку утра).
        /// </summary>
        private async Awaitable<bool> RunMorningBriefingAsync(ShopDayView view,
            ShopDayConfig dayConfig,
            CancellationToken cancellationToken)
        {
            if (!string.IsNullOrWhiteSpace(dayConfig.MorningScene))
            {
                view.HidePanels();
                return await _host.PlayScene(dayConfig.MorningScene) && !cancellationToken.IsCancellationRequested;
            }

            return await _interaction.WaitMorningAsync(view, cancellationToken);
        }

        /// <summary>
        /// Завершает зависший без отмены цикл дня с показом ошибки и возвратом в главное меню.
        /// </summary>
        private void AbortDayLoopOnUnexpectedStop(string reason, CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
                return;

            Debug.LogError(reason);
            _dialogs.ShowUnexpectedStop();

            if (_host.Stage == GameStage.ShopDay)
                _host.ExitToMenu();
        }
    }
}
