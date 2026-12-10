using System;
using TMPro;
using UnityEngine;
using Vortex.Tools.UI.Attributes;
using Vortex.Tools.UI.StateSwitcher;

namespace StarterKit.UI
{
    /// <summary>
    /// Окно ошибки «заголовок, текст, ОК»: примитив, одно окно на сцену. Заголовок, подпись кнопки и вид окна
    /// живут в префабе. Показывает, что пошло не так, и закрывается кнопкой «ОК» — мышью или Escape
    /// через слой Escape на окне — или показавшим через <see cref="Close"/>. Новая ошибка, пока окно открыто, заменяет текст прежней.
    /// </summary>
    public sealed class ErrorDialog : MonoBehaviour
    {
        /// <summary>
        /// Текст ошибки.
        /// </summary>
        [SerializeField] private TMP_Text _messageLabel;

        /// <summary>
        /// Кнопка «ОК».
        /// </summary>
        [SerializeField] private StateButton _okButton;

        /// <summary>
        /// Переключатель видимости окна.
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _visibilitySwitcher;

        /// <summary>
        /// Открыто ли окно.
        /// </summary>
        public bool IsOpen { get; private set; }

        /// <summary>
        /// Показывает текст ошибки. Окно уже открыто — текст заменяется.
        /// </summary>
        public void Show(string message)
        {
            EnsureConfigured();
            _messageLabel.text = message ?? string.Empty;
            IsOpen = true;
            _visibilitySwitcher.Set(VisibilityState.Visible);
        }

        /// <summary>
        /// Закрывает окно. Закрытое ничего не делает.
        /// </summary>
        public void Close()
        {
            if (!IsOpen)
                return;

            IsOpen = false;
            _visibilitySwitcher.Set(VisibilityState.Hidden);
        }

        /// <summary>
        /// Прячет окно и начинает слушать кнопку.
        /// </summary>
        private void Awake()
        {
            EnsureConfigured();
            _visibilitySwitcher.Set(VisibilityState.Hidden);
            _okButton.Clicked += OnOkClicked;
        }

        /// <summary>
        /// Снимает подписку на кнопку.
        /// </summary>
        private void OnDestroy()
        {
            if (_okButton != null)
                _okButton.Clicked -= OnOkClicked;
        }

        /// <summary>
        /// «ОК»: окно закрывается.
        /// </summary>
        private void OnOkClicked(StateButton button)
        {
            Close();
        }

        /// <summary>
        /// Бросает понятную ошибку, если деталь окна не задана.
        /// </summary>
        private void EnsureConfigured()
        {
            if (_messageLabel == null || _okButton == null || _visibilitySwitcher == null)
                throw new InvalidOperationException(
                    $"Окно ошибки '{name}': нужны текст, кнопка «ОК» и switcher видимости.");
        }
    }
}
