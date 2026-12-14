namespace Game.ShopView
{
    /// <summary>
    /// Режим экрана итогов рабочего дня для <see cref="Vortex.Tools.UI.StateSwitcher.UIStateSwitcher"/>.
    /// Порядок значений соответствует порядку состояний в инспекторе и не меняется.
    /// </summary>
    public enum DayEndMode
    {
        /// <summary>
        /// Обычное завершение дня внутри биома: переход на следующий день.
        /// </summary>
        NextDay = 0,

        /// <summary>
        /// Завершение последнего дня биома: переход в следующий биом.
        /// </summary>
        NextBiome = 1,

        /// <summary>
        /// Завершение последнего дня последнего биома: кампания пройдена, доступен только выход в меню.
        /// </summary>
        CampaignComplete = 2
    }
}
