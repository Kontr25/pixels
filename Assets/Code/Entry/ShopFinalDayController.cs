using System.Threading;
using Game.Host;
using Game.ShopView;
using UnityEngine;

namespace Game.Entry
{
    /// <summary>Координирует повтор записи и восстановление начала последнего дня.</summary>
    internal sealed class ShopFinalDayController
    {
        /// <summary>Хозяин игры.</summary>
        private readonly GameHost _host;

        /// <summary>Блокировка ввода.</summary>
        private readonly ShopBusyController _busy;

        /// <summary>Сообщения и подтверждения.</summary>
        private readonly ShopDayDialogs _dialogs;

        /// <summary>Связывает участников работы без запуска дня.</summary>
        public ShopFinalDayController(
            GameHost host,
            ShopBusyController busy,
            ShopDayDialogs dialogs)
        {
            _host = host;
            _busy = busy;
            _dialogs = dialogs;
        }

        /// <summary>Повторяет запись готовой очереди до успеха или отказа игрока.</summary>
        public async Awaitable<bool> RetryFinalDayStartAsync(ShopDayView view, CancellationToken token)
        {
            view.HidePanels();
            while (!token.IsCancellationRequested && await _dialogs.AskRetryAsync(token))
            {
                _busy.BeginBusy();
                try
                {
                    if (await _host.SaveFinalDayStartAndAutosaveAsync())
                        return !token.IsCancellationRequested;
                }
                finally
                {
                    _busy.EndBusy();
                }
            }

            return false;
        }

        /// <summary>Возвращает точку продолжения к утру финала, оставляя итоги в памяти.</summary>
        public async Awaitable RestoreAsync()
        {
            _busy.BeginBusy();
            try
            {
                await _host.RestoreFinalDayStartToAutosaveAsync();
            }
            finally
            {
                _busy.EndBusy();
            }
        }
    }
}
