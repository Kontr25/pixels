namespace Game.ShopView
{
    /// <summary>
    /// Данные одной строки ингредиента в каталоге всплывающей панели магазина ресурсов.
    /// </summary>
    public readonly struct ResourceShopItemViewData
    {
        /// <summary>
        /// Создаёт данные строки ингредиента для отображения в магазине.
        /// </summary>
        public ResourceShopItemViewData(
            string ingredientId,
            int inStock,
            int coinsCost,
            int lustCost,
            int cartQuantity,
            bool canIncrement,
            bool canDecrement,
            bool isHighlightedMissing)
        {
            IngredientId = ingredientId ?? string.Empty;
            InStock = inStock < 0 ? 0 : inStock;
            CoinsCost = coinsCost < 0 ? 0 : coinsCost;
            LustCost = lustCost < 0 ? 0 : lustCost;
            CartQuantity = cartQuantity < 0 ? 0 : cartQuantity;
            CanIncrement = canIncrement;
            CanDecrement = canDecrement;
            IsHighlightedMissing = isHighlightedMissing;
        }

        /// <summary>
        /// Идентификатор ингредиента (используется для вида и подсказки).
        /// </summary>
        public string IngredientId { get; }

        /// <summary>
        /// Текущий остаток ингредиента на складе игрока.
        /// </summary>
        public int InStock { get; }

        /// <summary>
        /// Цена за одну штуку в монетах (ноль — блок монет скрывается).
        /// </summary>
        public int CoinsCost { get; }

        /// <summary>
        /// Цена за одну штуку в похоти (ноль — блок похоти скрывается).
        /// </summary>
        public int LustCost { get; }

        /// <summary>
        /// Выбранное количество штук в корзине.
        /// </summary>
        public int CartQuantity { get; }

        /// <summary>
        /// Активна ли кнопка увеличения количества в корзине.
        /// </summary>
        public bool CanIncrement { get; }

        /// <summary>
        /// Активна ли кнопка уменьшения количества в корзине.
        /// </summary>
        public bool CanDecrement { get; }

        /// <summary>
        /// Выделяется ли строка как недостающая для выбранного товара.
        /// </summary>
        public bool IsHighlightedMissing { get; }
    }
}
