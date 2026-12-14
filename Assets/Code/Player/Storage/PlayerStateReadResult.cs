namespace Game.Player
{
    /// <summary>
    /// Исход чтения снимка состояния игрока с носителя.
    /// </summary>
    public enum PlayerStateReadResult
    {
        /// <summary>
        /// Файл сохранения отсутствует.
        /// </summary>
        Missing = 0,

        /// <summary>
        /// Файл прочитан и прошёл проверку целостности всех секций.
        /// </summary>
        Ok = 1,

        /// <summary>
        /// Файл повреждён, не разбирается или указан недопустимый идентификатор; сам файл не трогался.
        /// </summary>
        Unreadable = 2
    }
}
