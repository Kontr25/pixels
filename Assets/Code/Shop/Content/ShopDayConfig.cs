using System.Collections.Generic;
using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Конфиг одного рабочего дня магазина: расписание гостей, сцена утреннего инструктажа,
    /// запасные сцены и реплики ухода, имя переменной отказа и параметры баланса.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Shop/Day Config", fileName = "ShopDayConfig")]
    public sealed class ShopDayConfig : ScriptableObject
    {
        /// <summary>
        /// Идентификатор рабочего дня из каталога ключей.
        /// </summary>
        [SerializeField, Tooltip("Идентификатор дня из каталога ключей.")]
        private string _dayId;

        /// <summary>
        /// Имя сцены утреннего инструктажа Делайлы. Пусто — показывается панель-заглушка утра.
        /// </summary>
        [SerializeField, Tooltip("Сцена утреннего инструктажа. Пусто — панель-заглушка утра.")]
        private string _morningScene;

        /// <summary>
        /// Упорядоченный список визитов дня.
        /// </summary>
        [SerializeField, Tooltip("Очередь визитов дня по порядку.")]
        private List<DayVisitSlot> _visits = new List<DayVisitSlot>();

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
        /// Имя булевой переменной отказа от обслуживания в сценариях Naninovel.
        /// </summary>
        [SerializeField, Tooltip("Имя булевой переменной сценария, через которую диалог сообщает об отказе.")]
        private string _refuseVariableName;

        /// <summary>
        /// Стартовое и максимальное настроение гостя.
        /// </summary>
        [SerializeField, Min(1), Tooltip("Стартовое и максимальное настроение гостя (Mood).")]
        private int _moodMax;

        /// <summary>
        /// Штраф настроения за одну неверную гипотезу или товар.
        /// </summary>
        [SerializeField, Min(1), Tooltip("Сколько Mood снимается за ошибку выбора гипотезы или товара.")]
        private int _wrongChoiceMoodPenalty;

        /// <summary>
        /// Множитель базовой награды при идеальном обслуживании (приоритетная гипотеза или товар).
        /// </summary>
        [SerializeField, Min(1f), Tooltip("Множитель базовой награды за приоритетный выбор (применяется один раз).")]
        private float _priorityRewardMultiplier;

        /// <summary>
        /// Идентификатор дня.
        /// </summary>
        public string DayId => _dayId;

        /// <summary>
        /// Имя сцены утреннего инструктажа.
        /// </summary>
        public string MorningScene => _morningScene;

        /// <summary>
        /// Очередь визитов дня.
        /// </summary>
        public IReadOnlyList<DayVisitSlot> Visits => _visits;

        /// <summary>
        /// Общие запасные сцены ухода.
        /// </summary>
        public IReadOnlyList<string> FallbackLeaveScenes => _fallbackLeaveScenes;

        /// <summary>
        /// Общие запасные ключи реплик ухода.
        /// </summary>
        public IReadOnlyList<string> FallbackLeaveTextKeys => _fallbackLeaveTextKeys;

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
        /// Заполняет поля конфига дня программно (используется при создании ассета и в проверках).
        /// </summary>
        public void Configure(
            string dayId,
            string morningScene,
            IEnumerable<DayVisitSlot> visits,
            IEnumerable<string> fallbackLeaveScenes,
            IEnumerable<string> fallbackLeaveTextKeys,
            string refuseVariableName,
            int moodMax,
            int wrongChoiceMoodPenalty,
            float priorityRewardMultiplier)
        {
            _dayId = dayId;
            _morningScene = morningScene ?? string.Empty;
            _visits = visits != null ? new List<DayVisitSlot>(visits) : new List<DayVisitSlot>();
            _fallbackLeaveScenes = fallbackLeaveScenes != null
                ? new List<string>(fallbackLeaveScenes)
                : new List<string>();
            _fallbackLeaveTextKeys = fallbackLeaveTextKeys != null
                ? new List<string>(fallbackLeaveTextKeys)
                : new List<string>();
            _refuseVariableName = refuseVariableName ?? string.Empty;
            _moodMax = moodMax < 1 ? 1 : moodMax;
            _wrongChoiceMoodPenalty = wrongChoiceMoodPenalty < 1 ? 1 : wrongChoiceMoodPenalty;
            _priorityRewardMultiplier = priorityRewardMultiplier < 1f ? 1f : priorityRewardMultiplier;
        }
    }
}
