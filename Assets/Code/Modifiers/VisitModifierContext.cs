namespace Game.Modifiers
{
    /// <summary>
    /// Неизменяемый набор строковых и числовых ключей текущего визита, передаваемый всем источникам модификаторов.
    /// Не зависит от типов магазина и экономики.
    /// </summary>
    public readonly struct VisitModifierContext
    {
        /// <summary>
        /// Создаёт контекст визита для сбора активных модификаторов.
        /// </summary>
        public VisitModifierContext(
            string biomeId,
            int biomeIndex,
            string dayId,
            int dayIndex,
            string guestId,
            string skinId,
            string orderId,
            string scriptedVisitId = "",
            string horneySkinId = "",
            string horneyOutfitId = "")
        {
            BiomeId = biomeId ?? string.Empty;
            BiomeIndex = biomeIndex;
            DayId = dayId ?? string.Empty;
            DayIndex = dayIndex;
            GuestId = guestId ?? string.Empty;
            SkinId = skinId ?? string.Empty;
            OrderId = orderId ?? string.Empty;
            ScriptedVisitId = scriptedVisitId ?? string.Empty;
            HorneySkinId = horneySkinId ?? string.Empty;
            HorneyOutfitId = horneyOutfitId ?? string.Empty;
        }

        /// <summary>
        /// Идентификатор текущего биома.
        /// </summary>
        public string BiomeId { get; }

        /// <summary>
        /// 0-based индекс текущего биома в кампании.
        /// </summary>
        public int BiomeIndex { get; }

        /// <summary>
        /// Идентификатор текущего рабочего дня.
        /// </summary>
        public string DayId { get; }

        /// <summary>
        /// 0-based индекс текущего дня внутри биома.
        /// </summary>
        public int DayIndex { get; }

        /// <summary>
        /// Идентификатор типа обслуживаемого гостя.
        /// </summary>
        public string GuestId { get; }

        /// <summary>
        /// Идентификатор скина обслуживаемого гостя.
        /// </summary>
        public string SkinId { get; }

        /// <summary>
        /// Идентификатор заказа визита.
        /// </summary>
        public string OrderId { get; }

        /// <summary>
        /// Идентификатор заскриптованного визита или пустая строка.
        /// </summary>
        public string ScriptedVisitId { get; }

        /// <summary>
        /// Идентификатор надетого скина Хорни в момент визита или пустая строка.
        /// </summary>
        public string HorneySkinId { get; }

        /// <summary>
        /// Идентификатор надетого аутфита Хорни в момент визита или пустая строка для базового вида.
        /// </summary>
        public string HorneyOutfitId { get; }
    }
}
