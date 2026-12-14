namespace Game.Shop
{
    /// <summary>
    /// Тип клиента магазина: рядовой, заскриптованный или сюжетный.
    /// </summary>
    public enum GuestClientType
    {
        /// <summary>
        /// Рядовой посетитель из общего пула.
        /// </summary>
        Regular = 0,

        /// <summary>
        /// Заскриптованный посетитель с особыми условиями.
        /// </summary>
        Scripted = 1,

        /// <summary>
        /// Сюжетный персонаж.
        /// </summary>
        Story = 2
    }
}
