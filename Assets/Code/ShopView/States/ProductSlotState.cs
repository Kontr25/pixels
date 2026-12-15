namespace Game.ShopView
{
    /// <summary>
    /// Дискретное состояние одного слота товара.
    /// </summary>
    public enum ProductSlotState
    {
        /// <summary>
        /// Слот скрыт (в списке меньше товаров, чем всего слотов).
        /// </summary>
        Hidden = 0,

        /// <summary>
        /// Товар доступен для выбора.
        /// </summary>
        Available = 1,

        /// <summary>
        /// Товар проверен как неверный и заблокирован до конца заказа.
        /// </summary>
        Rejected = 2,

        /// <summary>
        /// Для рецепта товара не хватает ингредиентов на складе (визуально приглушён, но кликабелен для докупки).
        /// </summary>
        InsufficientIngredients = 3
    }
}
