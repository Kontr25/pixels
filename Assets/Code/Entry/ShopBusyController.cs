using System;
using Game.Host;

namespace Game.Entry
{
    /// <summary>Удерживает общий оверлей до окончания перехода и всех вложенных операций.</summary>
    internal sealed class ShopBusyController : IDisposable
    {
        /// <summary>
        /// Хозяин игры.
        /// </summary>
        private readonly GameHost _host;

        /// <summary>
        /// Обратный вызов показа или скрытия блокирующего оверлея ожидания для тяжёлых операций.
        /// </summary>
        private readonly Action<bool> _setBusy;

        /// <summary>
        /// Удерживает ли контроллер блокирующий оверлей на время текущей стадии перехода.
        /// </summary>
        private bool _transitionBusy;

        /// <summary>
        /// Счётчик активных блокирующих операций контроллера.
        /// </summary>
        private int _busyCount;

        /// <summary>
        /// Освобождён ли контроллер.
        /// </summary>
        private bool _disposed;

        /// <summary>Учитывает и переход, начавшийся до создания режима.</summary>
        public ShopBusyController(GameHost host, Action<bool> setBusy)
        {
            _host = host;
            _setBusy = setBusy;
            _host.StageChanged += OnStageChanged;
            OnStageChanged(_host.Stage);
        }

        /// <summary>Снимает все удержания при закрытии режима.</summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _host.StageChanged -= OnStageChanged;
            if (_busyCount > 0)
            {
                _busyCount = 0;
                _setBusy?.Invoke(false);
            }
        }

        /// <summary>
        /// Удерживает блокирующий оверлей ожидания на время переходов между экранами.
        /// </summary>
        private void OnStageChanged(GameStage stage)
        {
            var shouldBeBusy = stage == GameStage.Transition;

            if (shouldBeBusy == _transitionBusy)
                return;

            _transitionBusy = shouldBeBusy;

            if (shouldBeBusy)
                BeginBusy();
            else
                EndBusy();
        }

        /// <summary>
        /// Включает блокирующий оверлей ожидания на время тяжёлой операции.
        /// </summary>
        public void BeginBusy()
        {
            if (_disposed)
                return;

            _busyCount++;

            if (_busyCount == 1)
                _setBusy?.Invoke(true);
        }

        /// <summary>
        /// Снимает удержание блокирующего оверлея ожидания.
        /// </summary>
        public void EndBusy()
        {
            if (_busyCount <= 0)
                return;

            _busyCount--;

            if (_busyCount == 0)
                _setBusy?.Invoke(false);
        }
    }
}
