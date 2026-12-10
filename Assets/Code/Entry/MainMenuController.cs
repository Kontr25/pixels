using System;
using Game.Host;
using Game.MainMenu;

namespace Game.Entry
{
    /// <summary>
    /// Контроллер главного меню: показывает окно, когда хозяин в меню, и передаёт хозяину нажатия.
    /// </summary>
    public sealed class MainMenuController : IDisposable
    {
        /// <summary>
        /// Хозяин игры.
        /// </summary>
        private readonly GameHost _host;

        /// <summary>
        /// Окно меню.
        /// </summary>
        private readonly MainMenuView _view;

        /// <summary>
        /// Связывает хозяина с окном и сразу показывает то, что открыто.
        /// </summary>
        public MainMenuController(GameHost host, MainMenuView view)
        {
            _host = host;
            _view = view;
            _host.StageChanged += OnStageChanged;
            _view.ContinueClicked += _host.Continue;
            _view.NewGameClicked += _host.StartNewGame;
            _view.QuitClicked += Quit;
            OnStageChanged(_host.Stage);
        }

        /// <summary>
        /// Снимает подписки.
        /// </summary>
        public void Dispose()
        {
            _host.StageChanged -= OnStageChanged;
            _view.ContinueClicked -= _host.Continue;
            _view.NewGameClicked -= _host.StartNewGame;
            _view.QuitClicked -= Quit;
        }

        /// <summary>
        /// Показывает окно в меню и прячет во всё остальное время.
        /// </summary>
        private void OnStageChanged(GameStage stage)
        {
            if (stage == GameStage.Menu)
                _view.Show(_host.CanContinue);
            else
                _view.Hide();
        }

        /// <summary>
        /// Закрывает игру; в редакторе выходит из Play Mode.
        /// </summary>
        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#else
            UnityEngine.Application.Quit();
#endif
        }
    }
}
