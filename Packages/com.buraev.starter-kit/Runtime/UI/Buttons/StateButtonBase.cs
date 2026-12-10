using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Vortex.Tools.UI.StateSwitcher;

namespace StarterKit.UI
{
    /// <summary>
    /// Общая механика кнопки с состояниями: наведение, нажатие левой кнопкой мыши и необязательной клавишей
    /// своего действия ввода, доступность и показ положения switcher'ом на дочернем объекте.
    /// Какие у кнопки положения, каким из них рисуется цикл нажатия и каким событием сообщается щелчок —
    /// решает наследник. Что щелчок значит и когда кнопку можно нажать — решает владелец.
    /// Действие ввода только слушает: не включает и не выключает. Одно действие ввода — одна кнопка: это проверяет
    /// владелец экрана при подготовке, а уникальность клавиш — настройки управления, где игрок их назначает.
    /// </summary>
    [DisallowMultipleComponent]
    public abstract class StateButtonBase : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        /// <summary>
        /// Действие ввода клавиши кнопки. Необязательное.
        /// </summary>
        [SerializeField, Tooltip("Клавиша кнопки. Можно не задавать. Включает действие владелец, а не кнопка.")]
        private InputActionReference _keyAction;

        /// <summary>
        /// Что сделать, когда мышь зашла на доступную кнопку: например, сыграть звук наведения.
        /// </summary>
        [SerializeField, Tooltip("Мышь зашла на доступную кнопку: сюда ставится, например, звук наведения. Отпускание мыши после щелчка сюда не попадает.")]
        private UnityEvent _pointerEnteredActions = new UnityEvent();

        /// <summary>
        /// Наведение, нажатия и доступность.
        /// </summary>
        private readonly PressCycle _press = new PressCycle();

        /// <summary>
        /// Попадания луча под курсором при включении кнопки. Список общий для всех кнопок и не выделяется заново.
        /// </summary>
        private static readonly List<RaycastResult> PointerHits = new List<RaycastResult>();

        /// <summary>
        /// Действие ввода, на которое кнопка подписана сейчас. Пусто, если не подписана.
        /// </summary>
        private InputAction _listenedAction;

        /// <summary>
        /// Сообщено ли уже, что switcher'а нет или положений в нём мало.
        /// </summary>
        private bool _brokenSetupReported;

        /// <summary>
        /// Держать ли спокойную кнопку наведённой, даже когда мыши над ней нет. Ставит владелец.
        /// </summary>
        private bool _hoverHeld;

        /// <summary>
        /// Мышь зашла на кнопку — доступную или нет. Что это значит, решает владелец.
        /// </summary>
        public event System.Action<StateButtonBase> PointerEntered;

        /// <summary>
        /// Мышь ушла с кнопки.
        /// </summary>
        public event System.Action<StateButtonBase> PointerExited;

        /// <summary>
        /// Можно ли нажать кнопку. По умолчанию можно.
        /// </summary>
        public bool IsInteractable => _press.IsInteractable;

        /// <summary>
        /// Действие ввода клавиши кнопки или пусто. Владелец по нему включает действие и пишет подпись клавиши.
        /// </summary>
        public InputActionReference KeyAction => _keyAction;

        /// <summary>
        /// Switcher положений кнопки: его сериализует наследник, чтобы назвать в атрибуте своё перечисление.
        /// </summary>
        protected abstract UIStateSwitcher StateSwitcher { get; }

        /// <summary>
        /// Сколько положений должно быть в switcher'е: по числу значений перечисления наследника.
        /// </summary>
        protected abstract int StateCount { get; }

        /// <summary>
        /// Задаёт, можно ли нажать кнопку. «Нельзя» отменяет идущее нажатие без щелчка;
        /// «можно», когда мышь над кнопкой, сразу показывает «наведена».
        /// </summary>
        public void SetInteractable(bool value)
        {
            _press.SetInteractable(value);
            DrawState();
        }

        /// <summary>
        /// Задаёт, держать ли кнопку наведённой без мыши: например, предмет, который ждёт выбора места.
        /// Перебивает только спокойное положение: недоступная и нажатая кнопка рисуются как обычно.
        /// </summary>
        public void SetHoverHeld(bool value)
        {
            _hoverHeld = value;
            DrawState();
        }

        /// <summary>
        /// Клавишу кнопки нажали, а слушает её владелец, а не кнопка: например, клавиша места карточки,
        /// которую назначает панель. Кнопка «нажата», где бы ни была мышь; недоступная нажатие не принимает.
        /// </summary>
        public void PressKey()
        {
            _press.KeyDown();
            DrawState();
        }

        /// <summary>
        /// Клавишу, которую слушает владелец, отпустили: щелчок, если её держали на этой кнопке и мышь кнопку не жмёт.
        /// </summary>
        public void ReleaseKey()
        {
            var click = _press.KeyUp();
            DrawState();

            if (click)
                NotifyClicked();
        }

        /// <summary>
        /// Забывает наведение и нажатия без щелчка, никому не сообщая: кнопку убрали из-под мыши или показали
        /// на ней другое содержимое.
        /// </summary>
        public void ResetPress()
        {
            _press.Forget();
            DrawState();
        }

        /// <summary>
        /// Забывает нажатия без щелчка, а наведение помнит: перерисовка того же содержимого не гасит наведение.
        /// </summary>
        public void ResetPressKeepingHover()
        {
            _press.ForgetPresses();
            DrawState();
        }

        /// <summary>
        /// Мышь зашла на кнопку: доступная зовёт действия инспектора, владельцу сообщается в любом случае.
        /// </summary>
        public void OnPointerEnter(PointerEventData eventData)
        {
            _press.Enter();
            DrawState();

            if (_press.IsInteractable)
                _pointerEnteredActions.Invoke();

            PointerEntered?.Invoke(this);
        }

        /// <summary>
        /// Мышь ушла с кнопки: «обычная», даже если кнопку мыши ещё держат.
        /// </summary>
        public void OnPointerExit(PointerEventData eventData)
        {
            _press.Exit();
            DrawState();
            PointerExited?.Invoke(this);
        }

        /// <summary>
        /// Левую кнопку мыши нажали на кнопке: «нажата», пока её держат над кнопкой.
        /// </summary>
        public void OnPointerDown(PointerEventData eventData)
        {
            if (!IsLeftButton(eventData))
                return;

            _press.PointerDown();
            DrawState();
        }

        /// <summary>
        /// Левую кнопку мыши отпустили: над кнопкой — «наведена», вне её — «обычная».
        /// </summary>
        public void OnPointerUp(PointerEventData eventData)
        {
            if (!IsLeftButton(eventData))
                return;

            _press.PointerUp();
            DrawState();
        }

        /// <summary>
        /// Щелчок указателя: сообщает о щелчке, если цикл нажатия мышью его дал.
        /// </summary>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (IsLeftButton(eventData) && _press.TakeClick())
                NotifyClicked();
        }

        /// <summary>
        /// Номер положения switcher'а, которым рисуется это положение цикла нажатия.
        /// </summary>
        protected abstract int StateNumber(StateButtonState pressState);

        /// <summary>
        /// Сообщает о щелчке своим событием: один цикл нажатия — один щелчок. Недоступная кнопка сюда не попадает.
        /// </summary>
        protected abstract void NotifyClicked();

        /// <summary>
        /// Ставит положение кнопки в switcher: удерживаемая наведённой спокойная кнопка рисуется «наведена».
        /// Сломанная настройка молчит — о ней уже сообщено.
        /// </summary>
        protected void DrawState()
        {
            if (!IsSetUp())
                return;

            var state = _press.State;

            if (state == StateButtonState.Normal && _hoverHeld)
                state = StateButtonState.Hovered;

            StateSwitcher.Set(StateNumber(state));
        }

        /// <summary>
        /// Сразу сообщает о поломке настройки, чтобы её не пришлось искать по первому наведению.
        /// </summary>
        private void Awake()
        {
            IsSetUp();
        }

        /// <summary>
        /// Объект включили: подписывается на клавишу и, если курсор уже стоит над кнопкой, снова считает её
        /// наведённой. Вид после включения ставит switcher, а не кнопка.
        /// </summary>
        private void OnEnable()
        {
            ListenToKey();
            RestoreHover();
        }

        /// <summary>
        /// Возвращает наведение кнопке, включённой под неподвижным курсором: выключение и включение в одном кадре
        /// система событий не замечает и вход курсора повторно не присылает. Курсор над кнопкой — верхнее
        /// попадание луча приходится на неё или её часть.
        /// </summary>
        private void RestoreHover()
        {
            var events = EventSystem.current;
            var pointer = Pointer.current;

            if (events == null || pointer == null)
                return;

            PointerHits.Clear();
            events.RaycastAll(new PointerEventData(events) { position = pointer.position.ReadValue() }, PointerHits);

            if (PointerHits.Count == 0 || PointerHits[0].gameObject == null
                || !PointerHits[0].gameObject.transform.IsChildOf(transform))
                return;

            _press.Enter();
            DrawState();
        }

        /// <summary>
        /// Объект выключили или уничтожают: отписывается от клавиши, забывает наведение и нажатия без щелчка
        /// и рисует спокойное положение, чтобы кнопка не осталась нарисованной нажатой.
        /// </summary>
        private void OnDisable()
        {
            StopListeningToKey();
            _press.Forget();
            DrawState();
        }

        /// <summary>
        /// Подписывается на действие ввода кнопки, если оно задано.
        /// </summary>
        private void ListenToKey()
        {
            if (_keyAction == null || _keyAction.action == null)
                return;

            var action = _keyAction.action;
            _listenedAction = action;
            action.performed += OnKeyPerformed;
            action.canceled += OnKeyCanceled;
        }

        /// <summary>
        /// Снимает подписку на действие ввода, если она есть.
        /// </summary>
        private void StopListeningToKey()
        {
            if (_listenedAction == null)
                return;

            _listenedAction.performed -= OnKeyPerformed;
            _listenedAction.canceled -= OnKeyCanceled;
            _listenedAction = null;
        }

        /// <summary>
        /// Клавишу нажали: «нажата», где бы ни была мышь.
        /// </summary>
        private void OnKeyPerformed(InputAction.CallbackContext context)
        {
            PressKey();
        }

        /// <summary>
        /// Действие отпущено. Клавишу отпустили — щелчок, если её держали на этой кнопке и мышь кнопку не жмёт.
        /// Действие выключили, пока клавиша зажата, — клавишное нажатие отменяется без щелчка.
        /// </summary>
        private void OnKeyCanceled(InputAction.CallbackContext context)
        {
            if (IsKeyStillHeld(context))
            {
                _press.CancelKey();
                DrawState();
                return;
            }

            ReleaseKey();
        }

        /// <summary>
        /// Есть ли switcher со всеми положениями. Если нет — один раз пишет ошибку с именем кнопки.
        /// </summary>
        private bool IsSetUp()
        {
            var switcher = StateSwitcher;

            if (switcher != null && switcher.States.Length >= StateCount)
                return true;

            if (_brokenSetupReported)
                return false;

            _brokenSetupReported = true;
            Debug.LogError(
                $"Кнопка '{name}': нет switcher'а положений или в нём меньше {StateCount} состояний. " +
                "Нужна команда «Настроить» в меню компонента.", this);
            return false;
        }

        /// <summary>
        /// Зажата ли ещё клавиша, от которой пришло отпускание действия. Зажата — значит, отпускание прислало
        /// выключение действия, а не палец. Контекст без клавиши считается настоящим отпусканием.
        /// </summary>
        private static bool IsKeyStillHeld(InputAction.CallbackContext context)
        {
            return context.control != null && context.control.IsPressed();
        }

        /// <summary>
        /// Левая ли это кнопка мыши. Остальные кнопки мыши кнопка не считает.
        /// </summary>
        private static bool IsLeftButton(PointerEventData eventData)
        {
            return eventData != null && eventData.button == PointerEventData.InputButton.Left;
        }
    }
}
