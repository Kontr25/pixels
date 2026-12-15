using StarterKit.Localization;
using StarterKit.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Vortex.Tools.UI.Attributes;
using Vortex.Tools.UI.StateSwitcher;

namespace Game.ShopView
{
    /// <summary>
    /// Окно магазина с портретом и именем текущего гостя. В пустом магазине скрывается через переключатель.
    /// </summary>
    public sealed class ShopGuestWindowView : MonoBehaviour
    {
        /// <summary>
        /// Переключатель видимости гостя в окне магазина.
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _visibilitySwitcher;

        /// <summary>
        /// Изображение текущего гостя.
        /// </summary>
        [SerializeField] private Image _guestImage;

        /// <summary>
        /// Поле имени текущего гостя.
        /// </summary>
        [SerializeField] private TMP_Text _guestNameText;

        /// <summary>
        /// Текущий ключ локализации имени показанного гостя.
        /// </summary>
        private string _currentNameKey = string.Empty;

        /// <summary>
        /// Подписан ли компонент на смену языка словаря.
        /// </summary>
        private bool _prepared;

        /// <summary>
        /// Подписывается на смену языка для обновления имени гостя.
        /// </summary>
        public void Prepare()
        {
            if (_prepared)
                return;

            _prepared = true;
            TextDictionary.LanguageChanged += RefreshText;
        }

        /// <summary>
        /// Снимает подписку на смену языка.
        /// </summary>
        public void DisposeView()
        {
            if (!_prepared)
                return;

            _prepared = false;
            TextDictionary.LanguageChanged -= RefreshText;
        }

        /// <summary>
        /// Показывает гостя с указанным спрайтом и ключом имени.
        /// </summary>
        public void ShowGuest(Sprite sprite, string nameKey)
        {
            _currentNameKey = nameKey ?? string.Empty;

            if (_guestImage != null)
                _guestImage.sprite = sprite;

            RefreshText();

            if (_visibilitySwitcher != null)
                _visibilitySwitcher.Set(VisibilityState.Visible);
        }

        /// <summary>
        /// Прячет гостя в окне магазина.
        /// </summary>
        public void HideGuest()
        {
            _currentNameKey = string.Empty;

            if (_guestNameText != null)
                _guestNameText.text = string.Empty;

            if (_visibilitySwitcher != null)
                _visibilitySwitcher.Set(VisibilityState.Hidden);
        }

        /// <summary>
        /// Обновляет отображаемое имя гостя из словаря локализации.
        /// </summary>
        private void RefreshText()
        {
            if (_guestNameText != null)
                _guestNameText.text = TextDictionary.TranslateOrKey(_currentNameKey);
        }

        /// <summary>
        /// Гарантирует снятие подписки при уничтожении объекта.
        /// </summary>
        private void OnDestroy()
        {
            DisposeView();
        }
    }
}
