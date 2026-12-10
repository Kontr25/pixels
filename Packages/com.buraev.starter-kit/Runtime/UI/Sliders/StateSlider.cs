using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Vortex.Tools.UI.Attributes;
using Vortex.Tools.UI.StateSwitcher;

namespace StarterKit.UI
{
    /// <summary>
    /// Ползунок со состояниями «обычный / наведён / тянут»: примитив для окон настроек.
    /// Механика значения 0..1 — обычный UGUI <see cref="Slider"/> на том же объекте: события указателя
    /// UGUI отдаёт объекту, на котором стоит слушатель, поэтому положения считает сосед слайдера, а не родитель.
    /// Вид положений — switcher на дочернем объекте, его настраивает владелец. Наружу — событие
    /// «значение изменилось». Что значение значит, решает владелец ползунка.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StateSlider : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        /// <summary>
        /// Слайдер UGUI на этом же объекте: держит значение, дорожку, заливку и ручку.
        /// </summary>
        [SerializeField, Tooltip("Слайдер UGUI на этом же объекте: значение 0..1, дорожка, заливка, ручка.")]
        private Slider _slider;

        /// <summary>
        /// Переключатель положения на дочернем объекте: обычный, наведён, тянут.
        /// </summary>
        [StateSwitcher(typeof(StateSliderState))]
        [SerializeField, Tooltip("Switcher положений на дочернем объекте States.")]
        private UIStateSwitcher _stateSwitcher;

        /// <summary>
        /// Мышь над ползунком.
        /// </summary>
        private bool _hovered;

        /// <summary>
        /// Левая кнопка мыши нажата на ползунке.
        /// </summary>
        private bool _dragged;

        /// <summary>
        /// Сообщено ли уже, что ползунок не настроен.
        /// </summary>
        private bool _brokenSetupReported;

        /// <summary>
        /// Значение изменилось.
        /// </summary>
        public event Action<float> ValueChanged;

        /// <summary>
        /// Мышь зашла на ползунок.
        /// </summary>
        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            DrawState();
        }

        /// <summary>
        /// Мышь ушла с ползунка.
        /// </summary>
        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            DrawState();
        }

        /// <summary>
        /// Левую кнопку мыши нажали на ползунке: его тянут, пока не отпустят.
        /// </summary>
        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
                return;

            _dragged = true;
            DrawState();
        }

        /// <summary>
        /// Левую кнопку мыши отпустили.
        /// </summary>
        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
                return;

            _dragged = false;
            DrawState();
        }

        /// <summary>
        /// Слушает слайдер и рисует положение.
        /// </summary>
        private void OnEnable()
        {
            if (_slider != null)
                _slider.onValueChanged.AddListener(OnSliderValueChanged);

            DrawState();
        }

        /// <summary>
        /// Перестаёт слушать слайдер; наведение и перетаскивание забываются.
        /// </summary>
        private void OnDisable()
        {
            if (_slider != null)
                _slider.onValueChanged.RemoveListener(OnSliderValueChanged);

            _hovered = false;
            _dragged = false;
        }

        /// <summary>
        /// Слайдер сообщил о новом значении.
        /// </summary>
        private void OnSliderValueChanged(float value)
        {
            ValueChanged?.Invoke(value);
        }

        /// <summary>
        /// Показывает положение switcher'ом: тянут важнее наведён.
        /// </summary>
        private void DrawState()
        {
            if (!IsSetUp())
                return;

            var state = _dragged ? StateSliderState.Dragged
                : _hovered ? StateSliderState.Hovered
                : StateSliderState.Normal;
            _stateSwitcher.Set(state);
        }

        /// <summary>
        /// Есть ли слайдер и switcher со всеми положениями. Если нет — один раз пишет ошибку с именем ползунка.
        /// </summary>
        private bool IsSetUp()
        {
            if (_slider != null && _stateSwitcher != null
                && _stateSwitcher.States.Length >= Enum.GetValues(typeof(StateSliderState)).Length)
                return true;

            if (_brokenSetupReported)
                return false;

            _brokenSetupReported = true;
            Debug.LogError(
                $"Ползунок '{name}': нужен слайдер UGUI на этом объекте и switcher с положениями "
                + $"{string.Join(", ", Enum.GetNames(typeof(StateSliderState)))}.", this);
            return false;
        }
    }
}
