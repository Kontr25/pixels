using System;
using StarterKit.Localization;
using StarterKit.UI;
using TMPro;
using UnityEngine;
using Vortex.Tools.UI.Attributes;
using Vortex.Tools.UI.StateSwitcher;

namespace Game.ShopView
{
    /// <summary>
    /// Панель-заглушка реакции или недовольного ухода гостя: переключатель вида исхода,
    /// поле локализованной реплики (для ухода) и кнопка «Продолжить».
    /// </summary>
    public sealed class ReactionStubPanelView : MonoBehaviour
    {
        /// <summary>
        /// Переключатель вида исхода (обычный успех, идеальный успех, уход).
        /// </summary>
        [StateSwitcher(typeof(ReactionStubKind))]
        [SerializeField] private UIStateSwitcher _kindSwitcher;

        /// <summary>
        /// Поле переведённой реплики ухода (при успехе очищается).
        /// </summary>
        [SerializeField] private TMP_Text _messageText;

        /// <summary>
        /// Кнопка завершения показа реакции («Продолжить»).
        /// </summary>
        [SerializeField] private StateButton _continueButton;

        /// <summary>
        /// Ключ локализации отображаемой реплики.
        /// </summary>
        private string _messageKey = string.Empty;

        /// <summary>
        /// Выполнялась ли подписка панели.
        /// </summary>
        private bool _prepared;

        /// <summary>
        /// Игрок нажал «Продолжить».
        /// </summary>
        public event Action ContinueClicked;

        /// <summary>
        /// Подписывается на кнопку «Продолжить» и смену языка.
        /// </summary>
        public void Prepare()
        {
            if (_prepared)
                return;

            _prepared = true;

            if (_continueButton != null)
                _continueButton.Clicked += OnContinueClicked;

            TextDictionary.LanguageChanged += RefreshText;
        }

        /// <summary>
        /// Снимает подписки панели.
        /// </summary>
        public void DisposeView()
        {
            if (!_prepared)
                return;

            _prepared = false;

            if (_continueButton != null)
                _continueButton.Clicked -= OnContinueClicked;

            TextDictionary.LanguageChanged -= RefreshText;
        }

        /// <summary>
        /// Настраивает вид заглушки исхода и локализованную реплику ухода.
        /// </summary>
        public void Bind(ReactionStubKind kind, string messageKey)
        {
            _messageKey = messageKey ?? string.Empty;

            if (_kindSwitcher != null)
                _kindSwitcher.Set(kind);

            RefreshText();
        }

        /// <summary>
        /// Обновляет переведённую реплику ухода.
        /// </summary>
        private void RefreshText()
        {
            if (_messageText != null)
                _messageText.text = TextDictionary.TranslateOrKey(_messageKey);
        }

        /// <summary>
        /// Сообщает о нажатии «Продолжить».
        /// </summary>
        private void OnContinueClicked(StateButton button)
        {
            ContinueClicked?.Invoke();
        }

        /// <summary>
        /// Снимает подписки при уничтожении объекта.
        /// </summary>
        private void OnDestroy()
        {
            DisposeView();
        }
    }
}
