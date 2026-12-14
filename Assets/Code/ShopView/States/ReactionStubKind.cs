namespace Game.ShopView
{
    /// <summary>
    /// Вид отображения панели-заглушки реакции или ухода гостя.
    /// </summary>
    public enum ReactionStubKind
    {
        /// <summary>
        /// Обычное успешное обслуживание.
        /// </summary>
        SuccessRegular = 0,

        /// <summary>
        /// Идеальное обслуживание с множителем награды.
        /// </summary>
        SuccessIdeal = 1,

        /// <summary>
        /// Недовольный уход гостя (нулевое настроение или провал крафта).
        /// </summary>
        Failure = 2
    }
}
