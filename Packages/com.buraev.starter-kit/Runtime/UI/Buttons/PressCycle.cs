namespace StarterKit.UI
{
    /// <summary>
    /// Цикл нажатия кнопки мышью и клавишей: над ней ли мышь, что зажато, можно ли нажимать.
    /// Решает, в каком кнопка положении нажатия и был ли щелчок; про выбор кнопки цикл не знает.
    /// Один цикл — не больше одного щелчка:
    /// щелчок даёт отпускание последнего зажатого источника, если нажатие не отменено.
    /// Сама ничего не показывает и никому не сообщает. Живёт внутри кнопки узла: всё, что нажимается
    /// как кнопка, берёт кнопку <see cref="StateButtonBase"/>, а не цикл отдельно.
    /// </summary>
    internal sealed class PressCycle
    {
        /// <summary>
        /// Над кнопкой ли мышь.
        /// </summary>
        private bool _hovered;

        /// <summary>
        /// Зажата ли левая кнопка мыши, нажатая на кнопке, и не закрыт ли её цикл.
        /// </summary>
        private bool _pointerHeld;

        /// <summary>
        /// Зажата ли клавиша, нажатая на этой кнопке, и не закрыт ли её цикл.
        /// </summary>
        private bool _keyHeld;

        /// <summary>
        /// Мышь отпустили над кнопкой последним источником: щелчок ждёт события щелчка указателя.
        /// </summary>
        private bool _clickPending;

        /// <summary>
        /// Можно ли нажать кнопку. По умолчанию можно.
        /// </summary>
        public bool IsInteractable { get; private set; } = true;

        /// <summary>
        /// Положение кнопки по тому, что сейчас известно о мыши, клавише и доступности.
        /// </summary>
        public StateButtonState State
        {
            get
            {
                if (!IsInteractable)
                    return StateButtonState.Disabled;

                if (_keyHeld || IsPointerPressing)
                    return StateButtonState.Pressed;

                return _hovered ? StateButtonState.Hovered : StateButtonState.Normal;
            }
        }

        /// <summary>
        /// Жмёт ли кнопку мышь: кнопка мыши зажата и мышь над кнопкой. Уведённая мышь не жмёт, пока её не вернут.
        /// </summary>
        private bool IsPointerPressing => _pointerHeld && _hovered;

        /// <summary>
        /// Мышь зашла на кнопку. Наведение помнится и у недоступной кнопки.
        /// </summary>
        public void Enter()
        {
            _hovered = true;
        }

        /// <summary>
        /// Мышь ушла с кнопки.
        /// </summary>
        public void Exit()
        {
            _hovered = false;
        }

        /// <summary>
        /// Левую кнопку мыши нажали на кнопке. Недоступная кнопка нажатие не принимает.
        /// </summary>
        public void PointerDown()
        {
            if (!IsInteractable)
                return;

            _pointerHeld = true;
            _clickPending = false;
        }

        /// <summary>
        /// Левую кнопку мыши отпустили. Над кнопкой и без зажатой клавиши — щелчок ждёт события щелчка;
        /// вне кнопки мышиный источник отменён.
        /// </summary>
        public void PointerUp()
        {
            if (!_pointerHeld)
                return;

            _pointerHeld = false;
            _clickPending = _hovered && !_keyHeld;
        }

        /// <summary>
        /// Пришло событие щелчка указателя. Возвращает, считается ли это щелчком кнопки; ожидание снимается.
        /// </summary>
        public bool TakeClick()
        {
            var click = _clickPending;
            _clickPending = false;
            return click;
        }

        /// <summary>
        /// Клавишу кнопки нажали. Недоступная кнопка нажатие не принимает.
        /// </summary>
        public void KeyDown()
        {
            if (!IsInteractable)
                return;

            _keyHeld = true;
            _clickPending = false;
        }

        /// <summary>
        /// Клавишу кнопки отпустили. Возвращает, щелчок ли это: клавишу держали на этой кнопке,
        /// и мышь кнопку не жмёт. Кнопка мыши, зажатая вне кнопки, отменена и цикл больше не продолжает.
        /// </summary>
        public bool KeyUp()
        {
            if (!_keyHeld)
                return false;

            _keyHeld = false;

            if (IsPointerPressing)
                return false;

            _pointerHeld = false;
            return true;
        }

        /// <summary>
        /// Клавишный источник отменён без щелчка: действие ввода выключили, пока клавишу держали.
        /// Нажатие мышью, если оно идёт, продолжается.
        /// </summary>
        public void CancelKey()
        {
            _keyHeld = false;
        }

        /// <summary>
        /// Владелец сказал, можно ли нажать. «Нельзя» отменяет идущее нажатие.
        /// </summary>
        public void SetInteractable(bool value)
        {
            IsInteractable = value;

            if (value)
                return;

            _pointerHeld = false;
            _keyHeld = false;
            _clickPending = false;
        }

        /// <summary>
        /// Забывает нажатия без щелчка, а наведение помнит: мышь как стояла над кнопкой, так и стоит.
        /// Так перерисовка того же содержимого не гасит наведение.
        /// </summary>
        public void ForgetPresses()
        {
            _pointerHeld = false;
            _keyHeld = false;
            _clickPending = false;
        }

        /// <summary>
        /// Забывает наведение и нажатия без щелчка. Доступность остаётся.
        /// </summary>
        public void Forget()
        {
            _hovered = false;
            _pointerHeld = false;
            _keyHeld = false;
            _clickPending = false;
        }
    }
}
