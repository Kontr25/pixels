namespace Game.ShopView
{
    /// <summary>
    /// Направление обмена валют для отображения в слое вида (без зависимости от сборки экономики).
    /// </summary>
    public enum CurrencyExchangeDirectionView
    {
        /// <summary>
        /// Покупка похоти за монеты.
        /// </summary>
        CoinsToLust = 0,

        /// <summary>
        /// Продажа похоти за монеты.
        /// </summary>
        LustToCoins = 1
    }
}
