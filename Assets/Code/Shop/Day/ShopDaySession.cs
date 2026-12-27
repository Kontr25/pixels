using System;
using System.Collections.Generic;

namespace Game.Shop
{
    /// <summary>
    /// Неизменяемый список разрезолвленных визитов одного запущенного рабочего дня.
    /// Единственным источником текущей фазы и индекса следующего гостя является <see cref="ProgressionSection"/>.
    /// </summary>
    public sealed class ShopDaySession
    {
        /// <summary>
        /// Разрезолвленная очередь оставшихся (или всех при новом дне) визитов этого дня.
        /// </summary>
        private readonly List<PlannedVisit> _visits;

        /// <summary>
        /// Создаёт контейнер визитов для нового дня с нулевым смещением завершённых визитов.
        /// </summary>
        public ShopDaySession(ShopDayConfig dayConfig, IReadOnlyList<PlannedVisit> visits)
            : this(dayConfig, visits, 0)
        {
        }

        /// <summary>
        /// Создаёт контейнер разрезолвленных визитов с указанным числом уже завершённых визитов дня.
        /// </summary>
        public ShopDaySession(
            ShopDayConfig dayConfig,
            IReadOnlyList<PlannedVisit> remainingVisits,
            int completedVisitsCount)
        {
            DayConfig = dayConfig != null ? dayConfig : throw new ArgumentNullException(nameof(dayConfig));

            if (remainingVisits == null)
                throw new ArgumentNullException(nameof(remainingVisits));

            _visits = new List<PlannedVisit>(remainingVisits);
            CompletedOffset = completedVisitsCount < 0 ? 0 : completedVisitsCount;
        }

        /// <summary>
        /// Конфиг текущего рабочего дня.
        /// </summary>
        public ShopDayConfig DayConfig { get; }

        /// <summary>
        /// Число визитов, уже завершённых до начала списка <see cref="Visits"/>.
        /// </summary>
        public int CompletedOffset { get; }

        /// <summary>
        /// Разрезолвленные визиты текущей сессии.
        /// </summary>
        public IReadOnlyList<PlannedVisit> Visits => _visits;

        /// <summary>
        /// Общее число визитов в дне с учётом уже завершённых до восстановления.
        /// </summary>
        public int TotalVisits => CompletedOffset + _visits.Count;

        /// <summary>
        /// Возвращает разрезолвленный визит по сквозному 0-based индексу из <see cref="ProgressionSection.NextVisitIndex"/>.
        /// </summary>
        public bool TryGetVisit(int visitIndex, out PlannedVisit visit)
        {
            var localIndex = visitIndex - CompletedOffset;

            if (localIndex < 0 || localIndex >= _visits.Count)
            {
                visit = null;
                return false;
            }

            visit = _visits[localIndex];
            return visit != null;
        }

        /// <summary>
        /// Остаются ли ещё визиты в дне строго после указанного сквозного индекса.
        /// </summary>
        public bool HasVisitAfter(int visitIndex)
        {
            return visitIndex + 1 < TotalVisits;
        }
    }
}
