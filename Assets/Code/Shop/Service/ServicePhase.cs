namespace Game.Shop
{
    /// <summary>
    /// Текущая фаза обслуживания одного гостя.
    /// </summary>
    public enum ServicePhase
    {
        /// <summary>
        /// Диалог с гостем (возможен отказ от обслуживания).
        /// </summary>
        Dialog = 0,

        /// <summary>
        /// Этап 1 дедукции: выбор гипотезы.
        /// </summary>
        HypothesisSelection = 1,

        /// <summary>
        /// Этап 2 дедукции: выбор товара.
        /// </summary>
        ProductSelection = 2,

        /// <summary>
        /// Изготовление выбранного товара в режиме крафта.
        /// </summary>
        Crafting = 3,

        /// <summary>
        /// Показ сцены реакции после успеха или сцены/реплики ухода при провале.
        /// </summary>
        Reaction = 4,

        /// <summary>
        /// Терминальное состояние: гость успешно обслужен.
        /// </summary>
        Completed = 5,

        /// <summary>
        /// Терминальное состояние: гость ушёл недовольным (нулевое настроение или провал крафта).
        /// </summary>
        Failed = 6,

        /// <summary>
        /// Терминальное состояние: игроку отказано в обслуживании гостя.
        /// </summary>
        Refused = 7
    }
}
