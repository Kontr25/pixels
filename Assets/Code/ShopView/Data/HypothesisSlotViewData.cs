namespace Game.ShopView
{
    /// <summary>
    /// Данные одного слота гипотезы для отображения в виде.
    /// </summary>
    public readonly struct HypothesisSlotViewData
    {
        /// <summary>
        /// Создаёт данные отображения слота гипотезы.
        /// </summary>
        public HypothesisSlotViewData(string textKey, HypothesisSlotState state)
        {
            TextKey = textKey ?? string.Empty;
            State = state;
        }

        /// <summary>
        /// Ключ текста гипотезы в словаре локализации.
        /// </summary>
        public string TextKey { get; }

        /// <summary>
        /// Текущее состояние слота.
        /// </summary>
        public HypothesisSlotState State { get; }
    }
}
