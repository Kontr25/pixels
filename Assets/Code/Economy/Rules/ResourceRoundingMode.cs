namespace Game.Economy
{
    /// <summary>
    /// Правило округления расхода ингредиентов при применении модификатора экономии ресурса.
    /// </summary>
    public enum ResourceRoundingMode
    {
        /// <summary>
        /// Округление вверх до целой штуки.
        /// </summary>
        RoundUp = 0,

        /// <summary>
        /// Округление к ближайшему целому (половина вверх).
        /// </summary>
        RoundNearest = 1,

        /// <summary>
        /// Округление вниз до целой штуки.
        /// </summary>
        RoundDown = 2
    }
}
