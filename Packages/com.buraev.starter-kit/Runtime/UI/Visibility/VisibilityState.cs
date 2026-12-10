namespace StarterKit.UI
{
    /// <summary>
    /// Видимость элемента интерфейса: общий тип для всех экранов. Порядок значений совпадает с порядком состояний switcher'а
    /// на префабе и после настройки не меняется.
    /// </summary>
    public enum VisibilityState
    {
        /// <summary>
        /// Спрятан.
        /// </summary>
        Hidden = 0,

        /// <summary>
        /// Виден.
        /// </summary>
        Visible = 1
    }
}
