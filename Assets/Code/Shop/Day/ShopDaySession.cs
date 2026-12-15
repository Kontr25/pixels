using System;
using System.Collections.Generic;

namespace Game.Shop
{
    /// <summary>
    /// Живое состояние одного запущенного рабочего дня магазина: текущая фаза и очередь визитов.
    /// Накопленная статистика дня хранится в едином источнике — <see cref="ProgressionSection"/>.
    /// </summary>
    public sealed class ShopDaySession
    {
        /// <summary>
        /// Очередь оставшихся (или всех при новом дне) визитов этого дня.
        /// </summary>
        private readonly List<PlannedVisit> _visits;

        /// <summary>
        /// Число визитов, уже завершённых до восстановленной части очереди.
        /// </summary>
        private readonly int _completedOffset;

        /// <summary>
        /// Индекс текущего визита внутри <see cref="_visits"/> (−1 до вызова первого оставшегося гостя).
        /// </summary>
        private int _localVisitIndex;

        /// <summary>
        /// Создаёт новую сессию дня для подготовленной непустой очереди визитов. Начинается с утреннего инструктажа.
        /// </summary>
        public ShopDaySession(ShopDayConfig dayConfig, IReadOnlyList<PlannedVisit> visits)
            : this(dayConfig, visits, ShopDayPhase.MorningBriefing, 0)
        {
        }

        /// <summary>
        /// Создаёт сессию дня с заданной начальной фазой и смещением уже завершённых визитов.
        /// </summary>
        public ShopDaySession(
            ShopDayConfig dayConfig,
            IReadOnlyList<PlannedVisit> remainingVisits,
            ShopDayPhase initialPhase,
            int completedVisitsCount)
        {
            DayConfig = dayConfig != null ? dayConfig : throw new ArgumentNullException(nameof(dayConfig));

            if (remainingVisits == null)
                throw new ArgumentNullException(nameof(remainingVisits));

            if (initialPhase != ShopDayPhase.DayEnd && remainingVisits.Count == 0)
                throw new ArgumentException("Очередь визитов активного рабочего дня не может быть пустой.", nameof(remainingVisits));

            _visits = new List<PlannedVisit>(remainingVisits);
            _completedOffset = completedVisitsCount < 0 ? 0 : completedVisitsCount;
            _localVisitIndex = -1;
            Phase = initialPhase;
        }

        /// <summary>
        /// Конфиг текущего рабочего дня.
        /// </summary>
        public ShopDayConfig DayConfig { get; }

        /// <summary>
        /// Текущая фаза рабочего дня.
        /// </summary>
        public ShopDayPhase Phase { get; private set; }

        /// <summary>
        /// Очередь визитов текущей сессии.
        /// </summary>
        public IReadOnlyList<PlannedVisit> Visits => _visits;

        /// <summary>
        /// Сквозной 0-based индекс текущего или последнего завершённого визита (−1 до прихода первого гостя).
        /// </summary>
        public int CurrentVisitIndex => _completedOffset + _localVisitIndex;

        /// <summary>
        /// Общее число визитов в дне с учётом уже завершённых до восстановления.
        /// </summary>
        public int TotalVisits => _completedOffset + _visits.Count;

        /// <summary>
        /// Остались ли ещё не обслуженные гости в очереди дня.
        /// </summary>
        public bool HasNextVisit => _localVisitIndex + 1 < _visits.Count;

        /// <summary>
        /// Текущий визит или пусто, если день ещё до вызова очередного гостя.
        /// </summary>
        public PlannedVisit CurrentVisit =>
            _localVisitIndex >= 0 && _localVisitIndex < _visits.Count ? _visits[_localVisitIndex] : null;

        /// <summary>
        /// Завершает утренний инструктаж и переводит день в свободное время («пустой магазин»).
        /// </summary>
        public void CompleteMorningBriefing()
        {
            if (Phase != ShopDayPhase.MorningBriefing)
                return;

            Phase = ShopDayPhase.FreeTime;
        }

        /// <summary>
        /// Вызывает следующего гостя из очереди и переводит день в фазу обслуживания.
        /// </summary>
        public bool TryStartNextVisit(out PlannedVisit visit)
        {
            visit = null;

            if (Phase != ShopDayPhase.FreeTime || !HasNextVisit)
                return false;

            _localVisitIndex++;
            visit = _visits[_localVisitIndex];
            Phase = ShopDayPhase.ServingGuest;
            return true;
        }

        /// <summary>
        /// Переводит день из обслуживания в свободное время или конец дня после фиксации итога визита.
        /// </summary>
        public void CompleteVisit()
        {
            if (Phase != ShopDayPhase.ServingGuest)
                return;

            Phase = HasNextVisit ? ShopDayPhase.FreeTime : ShopDayPhase.DayEnd;
        }
    }
}
