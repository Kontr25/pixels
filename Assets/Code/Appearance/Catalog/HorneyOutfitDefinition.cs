using System;
using System.Collections.Generic;
using Game.Modifiers;
using UnityEngine;

namespace Game.Appearance
{
    /// <summary>
    /// Описание одного наряда (аутфита) Хорни в правилах без спрайтов и текстов:
    /// идентификатор, цены, режим доступности и модификаторы визита.
    /// Всегда принадлежит содержащему его <see cref="HorneySkinDefinition"/>.
    /// </summary>
    [Serializable]
    public sealed class HorneyOutfitDefinition
    {
        /// <summary>
        /// Уникальный идентификатор аутфита из каталога ключей.
        /// </summary>
        [SerializeField, Tooltip("Глобально уникальный идентификатор аутфита Хорни из каталога ключей.")]
        private string _id;

        /// <summary>
        /// Цена покупки аутфита в монетах.
        /// </summary>
        [SerializeField, Min(0), Tooltip("Цена покупки аутфита в монетах.")]
        private int _coinsCost;

        /// <summary>
        /// Цена покупки аутфита в похоти.
        /// </summary>
        [SerializeField, Min(0), Tooltip("Цена покупки аутфита в похоти.")]
        private int _lustCost;

        /// <summary>
        /// Режим доступности аутфита для покупки в гардеробе.
        /// </summary>
        [SerializeField, Tooltip("Правило открытия аутфита для покупки в гардеробе.")]
        private AppearanceAvailabilityMode _availabilityMode;

        /// <summary>
        /// 1-based номер биома, начиная с которого аутфит доступен при режиме <see cref="AppearanceAvailabilityMode.FromBiomeDay"/>.
        /// </summary>
        [SerializeField, Min(1), Tooltip("Номер биома (с 1), с которого аутфит доступен при режиме FromBiomeDay.")]
        private int _unlockBiomeNumber = 1;

        /// <summary>
        /// 1-based номер дня внутри биома, начиная с которого аутфит доступен при режиме <see cref="AppearanceAvailabilityMode.FromBiomeDay"/>.
        /// </summary>
        [SerializeField, Min(1), Tooltip("Номер дня внутри биома (с 1), с которого аутфит доступен при режиме FromBiomeDay.")]
        private int _unlockDayNumber = 1;

        /// <summary>
        /// Модификаторы параметров визита, действующие пока надет этот аутфит.
        /// </summary>
        [SerializeField, Tooltip("Модификаторы параметров визита, действующие пока надет этот аутфит.")]
        private List<ModifierEntry> _visitModifiers = new List<ModifierEntry>();

        /// <summary>
        /// Создаёт пустое описание аутфита для сериализации Unity.
        /// </summary>
        public HorneyOutfitDefinition()
        {
        }

        /// <summary>
        /// Создаёт настроенное описание аутфита Хорни.
        /// </summary>
        public HorneyOutfitDefinition(
            string id,
            int coinsCost = 0,
            int lustCost = 0,
            AppearanceAvailabilityMode availabilityMode = AppearanceAvailabilityMode.Always,
            int unlockBiomeNumber = 1,
            int unlockDayNumber = 1,
            IEnumerable<ModifierEntry> visitModifiers = null)
        {
            _id = id ?? string.Empty;
            _coinsCost = coinsCost;
            _lustCost = lustCost;
            _availabilityMode = availabilityMode;
            _unlockBiomeNumber = unlockBiomeNumber;
            _unlockDayNumber = unlockDayNumber;
            _visitModifiers = visitModifiers != null
                ? new List<ModifierEntry>(visitModifiers)
                : new List<ModifierEntry>();
        }

        /// <summary>
        /// Уникальный идентификатор аутфита.
        /// </summary>
        public string Id => _id ?? string.Empty;

        /// <summary>
        /// Цена покупки аутфита в монетах.
        /// </summary>
        public int CoinsCost => _coinsCost;

        /// <summary>
        /// Цена покупки аутфита в похоти.
        /// </summary>
        public int LustCost => _lustCost;

        /// <summary>
        /// Бесплатен ли аутфит (обе цены равны нулю).
        /// </summary>
        public bool IsFree => _coinsCost == 0 && _lustCost == 0;

        /// <summary>
        /// Режим доступности аутфита.
        /// </summary>
        public AppearanceAvailabilityMode AvailabilityMode => _availabilityMode;

        /// <summary>
        /// 1-based номер биома для режима <see cref="AppearanceAvailabilityMode.FromBiomeDay"/>.
        /// </summary>
        public int UnlockBiomeNumber => _unlockBiomeNumber;

        /// <summary>
        /// 1-based номер дня в биоме для режима <see cref="AppearanceAvailabilityMode.FromBiomeDay"/>.
        /// </summary>
        public int UnlockDayNumber => _unlockDayNumber;

        /// <summary>
        /// Модификаторы визита, даваемые этим аутфитом.
        /// </summary>
        public IReadOnlyList<ModifierEntry> VisitModifiers => _visitModifiers;
    }
}
