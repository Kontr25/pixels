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
    /// Карточка одной позиции гардероба Хорни (скина, аутфита или базового вида): иконка, название,
    /// всплывающая подсказка, блок ненулевых валют цены, свитчеры состояния и кнопка действия.
    /// </summary>
    public sealed class WardrobeItemView : MonoBehaviour
    {
        /// <summary>
        /// Переключатель видимости карточки в пуле списка.
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _visibilitySwitcher;

        /// <summary>
        /// Переключатель состояния позиции гардероба (закрыта, доступна, открыта, надета).
        /// </summary>
        [StateSwitcher(typeof(WardrobeItemVisualState))]
        [SerializeField] private UIStateSwitcher _stateSwitcher;

        /// <summary>
        /// Переключатель рамки выделения выбранного для просмотра скина.
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _selectedSwitcher;

        /// <summary>
        /// Переключатель подписи и вида кнопки действия (закрыто, купить, получить, надеть, надето).
        /// </summary>
        [StateSwitcher(typeof(WardrobeActionButtonState))]
        [SerializeField] private UIStateSwitcher _actionButtonStateSwitcher;

        /// <summary>
        /// Кнопка выбора карточки скина для просмотра его аутфитов.
        /// </summary>
        [SerializeField] private StateButton _selectButton;

        /// <summary>
        /// Кнопка действия карточки (покупка, получение или надевание).
        /// </summary>
        [SerializeField] private StateButton _actionButton;

        /// <summary>
        /// Изображение иконки скина или аутфита.
        /// </summary>
        [SerializeField] private Image _iconImage;

        /// <summary>
        /// Текстовое поле динамического названия скина или аутфита.
        /// </summary>
        [SerializeField] private TMP_Text _nameText;

        /// <summary>
        /// Триггер стандартной всплывающей подсказки по идентификатору скина или аутфита.
        /// </summary>
        [SerializeField] private TooltipTrigger _tooltipTrigger;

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
        /// Последние привязанные данные карточки.
        /// </summary>
        private WardrobeItemViewData _data;

        /// <summary>
        /// Ключ локализации динамического названия (пусто для карточки базового вида).
        /// </summary>
        private string _nameKey = string.Empty;

        /// <summary>
        /// Привязаны ли сейчас актуальные данные к карточке.
        /// </summary>
        private bool _hasData;

        /// <summary>
        /// Подписана ли карточка на кнопки и смену языка.
        /// </summary>
        private bool _prepared;

        /// <summary>
        /// Нажата область выбора скина (передаёт идентификатор скина).
        /// </summary>
        public event Action<string> SelectClicked;

        /// <summary>
        /// Нажата кнопка действия карточки (передаёт актуальные данные карточки).
        /// </summary>
        public event Action<WardrobeItemViewData> ActionClicked;

        /// <summary>
        /// Подписывается на кнопки карточки и смену языка словаря.
        /// </summary>
        public void Prepare()
        {
            if (_prepared)
                return;

            _prepared = true;

            if (_selectButton != null)
                _selectButton.Clicked += OnSelectClicked;

            if (_actionButton != null)
                _actionButton.Clicked += OnActionClicked;

            TextDictionary.LanguageChanged += RefreshName;
        }

        /// <summary>
        /// Снимает подписки карточки.
        /// </summary>
        public void DisposeView()
        {
            if (!_prepared)
                return;

            _prepared = false;

            if (_selectButton != null)
                _selectButton.Clicked -= OnSelectClicked;

            if (_actionButton != null)
                _actionButton.Clicked -= OnActionClicked;

            TextDictionary.LanguageChanged -= RefreshName;
        }

        /// <summary>
        /// Отображает карточку скина Хорни по каталогу вида скинов.
        /// </summary>
        public void BindSkin(WardrobeItemViewData data, HorneySkinLookCatalog skinLooks)
        {
            Sprite icon = null;
            var nameKey = data.SkinId;

            if (skinLooks != null && skinLooks.TryGetEntry(data.SkinId, out var entry))
            {
                icon = entry.ResolvedIcon;
                nameKey = entry.NameKey;
            }

            BindCommon(data, icon, nameKey, data.SkinId, updateDynamicName: true);
        }

        /// <summary>
        /// Отображает карточку аутфита Хорни по каталогу вида аутфитов.
        /// </summary>
        public void BindOutfit(WardrobeItemViewData data, HorneyOutfitLookCatalog outfitLooks)
        {
            Sprite icon = null;
            var nameKey = data.ItemId;

            if (outfitLooks != null && outfitLooks.TryGetEntry(data.ItemId, out var entry))
            {
                icon = entry.ResolvedIcon;
                nameKey = entry.NameKey;
            }

            BindCommon(data, icon, nameKey, data.ItemId, updateDynamicName: true);
        }

        /// <summary>
        /// Отображает карточку «Базовый вид» выбранного скина (подпись хранится в префабе через LocalizedLabel).
        /// </summary>
        public void BindBaseLook(WardrobeItemViewData data, HorneySkinLookCatalog skinLooks)
        {
            Sprite icon = null;

            if (skinLooks != null && skinLooks.TryGetEntry(data.SkinId, out var entry))
                icon = entry.ResolvedIcon;

            BindCommon(data, icon, string.Empty, data.SkinId, updateDynamicName: false);
        }

        /// <summary>
        /// Скрывает карточку и очищает привязанную подсказку.
        /// </summary>
        public void Hide()
        {
            _hasData = false;
            _data = default;
            _nameKey = string.Empty;

            if (_tooltipTrigger != null)
                _tooltipTrigger.ClearTooltip();

            if (_visibilitySwitcher != null)
                _visibilitySwitcher.Set(VisibilityState.Hidden);
        }

        /// <summary>
        /// Применяет общие визуальные поля карточки: иконку, название, подсказку, цены и состояния свитчеров.
        /// </summary>
        private void BindCommon(
            WardrobeItemViewData data,
            Sprite icon,
            string nameKey,
            string tooltipId,
            bool updateDynamicName)
        {
            _data = data;
            _hasData = true;
            _nameKey = updateDynamicName ? nameKey ?? string.Empty : string.Empty;

            if (_iconImage != null)
                _iconImage.sprite = icon;

            if (updateDynamicName)
                RefreshName();

            if (_tooltipTrigger != null)
            {
                if (!string.IsNullOrEmpty(tooltipId))
                    _tooltipTrigger.SetTooltip(tooltipId);
                else
                    _tooltipTrigger.ClearTooltip();
            }

            var culture = TextDictionary.Culture;

            if (_coinsCostSwitcher != null)
                _coinsCostSwitcher.Set(data.CoinsCost > 0 ? VisibilityState.Visible : VisibilityState.Hidden);

            if (_coinsCostText != null)
                _coinsCostText.text = data.CoinsCost.ToString(culture);

            if (_lustCostSwitcher != null)
                _lustCostSwitcher.Set(data.LustCost > 0 ? VisibilityState.Visible : VisibilityState.Hidden);

            if (_lustCostText != null)
                _lustCostText.text = data.LustCost.ToString(culture);

            if (_stateSwitcher != null)
                _stateSwitcher.Set(data.State);

            if (_selectedSwitcher != null)
                _selectedSwitcher.Set(data.IsSelected ? VisibilityState.Visible : VisibilityState.Hidden);

            if (_actionButtonStateSwitcher != null)
                _actionButtonStateSwitcher.Set(data.ActionState);

            if (_actionButton != null)
                _actionButton.SetInteractable(data.CanPerformAction);

            if (_visibilitySwitcher != null)
                _visibilitySwitcher.Set(VisibilityState.Visible);
        }

        /// <summary>
        /// Обновляет динамическое локализованное название скина или аутфита при смене языка.
        /// </summary>
        private void RefreshName()
        {
            if (!_hasData || _data.IsBaseLook || _nameText == null)
                return;

            _nameText.text = string.IsNullOrEmpty(_nameKey)
                ? string.Empty
                : TextDictionary.TranslateOrKey(_nameKey);
        }

        /// <summary>
        /// Пробрасывает нажатие области выбора скина наружу.
        /// </summary>
        private void OnSelectClicked(StateButton button)
        {
            if (_hasData && !string.IsNullOrEmpty(_data.SkinId))
                SelectClicked?.Invoke(_data.SkinId);
        }

        /// <summary>
        /// Пробрасывает нажатие кнопки действия карточки наружу.
        /// </summary>
        private void OnActionClicked(StateButton button)
        {
            if (_hasData)
                ActionClicked?.Invoke(_data);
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
