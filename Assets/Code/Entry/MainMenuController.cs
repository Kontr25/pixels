using System;
using Game.Host;
using Game.MainMenu;
using Game.ShopView;
using StarterKit.UI;

namespace Game.Entry
{
    /// <summary>
    /// Контроллер главного меню: показывает окно, обновляет доступность «Продолжить» по событиям хозяина,
    /// запрашивает подтверждение перед перезаписью существующего прохождения и передаёт команды хозяину.
    /// </summary>
    public sealed class MainMenuController : IDisposable
    {
        /// <summary>
        /// Хозяин игры.
        /// </summary>
        private readonly GameHost _host;

        /// <summary>
        /// Окно главного меню.
        /// </summary>
        private readonly MainMenuView _view;

        /// <summary>
        /// Опциональное окно подтверждения перед началом новой игры поверх существующего сохранения.
        /// </summary>
        private readonly ConfirmDialog _confirmDialog;

        /// <summary>
        /// Ключ локализации вопроса подтверждения новой игры.
        /// </summary>
        private readonly string _confirmNewGameKey;

        /// <summary>
        /// Идёт ли сейчас ожидание ответа игрока в окне подтверждения.
        /// </summary>
        private bool _confirmingNewGame;

        /// <summary>
        /// Освобождён ли контроллер.
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// Связывает хозяина с окном меню и сразу синхронизирует видимость.
        /// </summary>
        public MainMenuController(
            GameHost host,
            MainMenuView view,
            ConfirmDialog confirmDialog = null,
            string confirmNewGameKey = null)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _confirmDialog = confirmDialog;
            _confirmNewGameKey = confirmNewGameKey ?? string.Empty;

            _host.StageChanged += OnStageChanged;
            _host.CanContinueChanged += OnCanContinueChanged;
            _view.ContinueClicked += OnContinueClicked;
            _view.NewGameClicked += OnNewGameClicked;
            _view.QuitClicked += Quit;
            OnStageChanged(_host.Stage);
        }

        /// <summary>
        /// Снимает подписки и закрывает незавершённое окно подтверждения.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _host.StageChanged -= OnStageChanged;
            _host.CanContinueChanged -= OnCanContinueChanged;
            _view.ContinueClicked -= OnContinueClicked;
            _view.NewGameClicked -= OnNewGameClicked;
            _view.QuitClicked -= Quit;
            _confirmDialog?.Dismiss();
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
        /// Мгновенно обновляет видимость кнопки «Продолжить», если главное меню открыто.
        /// </summary>
        private void OnCanContinueChanged(bool canContinue)
        {
            if (_host.Stage == GameStage.Menu)
                _view.Show(canContinue);
        }

        /// <summary>
        /// Передаёт запрос продолжения игры хозяину, если не открыто окно подтверждения.
        /// </summary>
        private void OnContinueClicked()
        {
            if (_confirmingNewGame)
                return;

            _host.Continue();
        }

        /// <summary>
        /// Запускает новую игру, предварительно запрашивая подтверждение при наличии активного сохранения.
        /// </summary>
        private async void OnNewGameClicked()
        {
            if (_disposed || _confirmingNewGame || _host.Stage != GameStage.Menu)
                return;

            if (_host.CanContinue && _confirmDialog != null)
            {
                _confirmingNewGame = true;
                bool confirmed;

                try
                {
                    confirmed = await _confirmDialog.Ask(ShopLocalization.Resolve(_confirmNewGameKey));
                }
                finally
                {
                    _confirmingNewGame = false;
                }

                if (!confirmed || _disposed || _host.Stage != GameStage.Menu)
                    return;
            }

            _host.StartNewGame();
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
