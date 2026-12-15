using System;
using System.Collections.Generic;

namespace Game.ShopView
{
    /// <summary>
    /// Полный снимок данных для отрисовки всплывающей панели магазина ресурсов и обмена валют.
    /// </summary>
    public readonly struct ResourceShopViewData
    {
        /// <summary>
        /// Создаёт полный снимок состояния панели магазина ресурсов и обмена.
        /// </summary>
        public ResourceShopViewData(
            ResourceShopTab activeTab,
            IReadOnlyList<ResourceShopItemViewData> items,
            bool isFilterActive,
            IReadOnlyList<ResourceShopMissingUnavailableViewData> unavailableMissing,
            ResourceShopCartViewData cart,
            ResourceShopExchangeViewData exchange)
        {
            ActiveTab = activeTab;
            Items = items ?? Array.Empty<ResourceShopItemViewData>();
            IsFilterActive = isFilterActive;
            UnavailableMissing = unavailableMissing ?? Array.Empty<ResourceShopMissingUnavailableViewData>();
            Cart = cart;
            Exchange = exchange;
        }

        /// <summary>
        /// Активная вкладка панели (ингредиенты или обмен валют).
        /// </summary>
        public ResourceShopTab ActiveTab { get; }

        /// <summary>
        /// Видимые строки каталога ингредиентов.
        /// </summary>
        public IReadOnlyList<ResourceShopItemViewData> Items { get; }

        /// <summary>
        /// Включён ли сейчас режим фильтра недостающих ингредиентов для выбранного товара.
        /// </summary>
        public bool IsFilterActive { get; }

        /// <summary>
        /// Недостающие для выбранного товара ингредиенты, недоступные к покупке в магазине.
        /// </summary>
        public IReadOnlyList<ResourceShopMissingUnavailableViewData> UnavailableMissing { get; }

        /// <summary>
        /// Состояние подвала корзины покупок.
        /// </summary>
        public ResourceShopCartViewData Cart { get; }

        /// <summary>
        /// Состояние секции обмена валют.
        /// </summary>
        public ResourceShopExchangeViewData Exchange { get; }
    }
}
