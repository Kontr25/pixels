using System;
using System.Collections.Generic;

namespace Game.Shop
{
    /// <summary>
    /// Живое состояние одного запущенного рабочего дня магазина: текущая фаза, очередь визитов
    /// и накопленная статистика. Поддерживает как старт нового дня, так и восстановление из спокойной точки.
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
            : this(dayConfig, visits, ShopDayPhase.MorningBriefing, 0, 0, 0, 0, 0, 0)
        {
        }

        /// <summary>
        /// Создаёт сессию дня с заданной начальной фазой, смещением уже завершённых визитов и статистикой.
        /// </summary>
        public ShopDaySession(
            ShopDayConfig dayConfig,
            IReadOnlyList<PlannedVisit> remainingVisits,
            ShopDayPhase initialPhase,
            int completedVisitsCount,
            int servedCount,
            int refusedCount,
            int failedCount,
            int totalCoinsDelta,
            int totalLustDelta)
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
            ServedCount = servedCount < 0 ? 0 : servedCount;
            RefusedCount = refusedCount < 0 ? 0 : refusedCount;
            FailedCount = failedCount < 0 ? 0 : failedCount;
            TotalCoinsDelta = totalCoinsDelta;
            TotalLustDelta = totalLustDelta;
        }

        /// <summary>
        /// Изменились фаза, текущий визит или статистика дня.
        /// </summary>
        public event Action Changed;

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
        /// Сколько гостей успешно обслужено за день.
        /// </summary>
        public int ServedCount { get; private set; }

        /// <summary>
        /// Скольким гостям отказали за день.
        /// </summary>
        public int RefusedCount { get; private set; }

        /// <summary>
        /// Сколько гостей ушли недовольными (нулевое настроение или провал крафта).
        /// </summary>
        public int FailedCount { get; private set; }

        /// <summary>
        /// Суммарное изменение монет по итогам дня.
        /// </summary>
        public int TotalCoinsDelta { get; private set; }

        /// <summary>
        /// Суммарное изменение похоти по итогам дня.
        /// </summary>
        public int TotalLustDelta { get; private set; }

        /// <summary>
        /// Завершает утренний инструктаж и переводит день в свободное время («пустой магазин»).
        /// </summary>
        public void CompleteMorningBriefing()
        {
            if (Phase != ShopDayPhase.MorningBriefing)
                return;

            Phase = ShopDayPhase.FreeTime;
            Changed?.Invoke();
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
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// Фиксирует итог завершённого визита в статистике дня и переводит день в свободное время или конец дня.
        /// </summary>
        public void CompleteVisit(ServiceOutcome outcome)
        {
            if (Phase != ShopDayPhase.ServingGuest)
                return;

            if (outcome == null)
                throw new ArgumentNullException(nameof(outcome));

            switch (outcome.ResultKind)
            {
                case ServiceResultKind.SuccessRegular:
                case ServiceResultKind.SuccessIdeal:
                    ServedCount++;
                    break;
                case ServiceResultKind.Refused:
                    RefusedCount++;
                    break;
                default:
                    FailedCount++;
                    break;
            }

            TotalCoinsDelta += outcome.CoinsDelta;
            TotalLustDelta += outcome.LustDelta;
            Phase = HasNextVisit ? ShopDayPhase.FreeTime : ShopDayPhase.DayEnd;
            Changed?.Invoke();
        }
    }
}
