namespace Game.Economy
{
    /// <summary>
    /// Направление операции обмена валют.
    /// </summary>
    public enum CurrencyExchangeDirection
    {
        /// <summary>
        /// Покупка похоти за монеты (отдаются монеты, начисляется похоть).
        /// </summary>
        CoinsToLust = 0,

        /// <summary>
        /// Продажа похоти за монеты (отдаётся похоть, начисляются монеты).
        /// </summary>
        LustToCoins = 1
    }
}
