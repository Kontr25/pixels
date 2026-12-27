using System.Collections.Generic;
using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Конфиг одного рабочего дня магазина: идентификатор, сцена утреннего инструктажа,
    /// фиксированные сюжетные и заскриптованные визиты и диапазон числа рядовых гостей из пула биома.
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
        /// Список фиксированных сюжетных и заскриптованных визитов этого дня.
        /// </summary>
        [SerializeField, Tooltip("Фиксированные сюжетные и заскриптованные визиты этого дня.")]
        private List<FixedVisitSlot> _fixedVisits = new List<FixedVisitSlot>();

        /// <summary>
        /// Минимальное число рядовых гостей, добавляемых из пула биома.
        /// </summary>
        [SerializeField, Min(0), Tooltip("Минимальное число рядовых гостей из пула биома.")]
        private int _regularMinCount;

        /// <summary>
        /// Максимальное число рядовых гостей, добавляемых из пула биома.
        /// </summary>
        [SerializeField, Min(0), Tooltip("Максимальное число рядовых гостей из пула биома.")]
        private int _regularMaxCount;

        /// <summary>
        /// Идентификатор дня.
        /// </summary>
        public string DayId => _dayId;

        /// <summary>
        /// Имя сцены утреннего инструктажа.
        /// </summary>
        public string MorningScene => _morningScene;

        /// <summary>Доступ к коллекции FixedVisits без команд изменения.</summary>
        private ReadOnlyListCache<FixedVisitSlot> _fixedVisitsView;

        /// <summary>
        /// Фиксированные визиты дня (сюжетные и заскриптованные).
        /// </summary>
        public IReadOnlyList<FixedVisitSlot> FixedVisits => _fixedVisitsView.Read(_fixedVisits);

        /// <summary>
        /// Минимальное число рядовых гостей из пула биома.
        /// </summary>
        public int RegularMinCount => _regularMinCount;

        /// <summary>
        /// Максимальное число рядовых гостей из пула биома.
        /// </summary>
        public int RegularMaxCount => _regularMaxCount;

        /// <summary>
        /// Заполняет поля конфига дня программно (используется при сборке контента и в автопроверках).
        /// </summary>
        internal void Configure(
            string dayId,
            string morningScene,
            IEnumerable<FixedVisitSlot> fixedVisits,
            int regularMinCount,
            int regularMaxCount)
        {
            _dayId = dayId ?? string.Empty;
            _morningScene = morningScene ?? string.Empty;
            _fixedVisits = fixedVisits != null ? new List<FixedVisitSlot>(fixedVisits) : new List<FixedVisitSlot>();
            _regularMinCount = regularMinCount < 0 ? 0 : regularMinCount;
            _regularMaxCount = regularMaxCount < 0 ? 0 : regularMaxCount;
        }
    }
}
