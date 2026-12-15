namespace Game.ShopView
{
    /// <summary>
    /// Данные одного недостающего ингредиента, который сейчас закрыт или непродажен в магазине.
    /// </summary>
    public readonly struct ResourceShopMissingUnavailableViewData
    {
        /// <summary>
        /// Создаёт данные недоступного к покупке недостающего ингредиента.
        /// </summary>
        public ResourceShopMissingUnavailableViewData(string ingredientId, int missingAmount)
        {
            IngredientId = ingredientId ?? string.Empty;
            MissingAmount = missingAmount < 0 ? 0 : missingAmount;
        }

        /// <summary>
        /// Идентификатор недоступного к покупке ингредиента.
        /// </summary>
        public string IngredientId { get; }

        /// <summary>
        /// Недостающее количество штук для сборки выбранного товара.
        /// </summary>
        public int MissingAmount { get; }
    }
}
