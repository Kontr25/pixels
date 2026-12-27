using System.Threading;
using Game.Host;
using Game.Shop;
using Game.ShopView;
using UnityEngine;

namespace Game.Entry
{
    /// <summary>Обслуживает оставшихся гостей и передаёт каждый завершённый визит в учёт ровно один раз.</summary>
    internal sealed class ShopVisitLoop
    {
        /// <summary>Хозяин игры.</summary>
        private readonly GameHost _host;

        /// <summary>Правила кампании.</summary>
        private readonly CampaignConfig _campaignConfig;

        /// <summary>Ожидание ввода игрока.</summary>
        private readonly ShopDayInteraction _interaction;

        /// <summary>Запись и восстановление финала.</summary>
        private readonly ShopFinalDayController _finalDay;

        /// <summary>Обслуживание одного гостя.</summary>
        private readonly ServiceController _serviceController;

        /// <summary>Связывает участников работы без запуска дня.</summary>
        public ShopVisitLoop(
            GameHost host,
            CampaignConfig campaignConfig,
            ShopDayInteraction interaction,
            ShopFinalDayController finalDay,
            ServiceController serviceController)
        {
            _host = host;
            _campaignConfig = campaignConfig;
            _interaction = interaction;
            _finalDay = finalDay;
            _serviceController = serviceController;
        }

        /// <summary>
        /// Проводит цикл вызова и обслуживания оставшихся гостей дня по единственному источнику фазы
        /// <see cref="ProgressionSection"/> со спокойной точкой 3 после каждого гостя.
        /// </summary>
        public async Awaitable<bool> RunDayVisitsAsync(
            ShopDayView view,
            ShopCampaignDayPreparer.PreparedDayContext context,
            ICraftMode craftMode,
            CancellationToken cancellationToken)
        {
            using var accounting = new ShopDayAccounting(_host, context, cancellationToken);
            var daySession = context.Session;

            while (!cancellationToken.IsCancellationRequested)
            {
                var progress = DayProgressState.Read(_host);

                if (progress.Stage != DayProgressStage.InDay
                    || !daySession.TryGetVisit(progress.NextVisitIndex, out var visit))
                {
                    break;
                }

                if (!await _interaction.WaitNextGuestAsync(view, context.BiomeIndex, context.DayIndex, cancellationToken))
                    return false;

                view.SetGuestCounter(progress.NextVisitIndex + 1, daySession.TotalVisits);
                var outcome = await _serviceController.RunVisitAsync(
                    visit,
                    _campaignConfig,
                    context.Biome,
                    context.BiomeIndex,
                    context.DayConfig.DayId,
                    context.DayIndex,
                    view,
                    craftMode,
                    cancellationToken);

                if (outcome == null || cancellationToken.IsCancellationRequested)
                    return false;

                var isFinalCampaignComplete = context.IsFinalCampaignDay
                    && !daySession.HasVisitAfter(progress.NextVisitIndex);
                if (!accounting.Commit(visit, outcome, writeAutosave: !isFinalCampaignComplete))
                    return false;
                if (cancellationToken.IsCancellationRequested)
                    return false;

                view.ClearGuest();
                view.HideMood();
                view.HideTimer();
                AppearanceSceneVariablesSync.ResetPreferenceFlags(_host, _campaignConfig);

                if (isFinalCampaignComplete)
                {
                    await _finalDay.RestoreAsync();
                    break;
                }
            }

            return true;
        }
    }
}
