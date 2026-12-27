using System;
using System.Threading;
using Game.Host;
using Game.Shop;
using Game.ShopView;
using StarterKit.Tooltips;

namespace Game.Entry
{
    /// <summary>Ведёт отсчёт одного визита и отменяет только активную фазу при таймауте.</summary>
    internal sealed class ServiceTiming : IDisposable
    {
        /// <summary>Источник паузы.</summary>
        private readonly GameHost _host;

        /// <summary>Текущая фаза визита.</summary>
        private readonly ServiceSession _session;

        /// <summary>Источник кадров визита.</summary>
        private readonly ShopDayView _view;

        /// <summary>Магазин для закрытия при уходе гостя.</summary>
        private readonly ResourceShopController _shop;

        /// <summary>Чистая модель оставшегося времени.</summary>
        private readonly ServiceTimer _timer;

        /// <summary>Выход из рабочего дня.</summary>
        private readonly CancellationToken _exit;

        /// <summary>Прерывание диалога при исчерпании времени.</summary>
        private readonly CancellationTokenSource _timeout = new CancellationTokenSource();

        /// <summary>Отмена ввода и крафта по любой причине.</summary>
        private readonly CancellationTokenSource _phase;

        /// <summary>Защищает от завершения визита внутри синхронного события модели.</summary>
        private bool _disposed;

        /// <summary>Отдельный сигнал истечения времени.</summary>
        public CancellationToken TimeoutToken => _timeout.Token;

        /// <summary>Отмена текущего этапа до реакции.</summary>
        public CancellationToken PhaseToken => _phase.Token;

        /// <summary>Создаёт независимые от экрана показания визита.</summary>
        public ServiceTiming(GameHost host, ServiceSession session, ShopDayView view,
            ResourceShopController shop, float maxDelta, CancellationToken exit)
        {
            _host = host;
            _session = session;
            _view = view;
            _shop = shop;
            _exit = exit;
            _phase = CancellationTokenSource.CreateLinkedTokenSource(exit, _timeout.Token);
            var parameters = session.Parameters;
            _timer = new ServiceTimer(parameters.HasTimer, parameters.ServiceTimeSeconds, maxDelta);
        }

        /// <summary>Начинает отсчёт и подключает текущие показания к экрану.</summary>
        public void Start()
        {
            if (_timer.IsEnabled)
            {
                _session.StateChanged += OnStateChanged;
                _timer.Expired += OnExpired;
                _view.FrameTicked += OnFrame;
                _timer.Start();
            }

            _view.BindService(new ServiceIndicators(_session, _timer));
        }

        /// <summary>Останавливает время перед показом исхода.</summary>
        private void OnStateChanged()
        {
            if (!_session.CanTimeout)
                _timer.Stop();
        }

        /// <summary>Передаёт модели шаг времени вне паузы.</summary>
        private void OnFrame(float seconds)
        {
            if (!_exit.IsCancellationRequested && !_host.IsPaused && _session.CanTimeout)
                _timer.Tick(seconds);
        }

        /// <summary>Закрывает окно и завершает активную фазу без отмены реакции.</summary>
        private void OnExpired()
        {
            _shop.Close();
            TooltipController.HideAll();
            if (!_exit.IsCancellationRequested && _session.FailByTimeout() && !_disposed)
                _timeout.Cancel();
        }

        /// <summary>Отсоединяет экран и освобождает источники отмены.</summary>
        public void Dispose()
        {
            _disposed = true;
            _session.StateChanged -= OnStateChanged;
            _timer.Expired -= OnExpired;
            _view.FrameTicked -= OnFrame;
            _phase.Dispose();
            _timeout.Dispose();
            if (_view != null)
                _view.BindService(null);
        }
    }
}
