using System;
using UnityEngine;

namespace StarterKit.UI
{
    /// <summary>
    /// Слой Escape окна: стоит на <c>Content</c> окна и, пока тот включён, держит окно в списке <see cref="EscapeLayers"/>.
    /// Escape получает только верхнее на экране окно. Задана кнопка — Escape нажимает её, как мышь: нажатие при нажатии
    /// клавиши, щелчок при отпускании. Кнопки нет — при отпускании поднимается <see cref="Escaped"/>; никто не слушает —
    /// Escape просто съеден и ниже не идёт.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EscapeLayer : MonoBehaviour
    {
        /// <summary>
        /// Кнопка окна, которую нажимает Escape: «Назад», «Нет», «ОК», крестик. Пусто — Escape уходит в событие.
        /// </summary>
        [SerializeField, Tooltip("Кнопка окна, которую нажимает Escape. Пусто — окно Escape съедает (или его слушает код окна).")]
        private StateButtonBase _button;

        /// <summary>
        /// Escape отпущен на окне без кнопки.
        /// </summary>
        public event Action Escaped;

        /// <summary>
        /// Окно появилось на экране: слой встаёт в список.
        /// </summary>
        private void OnEnable()
        {
            EscapeLayers.Add(this);
        }

        /// <summary>
        /// Окно ушло с экрана: слой выходит из списка.
        /// </summary>
        private void OnDisable()
        {
            EscapeLayers.Remove(this);
        }

        /// <summary>
        /// Escape нажат на этом окне: кнопка рисуется нажатой.
        /// </summary>
        internal void Press()
        {
            if (_button != null)
                _button.PressKey();
        }

        /// <summary>
        /// Escape отпущен на этом окне: щелчок кнопки или событие окна без кнопки.
        /// </summary>
        internal void Release()
        {
            if (_button != null)
            {
                _button.ReleaseKey();
                return;
            }

            Escaped?.Invoke();
        }

        /// <summary>
        /// Нажатие Escape отменено без щелчка: верхнее окно сменилось или начался переход.
        /// </summary>
        internal void Abort()
        {
            if (_button != null)
                _button.ResetPressKeepingHover();
        }
    }
}
