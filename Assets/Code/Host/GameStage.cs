namespace Game.Host
{
    /// <summary>
    /// Что сейчас открыто в игре.
    /// </summary>
    public enum GameStage
    {
        /// <summary>
        /// Главное меню.
        /// </summary>
        Menu,

        /// <summary>
        /// Переход между меню и сценой: ничего не открыто, команды игрока не принимаются.
        /// </summary>
        Transition,

        /// <summary>
        /// Идёт сцена.
        /// </summary>
        Scene
    }
}
