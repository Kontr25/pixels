namespace Game.ShopView
{
    /// <summary>
    /// Дискретное состояние одного слота гипотезы.
    /// </summary>
    public enum HypothesisSlotState
    {
        /// <summary>
        /// Слот скрыт (в заказе меньше вариантов, чем всего слотов).
        /// </summary>
        Hidden = 0,

        /// <summary>
        /// Вариант доступен для выбора.
        /// </summary>
        Available = 1,

        /// <summary>
        /// Вариант выделен игроком до нажатия «Продолжить».
        /// </summary>
        Selected = 2,

        /// <summary>
        /// Вариант проверен как неверный и заблокирован до конца заказа.
        /// </summary>
        Rejected = 3
    }
}
