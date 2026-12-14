namespace Game.Shop
{
    /// <summary>
    /// Текущая фаза рабочего дня магазина.
    /// </summary>
    public enum ShopDayPhase
    {
        /// <summary>
        /// Утренний инструктаж Делайлы.
        /// </summary>
        MorningBriefing = 0,

        /// <summary>
        /// Свободное время («пустой магазин») до следующего гостя.
        /// </summary>
        FreeTime = 1,

        /// <summary>
        /// Идёт обслуживание текущего гостя.
        /// </summary>
        ServingGuest = 2,

        /// <summary>
        /// Все гости дня обслужены; открыт экран итогов дня.
        /// </summary>
        DayEnd = 3
    }
}
