using System;
using System.Collections.Generic;
using StarterKit.UI;
using UnityEngine;
using Vortex.Tools.UI.Attributes;
using Vortex.Tools.UI.StateSwitcher;

namespace Game.ShopView
{
    /// <summary>
    /// Панель этапа 2 дедукции: до шести слотов товаров с иконками и подсказками рецепта,
    /// кнопка открытия магазина ресурсов и кнопка отпуска гостя при ресурсном тупике.
    /// </summary>
    public sealed class ProductPanelView : MonoBehaviour
    {
        /// <summary>
        /// Фиксированный набор слотов товаров панели.
        /// </summary>
        [SerializeField] private ProductSlotView[] _slots = Array.Empty<ProductSlotView>();

        /// <summary>
        /// Кнопка открытия всплывающей панели магазина ресурсов и обмена.
        /// </summary>
        [SerializeField] private StateButton _resourceShopButton;

        /// <summary>
        /// Кнопка «Отпустить гостя (не хватает ресурсов)» при ресурсном тупике.
        /// </summary>
        [SerializeField] private StateButton _releaseGuestButton;

        /// <summary>
        /// Переключатель видимости кнопки отпуска гостя (скрыта, пока тупика нет).
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _releaseGuestSwitcher;

        /// <summary>
        /// Выполнялась ли подписка панели.
        /// </summary>
        private bool _prepared;

        /// <summary>
        /// Игрок нажал слот товара с указанным индексом.
        /// </summary>
        public event Action<int> SlotClicked;

        /// <summary>
        /// Игрок нажал кнопку открытия магазина ресурсов.
        /// </summary>
        public event Action ResourceShopClicked;

        /// <summary>
        /// Игрок нажал кнопку «Отпустить гостя (не хватает ресурсов)».
        /// </summary>
        public event Action ReleaseGuestClicked;

        /// <summary>
        /// Подготавливает слоты и подписывается на нажатия кнопок панели.
        /// </summary>
        public void Prepare()
        {
            if (_prepared)
                return;

            _prepared = true;

            for (var index = 0; index < _slots.Length; index++)
            {
                if (_slots[index] == null)
                    continue;

                _slots[index].Prepare(index);
                _slots[index].Clicked += OnSlotClicked;
            }

            if (_resourceShopButton != null)
                _resourceShopButton.Clicked += OnResourceShopClicked;

            if (_releaseGuestButton != null)
                _releaseGuestButton.Clicked += OnReleaseGuestClicked;
        }

        /// <summary>
        /// Снимает подписки со всех слотов и кнопок панели.
        /// </summary>
        public void DisposeView()
        {
            if (!_prepared)
                return;

            _prepared = false;

            for (var index = 0; index < _slots.Length; index++)
            {
                if (_slots[index] == null)
                    continue;

                _slots[index].Clicked -= OnSlotClicked;
                _slots[index].DisposeView();
            }

            if (_resourceShopButton != null)
                _resourceShopButton.Clicked -= OnResourceShopClicked;

            if (_releaseGuestButton != null)
                _releaseGuestButton.Clicked -= OnReleaseGuestClicked;
        }

        /// <summary>
        /// Заполняет слоты товаров и обновляет видимость кнопки отпуска гостя при ресурсном тупике.
        /// </summary>
        public void Bind(
            IReadOnlyList<ProductSlotViewData> items,
            ProductLookCatalog productLooks,
            ProductVariantLookCatalog variantLooks = null,
            bool canReleaseGuest = false)
        {
            var count = items != null ? items.Count : 0;

            for (var index = 0; index < _slots.Length; index++)
            {
                if (_slots[index] == null)
                    continue;

                if (index >= count || items[index].State == ProductSlotState.Hidden)
                {
                    _slots[index].Set(string.Empty, null, ProductSlotState.Hidden);
                    continue;
                }

                var item = items[index];
                var icon = ResolveIcon(item, productLooks, variantLooks);
                _slots[index].Set(item.TooltipId, icon, item.State, item.RecipeLines);
            }

            if (_releaseGuestSwitcher != null)
                _releaseGuestSwitcher.Set(canReleaseGuest ? VisibilityState.Visible : VisibilityState.Hidden);

            if (_releaseGuestButton != null)
                _releaseGuestButton.SetInteractable(canReleaseGuest);
        }

        /// <summary>
        /// Подбирает иконку для слота товара: у варианта из каталога вариантов или у базового товара.
        /// </summary>
        private static Sprite ResolveIcon(
            ProductSlotViewData item,
            ProductLookCatalog productLooks,
            ProductVariantLookCatalog variantLooks)
        {
            if (!string.IsNullOrEmpty(item.VariantId)
                && variantLooks != null
                && variantLooks.TryGetEntry(item.VariantId, out var variantEntry))
            {
                return variantEntry.Icon;
            }

            if (productLooks != null && productLooks.TryGetEntry(item.ProductId, out var productEntry))
                return productEntry.Icon;

            return null;
        }

        /// <summary>
        /// Пробрасывает нажатие слота товара наружу.
        /// </summary>
        private void OnSlotClicked(int index)
        {
            SlotClicked?.Invoke(index);
        }

        /// <summary>
        /// Пробрасывает нажатие кнопки открытия магазина ресурсов.
        /// </summary>
        private void OnResourceShopClicked(StateButton button)
        {
            ResourceShopClicked?.Invoke();
        }

        /// <summary>
        /// Пробрасывает нажатие кнопки отпуска гостя при ресурсном тупике.
        /// </summary>
        private void OnReleaseGuestClicked(StateButton button)
        {
            ReleaseGuestClicked?.Invoke();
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
