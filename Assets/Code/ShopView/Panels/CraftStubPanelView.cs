using System;
using StarterKit.Localization;
using StarterKit.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.ShopView
{
    /// <summary>
    /// Панель-заглушка режима крафта: иконка и название выбранного товара и кнопки «Успех» и «Провал».
    /// </summary>
    public sealed class CraftStubPanelView : MonoBehaviour
    {
        /// <summary>
        /// Иконка изготавливаемого товара.
        /// </summary>
        [SerializeField] private Image _productIcon;

        /// <summary>
        /// Название изготавливаемого товара.
        /// </summary>
        [SerializeField] private TMP_Text _productNameText;

        /// <summary>
        /// Кнопка успешного завершения крафта («Успех»).
        /// </summary>
        [SerializeField] private StateButton _succeedButton;

        /// <summary>
        /// Кнопка провала крафта («Провал»).
        /// </summary>
        [SerializeField] private StateButton _failButton;

        /// <summary>
        /// Кнопка открытия магазина ресурсов прямо из режима крафта.
        /// </summary>
        [SerializeField] private StateButton _resourceShopButton;

        /// <summary>
        /// Ключ локализации названия текущего товара.
        /// </summary>
        private string _productNameKey = string.Empty;

        /// <summary>
        /// Выполнялась ли подписка панели.
        /// </summary>
        private bool _prepared;

        /// <summary>
        /// Игрок выбрал исход «Успех».
        /// </summary>
        public event Action SucceedClicked;

        /// <summary>
        /// Игрок выбрал исход «Провал».
        /// </summary>
        public event Action FailClicked;

        /// <summary>
        /// Игрок нажал кнопку открытия магазина ресурсов во время крафта.
        /// </summary>
        public event Action ResourceShopClicked;

        /// <summary>
        /// Подписывается на кнопки заглушки крафта и смену языка.
        /// </summary>
        public void Prepare()
        {
            if (_prepared)
                return;

            _prepared = true;

            if (_succeedButton != null)
                _succeedButton.Clicked += OnSucceedClicked;

            if (_failButton != null)
                _failButton.Clicked += OnFailClicked;

            if (_resourceShopButton != null)
                _resourceShopButton.Clicked += OnResourceShopClicked;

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

            if (_succeedButton != null)
                _succeedButton.Clicked -= OnSucceedClicked;

            if (_failButton != null)
                _failButton.Clicked -= OnFailClicked;

            if (_resourceShopButton != null)
                _resourceShopButton.Clicked -= OnResourceShopClicked;

            TextDictionary.LanguageChanged -= RefreshText;
        }

        /// <summary>
        /// Показывает иконку и название изготавливаемого товара.
        /// </summary>
        public void Bind(Sprite icon, string productNameKey)
        {
            _productNameKey = productNameKey ?? string.Empty;

            if (_productIcon != null)
                _productIcon.sprite = icon;

            RefreshText();
        }

        /// <summary>
        /// Обновляет локализованное название товара.
        /// </summary>
        private void RefreshText()
        {
            if (_productNameText != null)
                _productNameText.text = TextDictionary.TranslateOrKey(_productNameKey);
        }

        /// <summary>
        /// Сообщает о нажатии «Успех».
        /// </summary>
        private void OnSucceedClicked(StateButton button)
        {
            SucceedClicked?.Invoke();
        }

        /// <summary>
        /// Сообщает о нажатии «Провал».
        /// </summary>
        private void OnFailClicked(StateButton button)
        {
            FailClicked?.Invoke();
        }

        /// <summary>
        /// Сообщает о нажатии «Магазин ресурсов».
        /// </summary>
        private void OnResourceShopClicked(StateButton button)
        {
            ResourceShopClicked?.Invoke();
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
