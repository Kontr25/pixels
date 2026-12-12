using System;
using StarterKit.Tooltips;
using StarterKit.UI;
using TMPro;
using UnityEngine;
using Vortex.Tools.UI.Attributes;
using Vortex.Tools.UI.StateSwitcher;

namespace Game.Testbed.TooltipLab
{
    /// <summary>
    /// Временный тестовый стенд: позволяет по клику менять TooltipId под наведённым курсором
    /// и проверять скрытие подсказки при выключении кнопки под курсором.
    /// </summary>
    public sealed class TooltipLabHarness : MonoBehaviour
    {
        /// <summary>
        /// Кнопка переключения динамического TooltipId.
        /// </summary>
        [SerializeField] private StateButton _cycleButton;

        /// <summary>
        /// Триггер подсказки на кнопке переключения.
        /// </summary>
        [SerializeField] private TooltipTrigger _cycleTrigger;

        /// <summary>
        /// Подпись кнопки переключения (показывает текущий ID).
        /// </summary>
        [SerializeField] private TMP_Text _cycleLabel;

        /// <summary>
        /// Список идентификаторов, которые перебираются по клику.
        /// </summary>
        [SerializeField] private string[] _cycleIds = Array.Empty<string>();

        /// <summary>
        /// Кнопка, которая прячет сама себя при клике для проверки защиты от залипания.
        /// </summary>
        [SerializeField] private StateButton _vanishButton;

        /// <summary>
        /// Переключатель видимости исчезающей кнопки.
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _vanishSwitcher;

        /// <summary>
        /// Кнопка возврата исчезающей кнопки.
        /// </summary>
        [SerializeField] private StateButton _restoreButton;

        /// <summary>
        /// Текущий индекс в списке перебора.
        /// </summary>
        private int _cycleIndex;

        /// <summary>
        /// Подписывается на тестовые кнопки.
        /// </summary>
        private void OnEnable()
        {
            if (_cycleButton != null)
                _cycleButton.Clicked += OnCycleClicked;

            if (_vanishButton != null)
                _vanishButton.Clicked += OnVanishClicked;

            if (_restoreButton != null)
                _restoreButton.Clicked += OnRestoreClicked;
        }

        /// <summary>
        /// Снимает подписки.
        /// </summary>
        private void OnDisable()
        {
            if (_cycleButton != null)
                _cycleButton.Clicked -= OnCycleClicked;

            if (_vanishButton != null)
                _vanishButton.Clicked -= OnVanishClicked;

            if (_restoreButton != null)
                _restoreButton.Clicked -= OnRestoreClicked;
        }

        /// <summary>
        /// Переключает TooltipId прямо под наведённым курсором.
        /// </summary>
        private void OnCycleClicked(StateButton button)
        {
            if (_cycleIds == null || _cycleIds.Length == 0 || _cycleTrigger == null)
                return;

            _cycleIndex = (_cycleIndex + 1) % _cycleIds.Length;
            var nextId = _cycleIds[_cycleIndex];
            _cycleTrigger.SetTooltip(nextId);

            if (_cycleLabel != null)
                _cycleLabel.text = string.IsNullOrEmpty(nextId) ? "Динамика: (пусто)" : $"Динамика: {nextId}";
        }

        /// <summary>
        /// Прячет кнопку под курсором: подсказка должна исчезнуть и не залипнуть.
        /// </summary>
        private void OnVanishClicked(StateButton button)
        {
            if (_vanishSwitcher != null)
                _vanishSwitcher.Set(VisibilityState.Hidden);
        }

        /// <summary>
        /// Возвращает спрятанную кнопку на экран.
        /// </summary>
        private void OnRestoreClicked(StateButton button)
        {
            if (_vanishSwitcher != null)
                _vanishSwitcher.Set(VisibilityState.Visible);
        }
    }
}
