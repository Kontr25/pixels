using System;
using System.Collections.Generic;
using Game.Modifiers;

namespace Game.Shop
{
    /// <summary>
    /// Плоский сериализуемый снимок одного запланированного визита очереди дня.
    /// </summary>
    [Serializable]
    public sealed class PlannedVisitSnapshot
    {
        /// <summary>
        /// Идентификатор гостя.
        /// </summary>
        public string GuestId;

        /// <summary>
        /// Идентификатор выбранного скина гостя.
        /// </summary>
        public string SkinId;

        /// <summary>
        /// Идентификатор заказа.
        /// </summary>
        public string OrderId;

        /// <summary>
        /// Ключ заскриптованного визита (пусто для рядовых и сюжетных).
        /// </summary>
        public string ScriptedVisitId;

        /// <summary>
        /// Опциональный ключ дополнительного интерактива после обслуживания.
        /// </summary>
        public string PostServiceInteractiveId;

        /// <summary>
        /// Является ли визит повторным приходом перенесённого заскриптованного гостя.
        /// </summary>
        public bool IsRetry;

        /// <summary>
        /// Сколько ещё повторных попыток останется при провале этого визита.
        /// </summary>
        public int RetriesRemainingOnFail;

        /// <summary>
        /// Последний допустимый 0-based индекс дня в текущем биоме для переноса (−1, если перенос невозможен).
        /// </summary>
        public int LastValidDayIndex;

        /// <summary>
        /// Числовой код правила позиции при переносе.
        /// </summary>
        public int RetryPlacement;

        /// <summary>
        /// Желаемая 1-based позиция в очереди при переносе.
        /// </summary>
        public int RetryPlacementIndex;

        /// <summary>
        /// Отключён ли таймер обслуживания для этого визита.
        /// </summary>
        public bool DisableTimer;

        /// <summary>
        /// Дополнительные модификаторы этого визита.
        /// </summary>
        public List<ModifierEntry> VisitModifiers = new List<ModifierEntry>();

        /// <summary>
        /// Создаёт плоский снимок из живого визита очереди дня.
        /// </summary>
        public static PlannedVisitSnapshot FromVisit(PlannedVisit visit)
        {
            if (visit == null)
                throw new ArgumentNullException(nameof(visit));

            var modifiers = new List<ModifierEntry>();

            if (visit.VisitModifiers != null)
            {
                for (var index = 0; index < visit.VisitModifiers.Count; index++)
                    if (visit.VisitModifiers[index] != null)
                        modifiers.Add(visit.VisitModifiers[index].Clone());
            }

            return new PlannedVisitSnapshot
            {
                GuestId = visit.Guest.Id,
                SkinId = visit.SkinId,
                OrderId = visit.Order.Id,
                ScriptedVisitId = visit.ScriptedVisitId,
                PostServiceInteractiveId = visit.PostServiceInteractiveId,
                IsRetry = visit.IsRetry,
                RetriesRemainingOnFail = visit.RetriesRemainingOnFail,
                LastValidDayIndex = visit.LastValidDayIndex,
                RetryPlacement = (int)visit.RetryPlacement,
                RetryPlacementIndex = visit.RetryPlacementIndex,
                DisableTimer = visit.DisableTimer,
                VisitModifiers = modifiers
            };
        }
    }
}
