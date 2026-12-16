using System;

namespace Game.Shop
{
    /// <summary>
    /// Чистая модель таймера обслуживания одного визита без MonoBehaviour и Update.
    /// Двигается явным вызовом <see cref="Tick"/> с ограничением максимального шага и поднимает <see cref="Expired"/> не более одного раза.
    /// </summary>
    public sealed class ServiceTimer
    {
        /// <summary>
        /// Запасной верхний предел шага тика, если передан некорректный потолок.
        /// </summary>
        private const float FallbackMaxTickDelta = 0.25f;

        /// <summary>
        /// Создаёт модель таймера для одного визита.
        /// </summary>
        public ServiceTimer(bool isEnabled, float totalDuration, float maxTickDelta)
        {
            MaxTickDelta = IsFinitePositive(maxTickDelta) ? maxTickDelta : FallbackMaxTickDelta;

            if (!isEnabled || !IsFinitePositive(totalDuration))
            {
                IsEnabled = false;
                TotalDuration = 0f;
                Remaining = 0f;
                return;
            }

            IsEnabled = true;
            TotalDuration = totalDuration;
            Remaining = totalDuration;
        }

        /// <summary>
        /// Изменился остаток времени или статус запуска/остановки таймера.
        /// </summary>
        public event Action Changed;

        /// <summary>
        /// Остаток времени достиг нуля. Поднимается не более одного раза за жизненный цикл таймера.
        /// </summary>
        public event Action Expired;

        /// <summary>
        /// Включён ли таймер для текущего визита.
        /// </summary>
        public bool IsEnabled { get; }

        /// <summary>
        /// Полная длительность таймера в секундах (0, если таймер выключен).
        /// </summary>
        public float TotalDuration { get; }

        /// <summary>
        /// Текущий остаток времени в секундах (в диапазоне от 0 до <see cref="TotalDuration"/>).
        /// </summary>
        public float Remaining { get; private set; }

        /// <summary>
        /// Верхний предел одного шага <see cref="Tick"/> в секундах.
        /// </summary>
        public float MaxTickDelta { get; }

        /// <summary>
        /// Идёт ли отсчёт таймера в данный момент.
        /// </summary>
        public bool IsRunning { get; private set; }

        /// <summary>
        /// Достиг ли таймер нуля.
        /// </summary>
        public bool IsExpired { get; private set; }

        /// <summary>
        /// Запускает отсчёт таймера, если он включён, ещё не идёт и не истёк.
        /// </summary>
        public void Start()
        {
            if (!IsEnabled || IsRunning || IsExpired)
                return;

            IsRunning = true;
            Changed?.Invoke();
        }

        /// <summary>
        /// Останавливает отсчёт таймера без сброса текущего остатка.
        /// </summary>
        public void Stop()
        {
            if (!IsRunning)
                return;

            IsRunning = false;
            Changed?.Invoke();
        }

        /// <summary>
        /// Продвигает таймер на <paramref name="deltaSeconds"/> с зажимом шага к <see cref="MaxTickDelta"/>.
        /// Некорректные или неположительные шаги игнорируются.
        /// </summary>
        public void Tick(float deltaSeconds)
        {
            if (!IsEnabled || !IsRunning || IsExpired)
                return;

            if (!IsFinitePositive(deltaSeconds))
                return;

            var step = deltaSeconds > MaxTickDelta ? MaxTickDelta : deltaSeconds;
            Remaining -= step;

            if (Remaining <= 0f)
            {
                Remaining = 0f;
                IsRunning = false;
                IsExpired = true;
                Changed?.Invoke();
                Expired?.Invoke();
                return;
            }

            Changed?.Invoke();
        }

        /// <summary>
        /// Проверяет, является ли число конечным и строго положительным.
        /// </summary>
        private static bool IsFinitePositive(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) && value > 0f;
        }
    }
}
