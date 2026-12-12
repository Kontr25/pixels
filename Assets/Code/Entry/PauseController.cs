using System;
using Game.Host;
using Game.MainMenu;
using StarterKit.Tooltips;
using StarterKit.UI;

namespace Game.Entry
{
    /// <summary>
    /// Контроллер паузы: Escape без открытых окон ставит сцену на паузу, кнопки окна снимают её или возвращают в меню.
    /// При открытии паузы скрывает активную подсказку.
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
        /// Связывает хозяина, окно и Escape.
        /// </summary>
        public PauseController(GameHost host, PauseView view, EscapeListener escape)
        {
            _host = host;
            _view = view;
            _escape = escape;
            _host.PauseChanged += OnPauseChanged;
            _view.ResumeClicked += Resume;
            _view.ExitClicked += _host.ExitToMenu;
            _escape.Unclaimed += Pause;
        }

        /// <summary>
        /// Снимает подписки.
        /// </summary>
        public void Dispose()
        {
            _host.PauseChanged -= OnPauseChanged;
            _view.ResumeClicked -= Resume;
            _view.ExitClicked -= _host.ExitToMenu;
            _escape.Unclaimed -= Pause;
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
        /// Просит хозяина поставить сцену на паузу.
        /// </summary>
        private void Pause() => _host.SetPause(true);

        /// <summary>
        /// Просит хозяина снять паузу.
        /// </summary>
        private void Resume() => _host.SetPause(false);
    }
}
