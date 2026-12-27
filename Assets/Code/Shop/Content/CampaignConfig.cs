using System.Collections.Generic;
using Game.Modifiers;
using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Корневой конфиг кампании: упорядоченный список биомов и общие правила обслуживания
    /// (переменная отказа, максимум настроения, штраф за ошибку, множитель идеальной награды
    /// и запасные сцены/реплики ухода).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Shop/Campaign Config", fileName = "CampaignConfig")]
    public sealed class CampaignConfig : ScriptableObject
    {
        /// <summary>
        /// Упорядоченный список биомов кампании.
        /// </summary>
        [SerializeField, Tooltip("Упорядоченный список биомов кампании.")]
        private List<BiomeConfig> _biomes = new List<BiomeConfig>();

        /// <summary>
        /// Имя булевой переменной отказа от обслуживания в сценариях Naninovel.
        /// </summary>
        [SerializeField, Tooltip("Имя булевой переменной сценария, через которую диалог сообщает об отказе.")]
        private string _refuseVariableName;

        /// <summary>
        /// Стартовое и максимальное настроение гостя.
        /// </summary>
        [SerializeField, Min(1), Tooltip("Стартовое и максимальное настроение гостя (Mood).")]
        private int _moodMax = 100;

        /// <summary>
        /// Штраф настроения за одну неверную гипотезу или товар.
        /// </summary>
        [SerializeField, Min(1), Tooltip("Сколько Mood снимается за ошибку выбора гипотезы или товара.")]
        private int _wrongChoiceMoodPenalty = 25;

        /// <summary>
        /// Множитель базовой награды при идеальном обслуживании (приоритетная гипотеза или товар).
        /// </summary>
        [SerializeField, Min(1f), Tooltip("Множитель базовой награды за приоритетный выбор (применяется один раз).")]
        private float _priorityRewardMultiplier = 2f;

        /// <summary>
        /// Отключать ли таймер обслуживания для сюжетных гостей.
        /// </summary>
        [SerializeField, Tooltip("Отключать ли таймер обслуживания для сюжетных гостей (Story).")]
        private bool _disableTimerForStoryGuests = true;

        /// <summary>
        /// Минимально возможная длительность таймера обслуживания после дебаффов (в секундах).
        /// </summary>
        [SerializeField, Min(1f), Tooltip("Минимально возможная длительность таймера обслуживания в секундах.")]
        private float _minServiceTimeSeconds = 5f;

        /// <summary>
        /// Верхний предел шага одного тика таймера для защиты от зависаний кадра (в секундах).
        /// </summary>
        [SerializeField, Min(0.01f), Tooltip("Максимальный шаг одного тика таймера в секундах.")]
        private float _maxTimerTickDeltaSeconds = 0.25f;

        /// <summary>
        /// Общие запасные сцены ухода при провале обслуживания.
        /// </summary>
        [SerializeField, Tooltip("Запасные .nani-сцены ухода, если их нет у заказа и у гостя.")]
        private List<string> _fallbackLeaveScenes = new List<string>();

        /// <summary>
        /// Общие запасные ключи локализации реплик ухода для панели-заглушки.
        /// </summary>
        [SerializeField, Tooltip("Запасные ключи локализации недовольных реплик ухода для заглушки.")]
        private List<string> _fallbackLeaveTextKeys = new List<string>();

        /// <summary>
        /// Модификаторы визита по умолчанию при срабатывании грин-флага предпочтений без индивидуальных правок.
        /// </summary>
        [SerializeField, Tooltip("Модификаторы визита по умолчанию для грин-флага (если в правиле не заданы свои).")]
        private List<ModifierEntry> _defaultGreenFlagModifiers = new List<ModifierEntry>();

        /// <summary>
        /// Модификаторы визита по умолчанию при срабатывании ред-флага предпочтений без индивидуальных правок.
        /// </summary>
        [SerializeField, Tooltip("Модификаторы визита по умолчанию для ред-флага (если в правиле не заданы свои).")]
        private List<ModifierEntry> _defaultRedFlagModifiers = new List<ModifierEntry>();

        /// <summary>
        /// Опциональное имя строковой переменной Naninovel для текущего SkinId Хорни (пусто — не передаётся).
        /// </summary>
        [SerializeField, Tooltip("Опциональное имя строковой переменной Naninovel для текущего скина Хорни (пусто — не писать).")]
        private string _horneySkinVariableName;

        /// <summary>
        /// Опциональное имя строковой переменной Naninovel для текущего OutfitId Хорни (пусто — не передаётся).
        /// </summary>
        [SerializeField, Tooltip("Опциональное имя строковой переменной Naninovel для текущего аутфита Хорни (пусто — не писать).")]
        private string _horneyOutfitVariableName;

        /// <summary>
        /// Опциональное имя булевой переменной Naninovel факта срабатывания грин-флага текущего гостя (пусто — не передаётся).
        /// </summary>
        [SerializeField, Tooltip("Опциональное имя булевой переменной Naninovel для грин-флага текущего гостя (пусто — не писать).")]
        private string _guestGreenFlagVariableName;

        /// <summary>
        /// Опциональное имя булевой переменной Naninovel факта срабатывания ред-флага текущего гостя (пусто — не передаётся).
        /// </summary>
        [SerializeField, Tooltip("Опциональное имя булевой переменной Naninovel для ред-флага текущего гостя (пусто — не писать).")]
        private string _guestRedFlagVariableName;

        /// <summary>Доступ к коллекции Biomes без команд изменения.</summary>
        private ReadOnlyListCache<BiomeConfig> _biomesView;

        /// <summary>
        /// Упорядоченный список биомов кампании.
        /// </summary>
        public IReadOnlyList<BiomeConfig> Biomes => _biomesView.Read(_biomes);

        /// <summary>
        /// Имя булевой переменной отказа в сценариях.
        /// </summary>
        public string RefuseVariableName => _refuseVariableName;

        /// <summary>
        /// Максимальное настроение гостя.
        /// </summary>
        public int MoodMax => _moodMax;

        /// <summary>
        /// Штраф настроения за ошибку.
        /// </summary>
        public int WrongChoiceMoodPenalty => _wrongChoiceMoodPenalty;

        /// <summary>
        /// Множитель базовой награды при идеальном обслуживании.
        /// </summary>
        public float PriorityRewardMultiplier => _priorityRewardMultiplier;

        /// <summary>
        /// Отключать ли таймер обслуживания для сюжетных гостей.
        /// </summary>
        public bool DisableTimerForStoryGuests => _disableTimerForStoryGuests;

        /// <summary>
        /// Минимально возможная длительность таймера обслуживания после дебаффов (в секундах).
        /// </summary>
        public float MinServiceTimeSeconds => _minServiceTimeSeconds;

        /// <summary>Доступ к коллекции FallbackLeaveScenes без команд изменения.</summary>
        private ReadOnlyListCache<string> _fallbackLeaveScenesView;

        /// <summary>Доступ к коллекции FallbackLeaveTextKeys без команд изменения.</summary>
        private ReadOnlyListCache<string> _fallbackLeaveTextKeysView;

        /// <summary>Доступ к коллекции DefaultGreenFlagModifiers без команд изменения.</summary>
        private ReadOnlyListCache<ModifierEntry> _defaultGreenFlagModifiersView;

        /// <summary>
        /// Верхний предел шага одного тика таймера (в секундах).
        /// </summary>
        public float MaxTimerTickDeltaSeconds => _maxTimerTickDeltaSeconds;

        /// <summary>Доступ к коллекции DefaultRedFlagModifiers без команд изменения.</summary>
        private ReadOnlyListCache<ModifierEntry> _defaultRedFlagModifiersView;

        /// <summary>
        /// Общие запасные сцены ухода.
        /// </summary>
        public IReadOnlyList<string> FallbackLeaveScenes => _fallbackLeaveScenesView.Read(_fallbackLeaveScenes);

        /// <summary>
        /// Общие запасные ключи реплик ухода.
        /// </summary>
        public IReadOnlyList<string> FallbackLeaveTextKeys => _fallbackLeaveTextKeysView.Read(_fallbackLeaveTextKeys);

        /// <summary>
        /// Модификаторы визита по умолчанию при срабатывании грин-флага.
        /// </summary>
        public IReadOnlyList<ModifierEntry> DefaultGreenFlagModifiers => _defaultGreenFlagModifiersView.Read(_defaultGreenFlagModifiers);

        /// <summary>
        /// Модификаторы визита по умолчанию при срабатывании ред-флага.
        /// </summary>
        public IReadOnlyList<ModifierEntry> DefaultRedFlagModifiers => _defaultRedFlagModifiersView.Read(_defaultRedFlagModifiers);

        /// <summary>
        /// Опциональное имя строковой переменной Naninovel для текущего скина Хорни.
        /// </summary>
        public string HorneySkinVariableName => _horneySkinVariableName ?? string.Empty;

        /// <summary>
        /// Опциональное имя строковой переменной Naninovel для текущего аутфита Хорни.
        /// </summary>
        public string HorneyOutfitVariableName => _horneyOutfitVariableName ?? string.Empty;

        /// <summary>
        /// Опциональное имя булевой переменной Naninovel для грин-флага текущего гостя.
        /// </summary>
        public string GuestGreenFlagVariableName => _guestGreenFlagVariableName ?? string.Empty;

        /// <summary>
        /// Опциональное имя булевой переменной Naninovel для ред-флага текущего гостя.
        /// </summary>
        public string GuestRedFlagVariableName => _guestRedFlagVariableName ?? string.Empty;

        /// <summary>
        /// Заполняет поля кампании программно (используется при сборке контента и в автопроверках).
        /// </summary>
        internal void Configure(
            IEnumerable<BiomeConfig> biomes,
            string refuseVariableName,
            int moodMax,
            int wrongChoiceMoodPenalty,
            float priorityRewardMultiplier,
            IEnumerable<string> fallbackLeaveScenes,
            IEnumerable<string> fallbackLeaveTextKeys,
            bool disableTimerForStoryGuests = true,
            float minServiceTimeSeconds = 5f,
            float maxTimerTickDeltaSeconds = 0.25f,
            IEnumerable<ModifierEntry> defaultGreenFlagModifiers = null,
            IEnumerable<ModifierEntry> defaultRedFlagModifiers = null,
            string horneySkinVariableName = "",
            string horneyOutfitVariableName = "",
            string guestGreenFlagVariableName = "",
            string guestRedFlagVariableName = "")
        {
            _biomes = biomes != null ? new List<BiomeConfig>(biomes) : new List<BiomeConfig>();
            _refuseVariableName = refuseVariableName ?? string.Empty;
            _moodMax = moodMax < 1 ? 1 : moodMax;
            _wrongChoiceMoodPenalty = wrongChoiceMoodPenalty < 1 ? 1 : wrongChoiceMoodPenalty;
            _priorityRewardMultiplier = priorityRewardMultiplier < 1f ? 1f : priorityRewardMultiplier;
            _disableTimerForStoryGuests = disableTimerForStoryGuests;
            _minServiceTimeSeconds = minServiceTimeSeconds;
            _maxTimerTickDeltaSeconds = maxTimerTickDeltaSeconds;
            _fallbackLeaveScenes = fallbackLeaveScenes != null
                ? new List<string>(fallbackLeaveScenes)
                : new List<string>();
            _fallbackLeaveTextKeys = fallbackLeaveTextKeys != null
                ? new List<string>(fallbackLeaveTextKeys)
                : new List<string>();
            _defaultGreenFlagModifiers = defaultGreenFlagModifiers != null
                ? new List<ModifierEntry>(defaultGreenFlagModifiers)
                : new List<ModifierEntry>();
            _defaultRedFlagModifiers = defaultRedFlagModifiers != null
                ? new List<ModifierEntry>(defaultRedFlagModifiers)
                : new List<ModifierEntry>();
            _horneySkinVariableName = horneySkinVariableName ?? string.Empty;
            _horneyOutfitVariableName = horneyOutfitVariableName ?? string.Empty;
            _guestGreenFlagVariableName = guestGreenFlagVariableName ?? string.Empty;
            _guestRedFlagVariableName = guestRedFlagVariableName ?? string.Empty;
        }
    }
}
