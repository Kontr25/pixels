using System;

namespace Game.Shop
{
    /// <summary>
    /// Запись об отложенном повторном приходе неуспешно обслуженного заскриптованного гостя в пределах его биома.
    /// </summary>
    [Serializable]
    public sealed class PendingScriptedRetry
    {
        /// <summary>
        /// Уникальный идентификатор заскриптованного визита.
        /// </summary>
        public string ScriptedVisitId;

        /// <summary>
        /// Идентификатор биома, которому принадлежит перенос.
        /// </summary>
        public string OriginBiomeId;

        /// <summary>
        /// Идентификатор гостя.
        /// </summary>
        public string GuestId;

        /// <summary>
        /// Фиксированный скин гостя.
        /// </summary>
        public string SkinId;

        /// <summary>
        /// Идентификатор фиксированного заказа.
        /// </summary>
        public string OrderId;

        /// <summary>
        /// Опциональный ключ дополнительного интерактива после обслуживания.
        /// </summary>
        public string PostServiceInteractiveId;

        /// <summary>
        /// Правило расстановки в очереди дня при повторном приходе.
        /// </summary>
        public VisitQueuePlacement Placement;

        /// <summary>
        /// Желаемая 1-based позиция в очереди при повторном приходе.
        /// </summary>
        public int PlacementIndex;

        /// <summary>
        /// Оставшееся число повторных попыток (включая запланированную).
        /// </summary>
        public int RetriesRemaining;

        /// <summary>
        /// 0-based индекс дня в биоме, на который запланирован повторный визит.
        /// </summary>
        public int ScheduledDayIndex;

        /// <summary>
        /// Последний допустимый 0-based индекс дня в биоме для этого переноса.
        /// </summary>
        public int LastValidDayIndex;
    }
}
