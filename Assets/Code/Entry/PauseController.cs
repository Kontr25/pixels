using System;
using Game.Host;
using Game.MainMenu;
using StarterKit.Tooltips;
using StarterKit.UI;

namespace Game.Entry
{
    /// <summary>
    /// Контроллер паузы: Escape без открытых окон ставит рабочий день на паузу, кнопки окна снимают её
    /// или возвращают в главное меню. Во время переходов между экранами слушатель Escape отключается.
    /// </summary>
    public sealed class PauseController : IDisposable
    {
        /// <summary>
        /// Хозяин игры.
        /// </summary>
        private readonly GameHost _host;

        /// <summary>
        /// Окно паузы.
        /// </summary>
        private readonly PauseView _view;

        /// <summary>
        /// Слушатель Escape.
        /// </summary>
        private readonly EscapeListener _escape;

        /// <summary>
        /// Связывает хозяина, окно паузы и слушатель Escape.
        /// </summary>
        public PauseController(GameHost host, PauseView view, EscapeListener escape)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _escape = escape ?? throw new ArgumentNullException(nameof(escape));
            _host.StageChanged += OnStageChanged;
            _host.PauseChanged += OnPauseChanged;
            _view.ResumeClicked += Resume;
            _view.ExitClicked += _host.ExitToMenu;
            _escape.Unclaimed += Pause;
            OnStageChanged(_host.Stage);
        }

        /// <summary>
        /// Снимает подписки.
        /// </summary>
        public void Dispose()
        {
            _host.StageChanged -= OnStageChanged;
            _host.PauseChanged -= OnPauseChanged;
            _view.ResumeClicked -= Resume;
            _view.ExitClicked -= _host.ExitToMenu;
            _escape.Unclaimed -= Pause;
        }

        /// <summary>
        /// Выключает слушатель Escape во время переходов между экранами.
        /// </summary>
        private void OnStageChanged(GameStage stage)
        {
            _escape.enabled = stage != GameStage.Transition;
        }

        /// <summary>
        /// Показывает или прячет окно паузы; при открытии паузы гасит активную подсказку.
        /// </summary>
        private void OnPauseChanged(bool paused)
        {
            if (paused)
                TooltipController.HideAll();

            _view.SetVisible(paused);
        }

        /// <summary>
        /// Просит хозяина поставить рабочий день на паузу.
        /// </summary>
        private void Pause() => _host.SetPause(true);

        /// <summary>
        /// Просит хозяина снять паузу.
        /// </summary>
        private void Resume() => _host.SetPause(false);
    }
}
