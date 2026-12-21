namespace Game.ShopView
{
    /// <summary>
    /// Визуальное состояние карточки скина или аутфита на панели гардероба для <see cref="Vortex.Tools.UI.StateSwitcher.UIStateSwitcher"/>.
    /// </summary>
    public enum WardrobeItemVisualState
    {
        /// <summary>
        /// Позиция закрыта (отображается с замком).
        /// </summary>
        Locked = 0,

        /// <summary>
        /// Позиция доступна к покупке или бесплатному получению.
        /// </summary>
        Available = 1,

        /// <summary>
        /// Позиция открыта, но сейчас не надета.
        /// </summary>
        Owned = 2,

        /// <summary>
        /// Позиция надета на Хорни прямо сейчас.
        /// </summary>
        Equipped = 3
    }
}
