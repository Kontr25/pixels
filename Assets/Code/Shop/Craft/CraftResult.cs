namespace Game.Shop
{
    /// <summary>
    /// Результат работы режима крафта.
    /// </summary>
    public readonly struct CraftResult
    {
        /// <summary>
        /// Создаёт результат режима крафта с указанным исходом.
        /// </summary>
        public CraftResult(CraftOutcomeKind outcome)
        {
            Outcome = outcome;
        }

        /// <summary>
        /// Исход изготовления товара.
        /// </summary>
        public CraftOutcomeKind Outcome { get; }
    }
}
