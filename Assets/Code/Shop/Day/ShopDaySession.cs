using System;
using System.Collections.Generic;

namespace Game.Shop
{
    /// <summary>
    /// Живое состояние одного запущенного рабочего дня магазина: текущая фаза, очередь визитов
    /// и накопленная статистика для экрана итогов дня.
    /// </summary>
    public sealed class ShopDaySession
    {
        /// <summary>
        /// Подготовленная очередь визитов этого дня.
        /// </summary>
        private readonly List<PlannedVisit> _visits;

        /// <summary>
        /// Создаёт сессию дня для подготовленной непустой очереди визитов. Начинается с утреннего инструктажа.
        /// </summary>
        public ShopDaySession(ShopDayConfig dayConfig, IReadOnlyList<PlannedVisit> visits)
        {
            DayConfig = dayConfig != null ? dayConfig : throw new ArgumentNullException(nameof(dayConfig));

            if (visits == null || visits.Count == 0)
                throw new ArgumentException("Очередь визитов рабочего дня не может быть пустой.", nameof(visits));

            _visits = new List<PlannedVisit>(visits);
            CurrentVisitIndex = -1;
            Phase = ShopDayPhase.MorningBriefing;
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
        /// Очередь визитов этого дня.
        /// </summary>
        public IReadOnlyList<PlannedVisit> Visits => _visits;

        /// <summary>
        /// Индекс текущего визита (−1 до прихода первого гостя).
        /// </summary>
        public int CurrentVisitIndex { get; private set; }

        /// <summary>
        /// Общее число визитов в дне.
        /// </summary>
        public int TotalVisits => _visits.Count;

        /// <summary>
        /// Остались ли ещё не обслуженные гости в очереди дня.
        /// </summary>
        public bool HasNextVisit => CurrentVisitIndex + 1 < _visits.Count;

        /// <summary>
        /// Текущий визит или пусто, если день ещё до первого гостя.
        /// </summary>
        public PlannedVisit CurrentVisit =>
            CurrentVisitIndex >= 0 && CurrentVisitIndex < _visits.Count ? _visits[CurrentVisitIndex] : null;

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

            CurrentVisitIndex++;
            visit = _visits[CurrentVisitIndex];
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
