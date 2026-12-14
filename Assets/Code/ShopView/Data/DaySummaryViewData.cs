namespace Game.ShopView
{
    /// <summary>
    /// Итоговые числа рабочего дня для отображения на экране конца дня.
    /// </summary>
    public readonly struct DaySummaryViewData
    {
        /// <summary>
        /// Создаёт данные итогов рабочего дня.
        /// </summary>
        public DaySummaryViewData(
            int servedCount,
            int refusedCount,
            int failedCount,
            int totalCoinsDelta,
            int totalLustDelta)
        {
            ServedCount = servedCount;
            RefusedCount = refusedCount;
            FailedCount = failedCount;
            TotalCoinsDelta = totalCoinsDelta;
            TotalLustDelta = totalLustDelta;
        }

        /// <summary>
        /// Число успешно обслуженных гостей.
        /// </summary>
        public int ServedCount { get; }

        /// <summary>
        /// Число отказов.
        /// </summary>
        public int RefusedCount { get; }

        /// <summary>
        /// Число недовольных уходов.
        /// </summary>
        public int FailedCount { get; }

        /// <summary>
        /// Суммарное изменение монет за день.
        /// </summary>
        public int TotalCoinsDelta { get; }

        /// <summary>
        /// Суммарное изменение похоти за день.
        /// </summary>
        public int TotalLustDelta { get; }
    }
}
