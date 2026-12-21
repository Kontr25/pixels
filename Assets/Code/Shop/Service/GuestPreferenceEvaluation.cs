namespace Game.Shop
{
    /// <summary>
    /// Независимые флаги срабатывания предпочтений гостя и заказа (грин-флаг и ред-флаг) в текущем визите.
    /// </summary>
    public readonly struct GuestPreferenceEvaluation
    {
        /// <summary>
        /// Создаёт результат оценки предпочтений гостя в визите.
        /// </summary>
        public GuestPreferenceEvaluation(bool hasGreenFlag, bool hasRedFlag)
        {
            HasGreenFlag = hasGreenFlag;
            HasRedFlag = hasRedFlag;
        }

        /// <summary>
        /// Сработало ли хотя бы одно правило <see cref="AppearancePreferenceKind.GreenFlag"/> у гостя или заказа.
        /// </summary>
        public bool HasGreenFlag { get; }

        /// <summary>
        /// Сработало ли хотя бы одно правило <see cref="AppearancePreferenceKind.RedFlag"/> у гостя или заказа.
        /// </summary>
        public bool HasRedFlag { get; }
    }
}
