using System;
using UnityEngine;
using Vortex.Tools.UI.Attributes;
using Vortex.Tools.UI.StateSwitcher;

namespace StarterKit.UI
{
    /// <summary>
    /// Кнопка, которая остаётся выбранной: вкладка или другой пункт списка, где выбрана одна кнопка.
    /// Наведение, нажатие и клавишу ведёт <see cref="StateButtonBase"/> так же, как у <see cref="StateButton"/>;
    /// у выбранной кнопки каждое из четырёх положений — своё состояние switcher'а: «выбрана», «выбрана и наведена»,
    /// «выбрана и недоступна», «выбрана и нажата». Так наведение не стирает вид выбора: как выглядит выбранная кнопка
    /// под мышью, настраивается в её состоянии. Сама себя выбранной кнопка не делает и о других кнопках не знает:
    /// выбор ведёт <see cref="SelectableStateButtonGroup"/>, и только он — это закрыто компилятором.
    /// </summary>
    public sealed class SelectableStateButton : StateButtonBase
    {
        /// <summary>
        /// Сколько положений должно быть в switcher'е: по числу значений перечисления.
        /// </summary>
        private static readonly int StateNumberCount = Enum.GetValues(typeof(SelectableStateButtonState)).Length;

        /// <summary>
        /// Переключатель положения на дочернем объекте: четыре положения невыбранной кнопки и те же четыре у выбранной.
        /// </summary>
        [StateSwitcher(typeof(SelectableStateButtonState))]
        [SerializeField, Tooltip("Switcher на дочернем объекте. Заполняется командой «Настроить».")]
        private UIStateSwitcher _stateSwitcher;

        /// <summary>
        /// Выбрана ли кнопка сейчас. Меняет это только её группа.
        /// </summary>
        private bool _isSelected;

        /// <summary>
        /// Кнопку нажали и отпустили: один цикл нажатия — один щелчок. Недоступная кнопка не сообщает.
        /// Щелчок по уже выбранной кнопке тоже сообщается: что он значит, решает группа.
        /// </summary>
        public event Action<SelectableStateButton> Clicked;

        /// <summary>
        /// Switcher положений кнопки.
        /// </summary>
        protected override UIStateSwitcher StateSwitcher => _stateSwitcher;

        /// <summary>
        /// Сколько положений должно быть в switcher'е.
        /// </summary>
        protected override int StateCount => StateNumberCount;

        /// <summary>
        /// Группа сказала, выбрана ли кнопка. Изменившийся выбор сразу перерисовывается.
        /// </summary>
        internal void SetSelected(bool value)
        {
            if (_isSelected == value)
                return;

            _isSelected = value;
            DrawState();
        }

        /// <summary>
        /// Положение кнопки: у невыбранной — номер положения нажатия, у выбранной — то же положение среди выбранных,
        /// которые идут следом за невыбранными в том же порядке.
        /// </summary>
        protected override int StateNumber(StateButtonState pressState)
        {
            return _isSelected
                ? (int)SelectableStateButtonState.Selected + (int)pressState
                : (int)pressState;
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
            StateButtonSetup.Run(this, nameof(_stateSwitcher), typeof(SelectableStateButtonState));
        }
#endif
    }
}
