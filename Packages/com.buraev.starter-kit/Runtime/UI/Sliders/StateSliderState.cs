namespace StarterKit.UI
{
    /// <summary>
    /// Положения ползунка со состояниями. Порядок значений совпадает с порядком состояний switcher'а на префабе
    /// и после настройки не меняется.
    /// </summary>
    public enum StateSliderState
    {
        /// <summary>
        /// Обычный: мышь не над ползунком.
        /// </summary>
        Normal = 0,

        /// <summary>
        /// Наведён: мышь над ползунком, кнопка не нажата.
        /// </summary>
        Hovered = 1,

        /// <summary>
        /// Тянут: левая кнопка мыши нажата на ползунке.
        /// </summary>
        Dragged = 2
    }
}
