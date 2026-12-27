using System;
using System.Collections.Generic;
using Game.Modifiers;

namespace Game.Shop
{
    /// <summary>
    /// Неизменяемое описание одного конкретного визита в собранной очереди рабочего дня:
    /// гость, скин, заказ и параметры заскриптованного визита и его возможного переноса.
    /// </summary>
    public sealed class PlannedVisit
    {
        /// <summary>
        /// Создаёт подготовленный визит очереди дня.
        /// </summary>
        public PlannedVisit(
            GuestAsset guest,
            string skinId,
            OrderAsset order,
            string scriptedVisitId = "",
            string postServiceInteractiveId = "",
            bool isRetry = false,
            int retriesRemainingOnFail = 0,
            int lastValidDayIndex = -1,
            VisitQueuePlacement retryPlacement = VisitQueuePlacement.Random,
            int retryPlacementIndex = 1,
            bool disableTimer = false,
            IEnumerable<ModifierEntry> visitModifiers = null)
        {
            Guest = guest != null ? guest : throw new ArgumentNullException(nameof(guest));
            SkinId = !string.IsNullOrWhiteSpace(skinId)
                ? skinId
                : throw new ArgumentException("Идентификатор скина визита не может быть пустым.", nameof(skinId));
            Order = order != null ? order : throw new ArgumentNullException(nameof(order));
            ScriptedVisitId = scriptedVisitId ?? string.Empty;
            PostServiceInteractiveId = postServiceInteractiveId ?? string.Empty;
            IsRetry = isRetry;
            RetriesRemainingOnFail = retriesRemainingOnFail < 0 ? 0 : retriesRemainingOnFail;
            LastValidDayIndex = lastValidDayIndex;
            RetryPlacement = retryPlacement;
            RetryPlacementIndex = retryPlacementIndex < 1 ? 1 : retryPlacementIndex;
            DisableTimer = disableTimer;
            VisitModifiers = CopyModifiers(visitModifiers);
        }

        /// <summary>
        /// Тип гостя.
        /// </summary>
        public GuestAsset Guest { get; }

        /// <summary>
        /// Идентификатор выбранного или фиксированного скина гостя.
        /// </summary>
        public string SkinId { get; }

        /// <summary>
        /// Выбранный или фиксированный заказ визита.
        /// </summary>
        public OrderAsset Order { get; }

        /// <summary>
        /// Уникальный ключ заскриптованного визита (пусто для рядовых и сюжетных гостей).
        /// </summary>
        public string ScriptedVisitId { get; }

        /// <summary>
        /// Опциональный ключ дополнительного интерактива после обслуживания (задел под Узел 08).
        /// </summary>
        public string PostServiceInteractiveId { get; }

        /// <summary>
        /// Является ли визит повторным приходом перенесённого заскриптованного гостя.
        /// </summary>
        public bool IsRetry { get; }

        /// <summary>
        /// Сколько ещё повторных попыток останется при провале этого визита.
        /// </summary>
        public int RetriesRemainingOnFail { get; }

        /// <summary>
        /// Последний допустимый 0-based индекс дня в текущем биоме для переноса (−1, если перенос невозможен).
        /// </summary>
        public int LastValidDayIndex { get; }

        /// <summary>
        /// Правило расстановки в очереди при переносе на следующий день.
        /// </summary>
        public VisitQueuePlacement RetryPlacement { get; }

        /// <summary>
        /// Желаемая 1-based позиция в очереди при переносе на следующий день.
        /// </summary>
        public int RetryPlacementIndex { get; }

        /// <summary>
        /// Отключён ли таймер обслуживания для этого конкретного визита.
        /// </summary>
        public bool DisableTimer { get; }

        /// <summary>
        /// Неизменяемый список дополнительных модификаторов этого визита.
        /// </summary>
        public IReadOnlyList<ModifierEntry> VisitModifiers { get; }

        /// <summary>
        /// Создаёт независимую копию непустых записей модификаторов.
        /// </summary>
        private static IReadOnlyList<ModifierEntry> CopyModifiers(IEnumerable<ModifierEntry> source)
        {
            if (source == null)
                return Array.Empty<ModifierEntry>();

            var list = new List<ModifierEntry>();

            foreach (var entry in source)
                if (entry != null)
                    list.Add(entry.Clone());

            return list.Count == 0 ? (IReadOnlyList<ModifierEntry>)Array.Empty<ModifierEntry>() : list.AsReadOnly();
        }
    }
}
