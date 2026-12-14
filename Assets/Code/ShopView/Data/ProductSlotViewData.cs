namespace Game.ShopView
{
    /// <summary>
    /// Данные одного слота товара для отображения в виде.
    /// </summary>
    public readonly struct ProductSlotViewData
    {
        /// <summary>
        /// Создаёт данные отображения слота товара.
        /// </summary>
        public ProductSlotViewData(string productId, ProductSlotState state)
        {
            ProductId = productId ?? string.Empty;
            State = state;
        }

        /// <summary>
        /// Идентификатор товара (используется для иконки и подсказки).
        /// </summary>
        public string ProductId { get; }

        /// <summary>
        /// Текущее состояние слота.
        /// </summary>
        public ProductSlotState State { get; }
    }
}
