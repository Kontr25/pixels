using System;
using System.Collections.Generic;

namespace Game.Shop
{
    /// <summary>
    /// Плоский сериализуемый снимок раздела прогрессии кампании и текущего дня.
    /// </summary>
    [Serializable]
    public sealed class ProgressionSnapshot
    {
        /// <summary>
        /// 0-based индекс текущего биома кампании.
        /// </summary>
        public int BiomeIndex;

        /// <summary>
        /// 0-based индекс текущего дня внутри биома.
        /// </summary>
        public int DayIndex;

        /// <summary>
        /// Числовой код спокойной точки внутри дня (<see cref="DayProgressStage"/>).
        /// </summary>
        public int DayStage;

        /// <summary>
        /// 0-based индекс следующего необслуженного визита в активной очереди дня.
        /// </summary>
        public int NextVisitIndex;

        /// <summary>
        /// Число успешно обслуженных гостей в текущем дне.
        /// </summary>
        public int ServedCount;

        /// <summary>
        /// Число отказов в текущем дне.
        /// </summary>
        public int RefusedCount;

        /// <summary>
        /// Число провалов обслуживания в текущем дне.
        /// </summary>
        public int FailedCount;

        /// <summary>
        /// Суммарное изменение монет в текущем дне.
        /// </summary>
        public int TotalCoinsDelta;

        /// <summary>
        /// Суммарное изменение похоти в текущем дне.
        /// </summary>
        public int TotalLustDelta;

        /// <summary>
        /// Сохранённая очередь визитов текущего дня.
        /// </summary>
        public List<PlannedVisitSnapshot> ActiveDayVisits = new List<PlannedVisitSnapshot>();

        /// <summary>
        /// Отложенные возвраты неуспешно обслуженных заскриптованных гостей текущего биома.
        /// </summary>
        public List<PendingScriptedRetry> PendingRetries = new List<PendingScriptedRetry>();
    }
}
