using System;
using System.Threading;
using Game.Host;
using Game.Shop;
using Game.ShopView;
using UnityEngine;

namespace Game.Entry
{
    /// <summary>Ведёт кампанию от выбранного дня до выхода, сохраняя индексы только на время запуска.</summary>
    internal sealed class ShopCampaignController
    {
        /// <summary>Хозяин игры.</summary>
        private readonly GameHost _host;

        /// <summary>Правила кампании.</summary>
        private readonly CampaignConfig _campaignConfig;

        /// <summary>Гардероб, если включена внешность.</summary>
        private readonly WardrobeController _wardrobeController;

        /// <summary>Блокировка ввода.</summary>
        private readonly ShopBusyController _busy;

        /// <summary>Ожидание ввода игрока.</summary>
        private readonly ShopDayInteraction _interaction;

        /// <summary>Сборка и восстановление очереди.</summary>
        private readonly ShopCampaignDayPreparer _dayPreparer;

        /// <summary>Выполнение одного дня.</summary>
        private readonly ShopDayFlow _flow;

        /// <summary>Создание крафта для открытого магазина.</summary>
        private readonly Func<ShopDayView, ICraftMode> _craftModeFactory;

        /// <summary>Связывает участников работы без запуска дня.</summary>
        public ShopCampaignController(
            GameHost host,
            CampaignConfig campaignConfig,
            WardrobeController wardrobeController,
            ShopBusyController busy,
            ShopDayInteraction interaction,
            ShopCampaignDayPreparer dayPreparer,
            ShopDayFlow flow,
            Func<ShopDayView, ICraftMode> craftModeFactory)
        {
            _host = host;
            _campaignConfig = campaignConfig;
            _wardrobeController = wardrobeController;
            _busy = busy;
            _interaction = interaction;
            _dayPreparer = dayPreparer;
            _flow = flow;
            _craftModeFactory = craftModeFactory;
        }

        /// <summary>
        /// Ведёт линейный цикл кампании по биомам и дням с тремя спокойными точками автосохранения.
        /// </summary>
        public async Awaitable RunCampaignLoopAsync(
            ShopDayView view, bool startFromRestored, CancellationToken cancellationToken)
        {
            var craftMode = _craftModeFactory(view);
            var restoring = startFromRestored;
            var biomeIndex = 0;
            var dayIndex = 0;

            while (!cancellationToken.IsCancellationRequested)
            {
                var context = await PrepareDayAsync(restoring, biomeIndex, dayIndex, cancellationToken);
                restoring = false;
                biomeIndex = context.BiomeIndex;
                dayIndex = context.DayIndex;

                if (cancellationToken.IsCancellationRequested)
                    return;

                if (!await _flow.RunPreparedDayAsync(view, context, craftMode, cancellationToken))
                    return;

                var mode = ResolveDayEndMode(biomeIndex, dayIndex);
                var advanceRequested = await _interaction.WaitDayEndChoiceAsync(view, mode, cancellationToken);

                if (cancellationToken.IsCancellationRequested)
                    return;

                if (!advanceRequested || mode == DayEndMode.CampaignComplete)
                {
                    _host.ExitToMenu();
                    return;
                }

                if (mode == DayEndMode.NextDay)
                {
                    dayIndex++;
                }
                else
                {
                    biomeIndex++;
                    dayIndex = 0;
                }
            }
        }

        /// <summary>Удерживает блокировку ввода при передаче управления от перехода к подготовке дня.</summary>
        private async Awaitable<ShopCampaignDayPreparer.PreparedDayContext> PrepareDayAsync(
            bool restoring, int biomeIndex, int dayIndex, CancellationToken cancellationToken)
        {
            _busy.BeginBusy();
            try
            {
                if (_host.Stage == GameStage.Transition)
                    _host.EnterShopDay();

                cancellationToken.ThrowIfCancellationRequested();
                _wardrobeController?.NormalizeOnDayStart(notifyAppearance: false);
                return restoring
                    ? await _dayPreparer.RestoreDayAsync(cancellationToken)
                    : await _dayPreparer.StartFreshDayAsync(biomeIndex, dayIndex, cancellationToken);
            }
            finally
            {
                _busy.EndBusy();
            }
        }

        /// <summary>
        /// Определяет режим экрана итогов дня по текущим индексам биома и дня в кампании.
        /// </summary>
        private DayEndMode ResolveDayEndMode(int biomeIndex, int dayIndex)
        {
            var biome = _campaignConfig.Biomes[biomeIndex];

            if (dayIndex + 1 < biome.Days.Count)
                return DayEndMode.NextDay;

            return biomeIndex + 1 < _campaignConfig.Biomes.Count
                ? DayEndMode.NextBiome
                : DayEndMode.CampaignComplete;
        }
    }
}
