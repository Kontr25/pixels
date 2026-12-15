using System;
using StarterKit.Localization;
using StarterKit.Tooltips;
using StarterKit.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Vortex.Tools.UI.Attributes;
using Vortex.Tools.UI.StateSwitcher;

namespace Game.ShopView
{
    /// <summary>
    /// Одна строка каталога ингредиентов на панели магазина ресурсов: иконка, название с подсказкой,
    /// текущий остаток на складе, ненулевые валюты цены, кнопки «−»/«+» и счётчик в корзине.
    /// </summary>
    public sealed class ResourceShopItemView : MonoBehaviour
    {
        /// <summary>
        /// Переключатель видимости строки каталога (скрыта или видна).
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _visibilitySwitcher;

        /// <summary>
        /// Переключатель подсветки строки как недостающей для выбранного товара.
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _highlightSwitcher;

        /// <summary>
        /// Иконка ингредиента.
        /// </summary>
        [SerializeField] private Image _iconImage;

        /// <summary>
        /// Текстовое поле переведённого названия ингредиента.
        /// </summary>
        [SerializeField] private TMP_Text _nameText;

        /// <summary>
        /// Триггер всплывающей подсказки ингредиента.
        /// </summary>
        [SerializeField] private TooltipTrigger _tooltipTrigger;

        /// <summary>
        /// Поле текущего остатка ингредиента на складе.
        /// </summary>
        [SerializeField] private TMP_Text _stockText;

        /// <summary>
        /// Переключатель видимости блока цены в монетах (виден только при ненулевой цене).
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _coinsCostSwitcher;

        /// <summary>
        /// Поле числа цены в монетах.
        /// </summary>
        [SerializeField] private TMP_Text _coinsCostText;

        /// <summary>
        /// Переключатель видимости блока цены в похоти (виден только при ненулевой цене).
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _lustCostSwitcher;

        /// <summary>
        /// Поле числа цены в похоти.
        /// </summary>
        [SerializeField] private TMP_Text _lustCostText;

        /// <summary>
        /// Кнопка уменьшения количества ингредиента в корзине («−»).
        /// </summary>
        [SerializeField] private StateButton _decrementButton;

        /// <summary>
        /// Поле числа выбранных штук в корзине.
        /// </summary>
        [SerializeField] private TMP_Text _cartQuantityText;

        /// <summary>
        /// Кнопка увеличения количества ингредиента в корзине («+»).
        /// </summary>
        [SerializeField] private StateButton _incrementButton;

        /// <summary>
        /// Идентификатор ингредиента, привязанного к строке.
        /// </summary>
        private string _ingredientId = string.Empty;

        /// <summary>
        /// Ключ локализации названия ингредиента.
        /// </summary>
        private string _nameKey = string.Empty;

        /// <summary>
        /// Подписана ли строка на кнопки и смену языка.
        /// </summary>
        private bool _prepared;

        /// <summary>
        /// Нажата кнопка увеличения количества этого ингредиента в корзине.
        /// </summary>
        public event Action<string> IncrementClicked;

        /// <summary>
        /// Нажата кнопка уменьшения количества этого ингредиента в корзине.
        /// </summary>
        public event Action<string> DecrementClicked;

        /// <summary>
        /// Подписывается на кнопки строки и смену языка словаря.
        /// </summary>
        public void Prepare()
        {
            if (_prepared)
                return;

            _prepared = true;

            if (_incrementButton != null)
                _incrementButton.Clicked += OnIncrementClicked;

            if (_decrementButton != null)
                _decrementButton.Clicked += OnDecrementClicked;

            TextDictionary.LanguageChanged += RefreshName;
        }

        /// <summary>
        /// Снимает подписки строки.
        /// </summary>
        public void DisposeView()
        {
            if (!_prepared)
                return;

            _prepared = false;

            if (_incrementButton != null)
                _incrementButton.Clicked -= OnIncrementClicked;

            if (_decrementButton != null)
                _decrementButton.Clicked -= OnDecrementClicked;

            TextDictionary.LanguageChanged -= RefreshName;
        }

        /// <summary>
        /// Отображает данные ингредиента и актуальные состояния кнопок корзины.
        /// </summary>
        public void Bind(ResourceShopItemViewData data, IngredientLookCatalog ingredientLooks)
        {
            _ingredientId = data.IngredientId;
            Sprite icon = null;
            _nameKey = data.IngredientId;

            if (ingredientLooks != null && ingredientLooks.TryGetEntry(data.IngredientId, out var entry))
            {
                icon = entry.Icon;
                _nameKey = entry.NameKey;
            }

            if (_iconImage != null)
                _iconImage.sprite = icon;

            RefreshName();

            if (_tooltipTrigger != null)
                _tooltipTrigger.SetTooltip(data.IngredientId);

            var culture = TextDictionary.Culture;

            if (_stockText != null)
                _stockText.text = data.InStock.ToString(culture);

            if (_coinsCostSwitcher != null)
                _coinsCostSwitcher.Set(data.CoinsCost > 0 ? VisibilityState.Visible : VisibilityState.Hidden);

            if (_coinsCostText != null)
                _coinsCostText.text = data.CoinsCost.ToString(culture);

            if (_lustCostSwitcher != null)
                _lustCostSwitcher.Set(data.LustCost > 0 ? VisibilityState.Visible : VisibilityState.Hidden);

            if (_lustCostText != null)
                _lustCostText.text = data.LustCost.ToString(culture);

            if (_cartQuantityText != null)
                _cartQuantityText.text = data.CartQuantity.ToString(culture);

            if (_incrementButton != null)
                _incrementButton.SetInteractable(data.CanIncrement);

            if (_decrementButton != null)
                _decrementButton.SetInteractable(data.CanDecrement);

            if (_highlightSwitcher != null)
                _highlightSwitcher.Set(data.IsHighlightedMissing ? VisibilityState.Visible : VisibilityState.Hidden);

            if (_visibilitySwitcher != null)
                _visibilitySwitcher.Set(VisibilityState.Visible);
        }

        /// <summary>
        /// Скрывает строку каталога и очищает её подсказку.
        /// </summary>
        public void Hide()
        {
            _ingredientId = string.Empty;
            _nameKey = string.Empty;

            if (_tooltipTrigger != null)
                _tooltipTrigger.ClearTooltip();

            if (_visibilitySwitcher != null)
                _visibilitySwitcher.Set(VisibilityState.Hidden);
        }

        /// <summary>
        /// Обновляет локализованное название ингредиента.
        /// </summary>
        private void RefreshName()
        {
            if (_nameText != null)
                _nameText.text = string.IsNullOrEmpty(_nameKey)
                    ? string.Empty
                    : TextDictionary.TranslateOrKey(_nameKey);
        }

        /// <summary>
        /// Пробрасывает нажатие «+» наружу.
        /// </summary>
        private void OnIncrementClicked(StateButton button)
        {
            if (!string.IsNullOrEmpty(_ingredientId))
                IncrementClicked?.Invoke(_ingredientId);
        }

        /// <summary>
        /// Пробрасывает нажатие «−» наружу.
        /// </summary>
        private void OnDecrementClicked(StateButton button)
        {
            if (!string.IsNullOrEmpty(_ingredientId))
                DecrementClicked?.Invoke(_ingredientId);
        }

        /// <summary>
        /// Гарантирует снятие подписок при уничтожении объекта.
        /// </summary>
        private void OnDestroy()
        {
            DisposeView();
        }
    }
}
