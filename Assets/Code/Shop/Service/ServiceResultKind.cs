namespace Game.Shop
{
    /// <summary>
    /// Вид итогового исхода обслуживания одного гостя.
    /// </summary>
    public enum ServiceResultKind
    {
        /// <summary>
        /// Успешное обычное обслуживание (базовая награда).
        /// </summary>
        SuccessRegular = 0,

        /// <summary>
        /// Идеальное обслуживание (приоритетная гипотеза или товар, награда с множителем дня).
        /// </summary>
        SuccessIdeal = 1,

        /// <summary>
        /// Провал из-за падения настроения до нуля.
        /// </summary>
        FailedMood = 2,

        /// <summary>
        /// Провал на этапе изготовления товара.
        /// </summary>
        FailedCraft = 3,

        /// <summary>
        /// Отказ от обслуживания во время диалога.
        /// </summary>
        Refused = 4,

        /// <summary>
        /// Провал обслуживания из-за нехватки ингредиентов и валют на докупку (отпуск гостя при тупике).
        /// </summary>
        FailedNoResources = 5,

        /// <summary>
        /// Провал обслуживания из-за истечения таймера визита.
        /// </summary>
        FailedTimeout = 6
    }
}
