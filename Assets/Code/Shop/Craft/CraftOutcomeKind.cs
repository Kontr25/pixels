namespace Game.Shop
{
    /// <summary>
    /// Исход запуска режима крафта.
    /// </summary>
    public enum CraftOutcomeKind
    {
        /// <summary>
        /// Товар успешно изготовлен.
        /// </summary>
        Succeeded = 0,

        /// <summary>
        /// Изготовление провалено.
        /// </summary>
        Failed = 1,

        /// <summary>
        /// Режим крафта прерван выходом в главное меню.
        /// </summary>
        Cancelled = 2
    }
}
