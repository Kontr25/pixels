using System;
using StarterKit.UI;
using UnityEngine;
using Vortex.Tools.UI.Attributes;
using Vortex.Tools.UI.StateSwitcher;

namespace Game.MainMenu
{
    /// <summary>
    /// Окно главного меню: показывает себя и сообщает о нажатых кнопках. Что делать по нажатию, решает контроллер.
    /// </summary>
    public sealed class MainMenuView : MonoBehaviour
    {
        /// <summary>
        /// Кнопка «Продолжить».
        /// </summary>
        [SerializeField] private StateButton _continueButton;

        /// <summary>
        /// Кнопка «Новая игра».
        /// </summary>
        [SerializeField] private StateButton _newGameButton;

        /// <summary>
        /// Кнопка «Выход».
        /// </summary>
        [SerializeField] private StateButton _quitButton;

        /// <summary>
        /// Переключатель видимости окна.
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _visibilitySwitcher;

        /// <summary>
        /// Переключатель видимости кнопки «Продолжить».
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _continueSwitcher;

        /// <summary>
        /// Нажата «Продолжить».
        /// </summary>
        public event Action ContinueClicked;

        /// <summary>
        /// Нажата «Новая игра».
        /// </summary>
        public event Action NewGameClicked;

        /// <summary>
        /// Нажата «Выход».
        /// </summary>
        public event Action QuitClicked;

        /// <summary>
        /// Показывает меню, с кнопкой «Продолжить» или без неё.
        /// </summary>
        public void Show(bool canContinue)
        {
            _continueSwitcher.Set(canContinue ? VisibilityState.Visible : VisibilityState.Hidden);
            _visibilitySwitcher.Set(VisibilityState.Visible);
        }

        /// <summary>
        /// Прячет меню.
        /// </summary>
        public void Hide()
        {
            _visibilitySwitcher.Set(VisibilityState.Hidden);
        }

        /// <summary>
        /// Начинает слушать кнопки.
        /// </summary>
        private void Awake()
        {
            _continueButton.Clicked += OnContinueClicked;
            _newGameButton.Clicked += OnNewGameClicked;
            _quitButton.Clicked += OnQuitClicked;
        }

        /// <summary>
        /// Перестаёт слушать кнопки.
        /// </summary>
        private void OnDestroy()
        {
            _continueButton.Clicked -= OnContinueClicked;
            _newGameButton.Clicked -= OnNewGameClicked;
            _quitButton.Clicked -= OnQuitClicked;
        }

        /// <summary>
        /// Сообщает о нажатии «Продолжить».
        /// </summary>
        private void OnContinueClicked(StateButton button) => ContinueClicked?.Invoke();

        /// <summary>
        /// Сообщает о нажатии «Новая игра».
        /// </summary>
        private void OnNewGameClicked(StateButton button) => NewGameClicked?.Invoke();

        /// <summary>
        /// Сообщает о нажатии «Выход».
        /// </summary>
        private void OnQuitClicked(StateButton button) => QuitClicked?.Invoke();
    }
}
