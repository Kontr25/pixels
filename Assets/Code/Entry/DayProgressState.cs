using Game.Host;
using Game.Shop;

namespace Game.Entry
{
    /// <summary>
    /// Снимок текущей фазы и индекса следующего визита из <see cref="ProgressionSection"/>.
    /// </summary>
    internal readonly struct DayProgressState
    {
        /// <summary>Читает курсор вместе с фазой из раздела прогресса.</summary>
        public static DayProgressState Read(GameHost host)
        {
            return host.ReadSection<ProgressionSection, DayProgressState>(
                section => new DayProgressState(section.DayStage, section.NextVisitIndex));
        }

        /// <summary>
        /// Создаёт снимок фазы и индекса визита.
        /// </summary>
        public DayProgressState(DayProgressStage stage, int nextVisitIndex)
        {
            Stage = stage;
            NextVisitIndex = nextVisitIndex;
        }

        /// <summary>
        /// Текущая спокойная фаза рабочего дня.
        /// </summary>
        public DayProgressStage Stage { get; }

        /// <summary>
        /// 0-based индекс следующего необслуженного визита.
        /// </summary>
        public int NextVisitIndex { get; }
    }
}
