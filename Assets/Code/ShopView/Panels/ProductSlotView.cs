using System;
using System.Collections.Generic;
using StarterKit.Tooltips;
using StarterKit.UI;
using UnityEngine;
using UnityEngine.UI;
using Vortex.Tools.UI.Attributes;
using Vortex.Tools.UI.StateSwitcher;

namespace Game.ShopView
{
    /// <summary>
    /// Один слот товара на панели выбора: кнопка, иконка товара, триггер всплывающей подсказки
    /// и переключатель дискретного состояния слота.
    /// </summary>
    public sealed class ProductSlotView : MonoBehaviour
    {
        /// <summary>
        /// Кнопка выбора товара.
        /// </summary>
        [SerializeField] private StateButton _button;

        /// <summary>
        /// Изображение иконки товара внутри кнопки.
        /// </summary>
        [SerializeField] private Image _iconImage;

        /// <summary>
        /// Триггер всплывающей подсказки товара из <see cref="StarterKit.Tooltips"/>.
        /// </summary>
        [SerializeField] private TooltipTrigger _tooltipTrigger;

        /// <summary>
        /// Переключатель видимости содержимого слота (скрыт или виден).
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _visibilitySwitcher;

        /// <summary>
        /// Переключатель визуального состояния слота (доступен или отброшен).
        /// </summary>
        [StateSwitcher(typeof(ProductSlotState))]
        [SerializeField] private UIStateSwitcher _stateSwitcher;

        /// <summary>
        /// Индекс слота в панели.
        /// </summary>
        private int _index;

        /// <summary>
        /// Выполнялась ли подписка слота.
        /// </summary>
        private bool _prepared;

        /// <summary>
        /// Игрок нажал на этот слот товара.
        /// </summary>
        public event Action<int> Clicked;

        /// <summary>
        /// Запоминает индекс слота и подписывается на кнопку.
        /// </summary>
        public void Prepare(int index)
        {
            _index = index;

            if (_prepared)
                return;

            _prepared = true;

            if (_button != null)
                _button.Clicked += OnButtonClicked;
        }

        /// <summary>
        /// Снимает подписку с кнопки слота.
        /// </summary>
        public void DisposeView()
        {
            if (!_prepared)
                return;

            _prepared = false;

            if (_button != null)
                _button.Clicked -= OnButtonClicked;
        }

        /// <summary>
        /// Настраивает слот: иконку, видимость, визуальное состояние, доступность кнопки и подсказку с рецептом.
        /// </summary>
        public void Set(
            string tooltipId,
            Sprite icon,
            ProductSlotState state,
            IReadOnlyList<ProductRecipeLineViewData> recipeLines = null)
        {
            if (_iconImage != null)
                _iconImage.sprite = icon;

            if (_visibilitySwitcher != null)
                _visibilitySwitcher.Set(state == ProductSlotState.Hidden ? VisibilityState.Hidden : VisibilityState.Visible);

            if (_stateSwitcher != null)
                _stateSwitcher.Set(state);

            if (_button != null)
                _button.SetInteractable(
                    state == ProductSlotState.Available || state == ProductSlotState.InsufficientIngredients);

            if (_tooltipTrigger != null)
            {
                if (state == ProductSlotState.Hidden || string.IsNullOrEmpty(tooltipId))
                    _tooltipTrigger.ClearTooltip();
                else if (recipeLines != null && recipeLines.Count > 0)
                    _tooltipTrigger.SetTooltip(tooltipId, recipeLines);
                else
                    _tooltipTrigger.SetTooltip(tooltipId);
            }
        }

        /// <summary>
        /// Передаёт индекс нажатого слота товара наружу.
        /// </summary>
        private void OnButtonClicked(StateButton button)
        {
            Clicked?.Invoke(_index);
        }

        /// <summary>
        /// Снимает подписку при уничтожении объекта.
        /// </summary>
        private void OnDestroy()
        {
            DisposeView();
        }
    }
}
