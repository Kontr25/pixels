namespace Game.ShopView
{
    /// <summary>
    /// Итоговые данные подвала корзины покупок в панели магазина ресурсов.
    /// </summary>
    public readonly struct ResourceShopCartViewData
    {
        /// <summary>
        /// Создаёт данные отображения итогов корзины.
        /// </summary>
        public ResourceShopCartViewData(int totalCoins, int totalLust, bool canPurchase, bool canClear)
        {
            TotalCoins = totalCoins < 0 ? 0 : totalCoins;
            TotalLust = totalLust < 0 ? 0 : totalLust;
            CanPurchase = canPurchase;
            CanClear = canClear;
        }

        /// <summary>
        /// Суммарная стоимость корзины в монетах (ноль — блок монет скрывается).
        /// </summary>
        public int TotalCoins { get; }

        /// <summary>
        /// Суммарная стоимость корзины в похоти (ноль — блок похоти скрывается).
        /// </summary>
        public int TotalLust { get; }

        /// <summary>
        /// Доступна ли кнопка «Купить».
        /// </summary>
        public bool CanPurchase { get; }

        /// <summary>
        /// Доступна ли кнопка «Очистить».
        /// </summary>
        public bool CanClear { get; }
    }
}
