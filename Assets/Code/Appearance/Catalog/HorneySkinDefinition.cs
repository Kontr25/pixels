using System;
using System.Collections.Generic;
using Game.Modifiers;
using UnityEngine;

namespace Game.Appearance
{
    /// <summary>
    /// Описание одного уровня внешности (скина) Хорни в правилах без спрайтов и текстов:
    /// идентификатор, цены, режим доступности, опциональный предыдущий скин, модификаторы визита
    /// и привязанные к этому скину аутфиты.
    /// </summary>
    [Serializable]
    public sealed class HorneySkinDefinition
    {
        /// <summary>
        /// Уникальный идентификатор скина Хорни из каталога ключей.
        /// </summary>
        [SerializeField, Tooltip("Уникальный идентификатор скина Хорни из каталога ключей.")]
        private string _id;

        /// <summary>
        /// Цена покупки скина в монетах.
        /// </summary>
        [SerializeField, Min(0), Tooltip("Цена покупки скина в монетах.")]
        private int _coinsCost;

        /// <summary>
        /// Цена покупки скина в похоти.
        /// </summary>
        [SerializeField, Min(0), Tooltip("Цена покупки скина в похоти.")]
        private int _lustCost;

        /// <summary>
        /// Режим доступности скина для покупки в гардеробе.
        /// </summary>
        [SerializeField, Tooltip("Правило открытия скина для покупки в гардеробе.")]
        private AppearanceAvailabilityMode _availabilityMode;

        /// <summary>
        /// 1-based номер биома, начиная с которого скин доступен при режиме <see cref="AppearanceAvailabilityMode.FromBiomeDay"/>.
        /// </summary>
        [SerializeField, Min(1), Tooltip("Номер биома (с 1), с которого скин доступен при режиме FromBiomeDay.")]
        private int _unlockBiomeNumber = 1;

        /// <summary>
        /// 1-based номер дня внутри биома, начиная с которого скин доступен при режиме <see cref="AppearanceAvailabilityMode.FromBiomeDay"/>.
        /// </summary>
        [SerializeField, Min(1), Tooltip("Номер дня внутри биома (с 1), с которого скин доступен при режиме FromBiomeDay.")]
        private int _unlockDayNumber = 1;

        /// <summary>
        /// Опциональный ключ предыдущего скина Хорни, который должен быть открыт до покупки этого скина.
        /// </summary>
        [SerializeField, Tooltip("Опциональный предыдущий скин Хорни, который должен быть уже куплен.")]
        private string _requiredSkinId;

        /// <summary>
        /// Модификаторы параметров визита, действующие пока надет этот скин.
        /// </summary>
        [SerializeField, Tooltip("Модификаторы параметров визита, действующие пока надет этот скин.")]
        private List<ModifierEntry> _visitModifiers = new List<ModifierEntry>();

        /// <summary>
        /// Привязанные к этому скину аутфиты (может быть пустым).
        /// </summary>
        [SerializeField, Tooltip("Аутфиты, привязанные к этому скину Хорни.")]
        private List<HorneyOutfitDefinition> _outfits = new List<HorneyOutfitDefinition>();

        /// <summary>
        /// Создаёт пустое описание скина для сериализации Unity.
        /// </summary>
        public HorneySkinDefinition()
        {
        }

        /// <summary>
        /// Создаёт настроенное описание скина Хорни.
        /// </summary>
        public HorneySkinDefinition(
            string id,
            int coinsCost = 0,
            int lustCost = 0,
            AppearanceAvailabilityMode availabilityMode = AppearanceAvailabilityMode.Always,
            int unlockBiomeNumber = 1,
            int unlockDayNumber = 1,
            string requiredSkinId = "",
            IEnumerable<ModifierEntry> visitModifiers = null,
            IEnumerable<HorneyOutfitDefinition> outfits = null)
        {
            _id = id ?? string.Empty;
            _coinsCost = coinsCost;
            _lustCost = lustCost;
            _availabilityMode = availabilityMode;
            _unlockBiomeNumber = unlockBiomeNumber;
            _unlockDayNumber = unlockDayNumber;
            _requiredSkinId = requiredSkinId ?? string.Empty;
            _visitModifiers = visitModifiers != null
                ? new List<ModifierEntry>(visitModifiers)
                : new List<ModifierEntry>();
            _outfits = outfits != null
                ? new List<HorneyOutfitDefinition>(outfits)
                : new List<HorneyOutfitDefinition>();
        }

        /// <summary>
        /// Уникальный идентификатор скина.
        /// </summary>
        public string Id => _id ?? string.Empty;

        /// <summary>
        /// Цена покупки скина в монетах.
        /// </summary>
        public int CoinsCost => _coinsCost;

        /// <summary>
        /// Цена покупки скина в похоти.
        /// </summary>
        public int LustCost => _lustCost;

        /// <summary>
        /// Бесплатен ли скин (обе цены равны нулю).
        /// </summary>
        public bool IsFree => _coinsCost == 0 && _lustCost == 0;

        /// <summary>
        /// Режим доступности скина.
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
        /// Опциональный ключ требуемого предыдущего скина (пусто, если требования нет).
        /// </summary>
        public string RequiredSkinId => _requiredSkinId ?? string.Empty;

        /// <summary>
        /// Модификаторы визита, даваемые этим скином.
        /// </summary>
        public IReadOnlyList<ModifierEntry> VisitModifiers => _visitModifiers;

        /// <summary>
        /// Аутфиты, привязанные к этому скину.
        /// </summary>
        public IReadOnlyList<HorneyOutfitDefinition> Outfits => _outfits;

        /// <summary>
        /// Ищет аутфит с указанным идентификатором среди аутфитов этого скина.
        /// </summary>
        public bool TryGetOutfit(string outfitId, out HorneyOutfitDefinition outfit)
        {
            outfit = null;

            if (string.IsNullOrEmpty(outfitId) || _outfits == null)
                return false;

            for (var index = 0; index < _outfits.Count; index++)
            {
                var candidate = _outfits[index];

                if (candidate != null && string.Equals(candidate.Id, outfitId, StringComparison.Ordinal))
                {
                    outfit = candidate;
                    return true;
                }
            }

            return false;
        }
    }
}
