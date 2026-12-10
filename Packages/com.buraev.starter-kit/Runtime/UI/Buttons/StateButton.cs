using System;
using UnityEngine;
using Vortex.Tools.UI.Attributes;
using Vortex.Tools.UI.StateSwitcher;

namespace StarterKit.UI
{
    /// <summary>
    /// Кнопка с состояниями «обычная / наведена / недоступна / нажата»: вешается на любой объект интерфейса.
    /// Всю механику наведения, нажатия и клавиши ведёт <see cref="StateButtonBase"/>; кнопка добавляет к ней
    /// switcher своих положений и событие щелчка. Выбор кнопка не помнит — для вкладок и других списков,
    /// где одна кнопка остаётся выбранной, есть <see cref="SelectableStateButton"/>.
    /// </summary>
    public sealed class StateButton : StateButtonBase
    {
        /// <summary>
        /// Сколько положений должно быть в switcher'е: по числу значений перечисления.
        /// </summary>
        private static readonly int StateNumberCount = Enum.GetValues(typeof(StateButtonState)).Length;

        /// <summary>
        /// Переключатель положения на дочернем объекте: обычная, наведена, недоступна, нажата.
        /// </summary>
        [StateSwitcher(typeof(StateButtonState))]
        [SerializeField, Tooltip("Switcher на дочернем объекте. Заполняется командой «Настроить».")]
        private UIStateSwitcher _stateSwitcher;

        /// <summary>
        /// Кнопку нажали и отпустили: один цикл нажатия — один щелчок. Недоступная кнопка не сообщает.
        /// </summary>
        public event Action<StateButton> Clicked;

        /// <summary>
        /// Switcher положений кнопки.
        /// </summary>
        protected override UIStateSwitcher StateSwitcher => _stateSwitcher;

        /// <summary>
        /// Сколько положений должно быть в switcher'е.
        /// </summary>
        protected override int StateCount => StateNumberCount;

        /// <summary>
        /// Положение цикла нажатия и есть положение кнопки: порядок перечислений совпадает.
        /// </summary>
        protected override int StateNumber(StateButtonState pressState)
        {
            return (int)pressState;
        }

        /// <summary>
        /// Сообщает о щелчке.
        /// </summary>
        protected override void NotifyClicked()
        {
            Clicked?.Invoke(this);
        }

#if UNITY_EDITOR
        /// <summary>
        /// Компонент добавили в редакторе: заводит switcher с положениями.
        /// </summary>
        private void Reset()
        {
            Setup();
        }

        /// <summary>
        /// Команда меню компонента: заводит switcher или дописывает в него недостающие положения.
        /// </summary>
        [ContextMenu("Настроить")]
        private void Setup()
        {
            StateButtonSetup.Run(this, nameof(_stateSwitcher), typeof(StateButtonState));
        }
#endif
    }
}
