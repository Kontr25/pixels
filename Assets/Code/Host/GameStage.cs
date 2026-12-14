namespace Game.Host
{
    /// <summary>
    /// Текущая стадия верхнего цикла игры.
    /// </summary>
    public enum GameStage
    {
        /// <summary>
        /// Главное меню.
        /// </summary>
        Menu,

        /// <summary>
        /// Переход между меню и днём магазина: команды игрока не принимаются.
        /// </summary>
        Transition,

        /// <summary>
        /// Идёт рабочий день магазина.
        /// </summary>
        ShopDay
    }
}
