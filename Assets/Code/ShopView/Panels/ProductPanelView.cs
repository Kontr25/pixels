using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.ShopView
{
    /// <summary>
    /// Панель этапа 2 дедукции: до шести слотов товаров с иконками и всплывающими подсказками.
    /// </summary>
    public sealed class ProductPanelView : MonoBehaviour
    {
        /// <summary>
        /// Фиксированный набор слотов товаров панели.
        /// </summary>
        [SerializeField] private ProductSlotView[] _slots = Array.Empty<ProductSlotView>();

        /// <summary>
        /// Выполнялась ли подписка панели.
        /// </summary>
        private bool _prepared;

        /// <summary>
        /// Игрок нажал слот товара с указанным индексом.
        /// </summary>
        public event Action<int> SlotClicked;

        /// <summary>
        /// Подготавливает слоты и подписывается на нажатия.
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
        }

        /// <summary>
        /// Снимает подписки со всех слотов товаров.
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
        }

        /// <summary>
        /// Заполняет слоты товаров по данным отображения и каталогу внешнего вида товаров.
        /// </summary>
        public void Bind(IReadOnlyList<ProductSlotViewData> items, ProductLookCatalog productLooks)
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
                Sprite icon = null;

                if (productLooks != null && productLooks.TryGetEntry(item.ProductId, out var entry))
                    icon = entry.Icon;

                _slots[index].Set(item.ProductId, icon, item.State);
            }
        }

        /// <summary>
        /// Пробрасывает нажатие слота товара наружу.
        /// </summary>
        private void OnSlotClicked(int index)
        {
            SlotClicked?.Invoke(index);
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
