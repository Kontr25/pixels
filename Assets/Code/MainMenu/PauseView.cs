using System;
using StarterKit.UI;
using UnityEngine;
using Vortex.Tools.UI.Attributes;
using Vortex.Tools.UI.StateSwitcher;

namespace Game.MainMenu
{
    /// <summary>
    /// Окно паузы поверх сцены: показывает себя и сообщает о нажатых кнопках. Escape нажимает «Продолжить»
    /// слоем Escape на окне.
    /// </summary>
    public sealed class PauseView : MonoBehaviour
    {
        /// <summary>
        /// Кнопка «Продолжить».
        /// </summary>
        [SerializeField] private StateButton _resumeButton;

        /// <summary>
        /// Кнопка «В меню».
        /// </summary>
        [SerializeField] private StateButton _exitButton;

        /// <summary>
        /// Переключатель видимости окна.
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _visibilitySwitcher;

        /// <summary>
        /// Нажата «Продолжить».
        /// </summary>
        public event Action ResumeClicked;

        /// <summary>
        /// Нажата «В меню».
        /// </summary>
        public event Action ExitClicked;

        /// <summary>
        /// Показывает или прячет окно.
        /// </summary>
        public void SetVisible(bool visible)
        {
            _visibilitySwitcher.Set(visible ? VisibilityState.Visible : VisibilityState.Hidden);
        }

        /// <summary>
        /// Начинает слушать кнопки.
        /// </summary>
        private void Awake()
        {
            _resumeButton.Clicked += OnResumeClicked;
            _exitButton.Clicked += OnExitClicked;
        }

        /// <summary>
        /// Перестаёт слушать кнопки.
        /// </summary>
        private void OnDestroy()
        {
            _resumeButton.Clicked -= OnResumeClicked;
            _exitButton.Clicked -= OnExitClicked;
        }

        /// <summary>
        /// Сообщает о нажатии «Продолжить».
        /// </summary>
        private void OnResumeClicked(StateButton button) => ResumeClicked?.Invoke();

        /// <summary>
        /// Сообщает о нажатии «В меню».
        /// </summary>
        private void OnExitClicked(StateButton button) => ExitClicked?.Invoke();
    }
}
