using System;
using System.Collections.Generic;
using Game.Modifiers;
using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Описание одного сюжетного или заскриптованного визита в расписании рабочего дня:
    /// гость, фиксированные заказ и скин, правило расстановки в очереди, параметры переноса
    /// и опциональный ключ дополнительного интерактива после обслуживания.
    /// </summary>
    [Serializable]
    public sealed class FixedVisitSlot
    {
        /// <summary>
        /// Идентификатор гостя из каталога ключей (допускаются только сюжетные и заскриптованные гости).
        /// </summary>
        [SerializeField, Tooltip("Идентификатор сюжетного или заскриптованного гостя.")]
        private string _guestId;

        /// <summary>
        /// Фиксированный заказ визита (обязателен для заскриптованного гостя; для сюжетного опционален).
        /// </summary>
        [SerializeField, Tooltip("Заказ визита. Обязателен для заскриптованного гостя; для сюжетного опционален.")]
        private OrderAsset _fixedOrder;

        /// <summary>
        /// Фиксированный скин гостя (обязателен для заскриптованного гостя; для сюжетного опционален).
        /// </summary>
        [SerializeField, Tooltip("Фиксированный скин гостя. Обязателен для заскриптованного гостя; для сюжетного опционален.")]
        private string _fixedSkinId;

        /// <summary>
        /// Правило расстановки визита в очереди дня.
        /// </summary>
        [SerializeField, Tooltip("Позиция визита в очереди дня.")]
        private VisitQueuePlacement _placement = VisitQueuePlacement.Random;

        /// <summary>
        /// Желаемая 1-based позиция в очереди (используется при выборе AtIndex).
        /// </summary>
        [SerializeField, Min(1), Tooltip("Желаемый номер места в очереди, начиная с 1 (для режима AtIndex).")]
        private int _placementIndex = 1;

        /// <summary>
        /// Уникальный идентификатор заскриптованного визита в кампании (игнорируется для сюжетных).
        /// </summary>
        [SerializeField, Tooltip("Уникальный ключ заскриптованного визита из каталога ключей.")]
        private string _scriptedVisitId;

        /// <summary>
        /// Максимальное число повторных приходов заскриптованного гостя после первого провала.
        /// </summary>
        [SerializeField, Min(0), Tooltip("Максимум повторных приходов после провала (0 — не переносится).")]
        private int _maxRetries;

        /// <summary>
        /// Сколько следующих дней после исходного визит остаётся актуальным (0 — до конца биома).
        /// </summary>
        [SerializeField, Min(0), Tooltip("Срок актуальности переноса в днях (0 — до конца текущего биома).")]
        private int _retryWindowDays;

        /// <summary>
        /// Опциональный ключ дополнительного интерактива после обслуживания (задел под подглядывание и QTE).
        /// </summary>
        [SerializeField, Tooltip("Опциональный ключ дополнительного интерактива после обслуживания.")]
        private string _postServiceInteractiveId;

        /// <summary>
        /// Отключает таймер обслуживания для этого конкретного фиксированного визита.
        /// </summary>
        [SerializeField, Tooltip("Отключает таймер обслуживания для этого визита.")]
        private bool _disableTimer;

        /// <summary>
        /// Необязательные модификаторы параметров этого фиксированного визита.
        /// </summary>
        [SerializeField, Tooltip("Необязательные модификаторы параметров этого визита.")]
        private List<ModifierEntry> _visitModifiers = new List<ModifierEntry>();

        /// <summary>
        /// Создаёт пустой слот для сериализации Unity.
        /// </summary>
        public FixedVisitSlot()
        {
        }

        /// <summary>
        /// Создаёт настроенный слот фиксированного визита (используется при программной сборке и в проверках).
        /// </summary>
        public FixedVisitSlot(
            string guestId,
            OrderAsset fixedOrder = null,
            string fixedSkinId = "",
            VisitQueuePlacement placement = VisitQueuePlacement.Random,
            int placementIndex = 1,
            string scriptedVisitId = "",
            int maxRetries = 0,
            int retryWindowDays = 0,
            string postServiceInteractiveId = "",
            bool disableTimer = false,
            IEnumerable<ModifierEntry> visitModifiers = null)
        {
            _guestId = guestId ?? string.Empty;
            _fixedOrder = fixedOrder;
            _fixedSkinId = fixedSkinId ?? string.Empty;
            _placement = placement;
            _placementIndex = placementIndex < 1 ? 1 : placementIndex;
            _scriptedVisitId = scriptedVisitId ?? string.Empty;
            _maxRetries = maxRetries < 0 ? 0 : maxRetries;
            _retryWindowDays = retryWindowDays < 0 ? 0 : retryWindowDays;
            _postServiceInteractiveId = postServiceInteractiveId ?? string.Empty;
            _disableTimer = disableTimer;
            _visitModifiers = visitModifiers != null
                ? new List<ModifierEntry>(visitModifiers)
                : new List<ModifierEntry>();
        }

        /// <summary>
        /// Идентификатор гостя.
        /// </summary>
        public string GuestId => _guestId;

        /// <summary>
        /// Фиксированный заказ визита.
        /// </summary>
        public OrderAsset FixedOrder => _fixedOrder;

        /// <summary>
        /// Фиксированный скин гостя.
        /// </summary>
        public string FixedSkinId => _fixedSkinId;

        /// <summary>
        /// Правило расстановки в очереди дня.
        /// </summary>
        public VisitQueuePlacement Placement => _placement;

        /// <summary>
        /// Желаемая 1-based позиция в очереди для режима <see cref="VisitQueuePlacement.AtIndex"/>.
        /// </summary>
        public int PlacementIndex => _placementIndex;

        /// <summary>
        /// Уникальный идентификатор заскриптованного визита.
        /// </summary>
        public string ScriptedVisitId => _scriptedVisitId;

        /// <summary>
        /// Максимальное число повторных приходов после первого провала.
        /// </summary>
        public int MaxRetries => _maxRetries;

        /// <summary>
        /// Число следующих дней актуальности переноса (0 — до конца текущего биома).
        /// </summary>
        public int RetryWindowDays => _retryWindowDays;

        /// <summary>
        /// Опциональный ключ дополнительного интерактива после обслуживания.
        /// </summary>
        public string PostServiceInteractiveId => _postServiceInteractiveId;

        /// <summary>
        /// Отключён ли таймер обслуживания для этого визита.
        /// </summary>
        public bool DisableTimer => _disableTimer;

        /// <summary>Доступ к коллекции VisitModifiers без команд изменения.</summary>
        private ReadOnlyListCache<ModifierEntry> _visitModifiersView;

        /// <summary>
        /// Необязательные модификаторы параметров этого фиксированного визита.
        /// </summary>
        public IReadOnlyList<ModifierEntry> VisitModifiers => _visitModifiersView.Read(_visitModifiers);
    }
}
