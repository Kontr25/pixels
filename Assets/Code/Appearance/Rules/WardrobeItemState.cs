namespace Game.Appearance
{
    /// <summary>
    /// Логическое состояние скина или аутфита Хорни в гардеробе игрока.
    /// </summary>
    public enum WardrobeItemState
    {
        /// <summary>
        /// Позиция закрыта: не выполнено хотя бы одно условие открытия.
        /// </summary>
        Locked = 0,

        /// <summary>
        /// Позиция ещё не куплена, но все условия её открытия выполнены.
        /// </summary>
        Available = 1,

        /// <summary>
        /// Позиция открыта (куплена или выдана), но не надета сейчас.
        /// </summary>
        Owned = 2,

        /// <summary>
        /// Позиция надета на Хорни прямо сейчас.
        /// </summary>
        Equipped = 3
    }
}
