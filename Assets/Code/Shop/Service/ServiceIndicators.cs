using System;

namespace Game.Shop
{
    /// <summary>Настроение и время текущего визита только для наблюдения.</summary>
    public sealed class ServiceIndicators
    {
        /// <summary>Источник текущего настроения.</summary>
        private readonly ServiceSession _session;

        /// <summary>Источник времени визита.</summary>
        private readonly ServiceTimer _timer;

        /// <summary>Связывает показания одного визита без доступа к командам.</summary>
        public ServiceIndicators(ServiceSession session, ServiceTimer timer)
        {
            _session = session;
            _timer = timer;
        }

        /// <summary>Текущий настрой гостя.</summary>
        public int Mood => _session.Mood;

        /// <summary>Верхняя граница настроения.</summary>
        public int MoodMax => _session.MoodMax;

        /// <summary>Идёт ли отсчёт.</summary>
        public bool IsRunning => _timer.IsRunning;

        /// <summary>Остаток времени в секундах.</summary>
        public float Remaining => _timer.Remaining;

        /// <summary>Время на обслуживание в секундах.</summary>
        public float Duration => _timer.TotalDuration;

        /// <summary>Изменилось настроение гостя.</summary>
        public event Action MoodChanged
        {
            add => _session.MoodChanged += value;
            remove => _session.MoodChanged -= value;
        }

        /// <summary>Изменились показания таймера.</summary>
        public event Action TimerChanged
        {
            add => _timer.Changed += value;
            remove => _timer.Changed -= value;
        }
    }
}
