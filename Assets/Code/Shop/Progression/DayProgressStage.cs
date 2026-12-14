namespace Game.Shop
{
    /// <summary>
    /// Спокойная точка прогресса внутри рабочего дня для сохранения и восстановления.
    /// </summary>
    public enum DayProgressStage
    {
        /// <summary>
        /// Очередь дня ещё не собрана.
        /// </summary>
        NotStarted = 0,

        /// <summary>
        /// Очередь собрана, ожидается утренний инструктаж.
        /// </summary>
        MorningPending = 1,

        /// <summary>
        /// Утро пройдено, игрок в пустом магазине перед следующим гостем.
        /// </summary>
        InDay = 2,

        /// <summary>
        /// Все гости дня обслужены, открыт экран итогов дня.
        /// </summary>
        DayCompleted = 3
    }
}
