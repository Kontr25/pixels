using System;
using Game.Host;
using Game.MainMenu;
using Game.Player;
using StarterKit.Localization;
using StarterKit.UI;

namespace Game.Entry
{
    /// <summary>
    /// Контроллер главного меню: показывает окно, отображает фоновую проверку сохранений,
    /// обновляет доступность «Продолжить» по событиям хозяина, запрашивает подтверждение
    /// перед перезаписью существующего прохождения и передаёт команды хозяину.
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
        /// Показывает ошибку начального чтения даже при синхронном ответе носителя.
        /// </summary>
        private readonly Action _reportUnreadable;

        /// <summary>
        /// При ошибке чтения оставляем повторную попытку и защищаем файл от удаления.
        /// </summary>
        private bool HasSave => _host.AutosaveStatus != PlayerStateReadResult.Missing;

        /// <summary>
        /// Идёт ли сейчас ожидание ответа игрока в окне подтверждения.
        /// </summary>
        private bool _confirmingNewGame;

        /// <summary>
        /// Освобождён ли контроллер.
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// Связывает хозяина с окном меню и сразу синхронизирует видимость и состояние загрузки.
        /// </summary>
        public MainMenuController(
            GameHost host,
            MainMenuView view,
            ConfirmDialog confirmDialog = null,
            string confirmNewGameKey = null,
            Action reportUnreadable = null)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _confirmDialog = confirmDialog;
            _reportUnreadable = reportUnreadable;
            _confirmNewGameKey = confirmNewGameKey ?? string.Empty;

            _host.StageChanged += OnStageChanged;
            _host.CanContinueChanged += OnCanContinueChanged;
            _host.CheckingAutosaveChanged += OnCheckingAutosaveChanged;
            _view.ContinueClicked += OnContinueClicked;
            _view.NewGameClicked += OnNewGameClicked;
            _view.QuitClicked += Quit;
            OnStageChanged(_host.Stage);

            if (_host.Stage == GameStage.Menu && !_host.IsCheckingAutosave && _host.AutosaveStatus == PlayerStateReadResult.Unreadable)
                _reportUnreadable?.Invoke();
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
            _host.CheckingAutosaveChanged -= OnCheckingAutosaveChanged;
            _view.ContinueClicked -= OnContinueClicked;
            _view.NewGameClicked -= OnNewGameClicked;
            _view.QuitClicked -= Quit;
            if (_confirmingNewGame && _confirmDialog != null)
                _confirmDialog.Dismiss();
        }

        /// <summary>
        /// Показывает окно в меню и прячет во всё остальное время, закрывая незавершённое подтверждение.
        /// </summary>
        private void OnStageChanged(GameStage stage)
        {
            if (stage == GameStage.Menu)
            {
                _view.Show(HasSave, _host.IsCheckingAutosave);
            }
            else
            {
                if (_confirmingNewGame && _confirmDialog != null)
                    _confirmDialog.Dismiss();
                _view.Hide();
            }
        }

        /// <summary>
        /// Мгновенно обновляет видимость кнопки «Продолжить», если главное меню открыто.
        /// </summary>
        private void OnCanContinueChanged(bool canContinue)
        {
            if (_host.Stage == GameStage.Menu)
                _view.SetLoading(_host.IsCheckingAutosave, HasSave);
        }

        /// <summary>
        /// Обновляет индикатор и доступность кнопок меню при начале или завершении фоновой проверки сейва.
        /// </summary>
        private void OnCheckingAutosaveChanged(bool isChecking)
        {
            if (_host.Stage != GameStage.Menu)
                return;

            _view.SetLoading(isChecking, HasSave);

            if (!isChecking && _host.AutosaveStatus == PlayerStateReadResult.Unreadable)
                _reportUnreadable?.Invoke();
        }

        /// <summary>
        /// Передаёт запрос продолжения игры хозяину, если не идёт проверка сейва и не открыто подтверждение.
        /// </summary>
        private void OnContinueClicked()
        {
            if (_confirmingNewGame || _host.IsCheckingAutosave)
                return;

            _host.Continue();
        }

        /// <summary>
        /// Запускает новую игру, предварительно запрашивая подтверждение при наличии активного сохранения.
        /// </summary>
        private async void OnNewGameClicked()
        {
            if (_disposed || _confirmingNewGame || _host.IsCheckingAutosave || _host.Stage != GameStage.Menu)
                return;

            try
            {
                if (HasSave)
                {
                    if (_confirmDialog == null)
                        throw new InvalidOperationException("Для перезаписи сохранения требуется окно подтверждения.");

                    _confirmingNewGame = true;
                    bool confirmed;

                    try
                    {
                        confirmed = await _confirmDialog.Ask(TextDictionary.TranslateOrKey(_confirmNewGameKey));
                    }
                    finally
                    {
                        _confirmingNewGame = false;
                    }

                    if (!confirmed || _disposed || _host.IsCheckingAutosave || _host.Stage != GameStage.Menu)
                        return;
                }

                _host.StartNewGame();
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogException(exception);
            }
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
