using System.Threading;
using Game.Host;
using Game.Shop;
using Game.ShopView;
using UnityEngine;

namespace Game.Entry
{
    /// <summary>Ждёт действий игрока утром, между визитами и на итогах.</summary>
    internal sealed class ShopDayInteraction
    {
        /// <summary>Хозяин игры.</summary>
        private readonly GameHost _host;

        /// <summary>Магазин ресурсов.</summary>
        private readonly ResourceShopController _resourceShopController;

        /// <summary>Гардероб, если включена внешность.</summary>
        private readonly WardrobeController _wardrobeController;

        /// <summary>Связывает участников работы без запуска дня.</summary>
        public ShopDayInteraction(
            GameHost host,
            ResourceShopController resourceShopController,
            WardrobeController wardrobeController)
        {
            _host = host;
            _resourceShopController = resourceShopController;
            _wardrobeController = wardrobeController;
        }

        /// <summary>Ждёт кнопку утреннего инструктажа или отмену.</summary>
        public async Awaitable<bool> WaitMorningAsync(ShopDayView view, CancellationToken cancellationToken)
        {
            var completion = new AwaitableCompletionSource<bool>();

            void OnContinue() => completion.TrySetResult(true);

            view.MorningContinueClicked += OnContinue;
            try
            {
                view.ShowMorningStub();
                using (cancellationToken.Register(() => completion.TrySetResult(false)))
                {
                    var completed = await completion.Awaitable;
                    return completed && !cancellationToken.IsCancellationRequested;
                }
            }
            finally
            {
                view.MorningContinueClicked -= OnContinue;
            }
        }

        /// <summary>
        /// Показывает панель свободного времени (пустой магазин с доступом к магазину ресурсов)
        /// и ждёт нажатия «Следующий» или отмены дня.
        /// </summary>
        public async Awaitable<bool> WaitNextGuestAsync(
            ShopDayView view,
            int biomeIndex,
            int dayIndex,
            CancellationToken cancellationToken)
        {
            var completion = new AwaitableCompletionSource<bool>();

            void OnNext() => completion.TrySetResult(true);
            void OnResourceShop() => _resourceShopController.Open(biomeIndex, dayIndex);
            void OnWardrobe() => _wardrobeController?.Open(biomeIndex, dayIndex);

            view.NextGuestClicked += OnNext;
            view.ResourceShopClicked += OnResourceShop;
            view.WardrobeClicked += OnWardrobe;
            try
            {
                view.SetResourceShopAvailable(true);
                view.SetWardrobeAvailable(_wardrobeController != null);
                view.ShowFreeTime();
                using (cancellationToken.Register(() => completion.TrySetResult(false)))
                {
                    var completed = await completion.Awaitable;
                    return completed && !cancellationToken.IsCancellationRequested;
                }
            }
            finally
            {
                view.NextGuestClicked -= OnNext;
                view.ResourceShopClicked -= OnResourceShop;
                view.WardrobeClicked -= OnWardrobe;
                _wardrobeController?.Close();
                _resourceShopController.Close();
                view.SetWardrobeAvailable(false);
                view.SetResourceShopAvailable(false);
            }
        }

        /// <summary>
        /// Показывает экран итогов дня по статистике из <see cref="ProgressionSection"/>
        /// и возвращает истину при переходе вперёд или ложь при выходе в меню.
        /// </summary>
        public async Awaitable<bool> WaitDayEndChoiceAsync(
            ShopDayView view,
            DayEndMode mode,
            CancellationToken cancellationToken)
        {
            var completion = new AwaitableCompletionSource<bool>();

            void OnContinueNext() => completion.TrySetResult(true);
            void OnExit() => completion.TrySetResult(false);

            var summary = _host.ReadSection<ProgressionSection, DaySummaryViewData>(section => new DaySummaryViewData(
                section.ServedCount,
                section.RefusedCount,
                section.FailedCount,
                section.TotalCoinsDelta,
                section.TotalLustDelta,
                mode));

            view.DayEndPanel.ContinueNextDayClicked += OnContinueNext;
            view.DayEndPanel.ExitToMenuClicked += OnExit;
            try
            {
                view.ShowDayEnd(summary);
                using (cancellationToken.Register(() => completion.TrySetResult(false)))
                {
                    return await completion.Awaitable;
                }
            }
            finally
            {
                view.DayEndPanel.ContinueNextDayClicked -= OnContinueNext;
                view.DayEndPanel.ExitToMenuClicked -= OnExit;
            }
        }
    }
}
