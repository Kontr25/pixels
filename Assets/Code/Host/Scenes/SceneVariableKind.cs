namespace Game.Host
{
    /// <summary>
    /// Род значения переменной сценария: вернувшаяся из сохранения переменная обязана остаться тем же, чем была.
    /// Порядок не меняется: номер рода лежит в сохранениях игроков.
    /// </summary>
    public enum SceneVariableKind
    {
        /// <summary>
        /// Текст.
        /// </summary>
        Text = 0,

        /// <summary>
        /// Число.
        /// </summary>
        Number = 1,

        /// <summary>
        /// Флаг: да или нет.
        /// </summary>
        Flag = 2
    }
}
