namespace Game.Shop
{
    /// <summary>
    /// Правило расстановки фиксированного или перенесённого визита в очереди рабочего дня.
    /// </summary>
    public enum VisitQueuePlacement
    {
        /// <summary>
        /// В начало очереди (первый слот).
        /// </summary>
        First = 0,

        /// <summary>
        /// На заданную 1-based позицию очереди.
        /// </summary>
        AtIndex = 1,

        /// <summary>
        /// В конец очереди (последний слот).
        /// </summary>
        Last = 2,

        /// <summary>
        /// В случайный свободный слот очереди.
        /// </summary>
        Random = 3
    }
}
