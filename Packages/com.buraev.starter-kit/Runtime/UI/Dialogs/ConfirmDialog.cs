using System;
using TMPro;
using UnityEngine;
using Vortex.Tools.UI.Attributes;
using Vortex.Tools.UI.StateSwitcher;

namespace StarterKit.UI
{
    /// <summary>
    /// Окно подтверждения «текст, Да, Нет»: примитив, одно окно на сцену. Подписи кнопок живут в префабе.
    /// Показывает вопрос и отдаёт ответ ожиданием; что делать по «да», решает спросивший. Escape нажимает
    /// «Нет» слоем Escape на окне. Повторный вопрос, пока окно открыто, — ошибка в лог,
    /// прежнее ожидание не трогается, новый спросивший сразу получает «нет».
    /// </summary>
    public sealed class ConfirmDialog : MonoBehaviour
    {
        /// <summary>
        /// Текст вопроса.
        /// </summary>
        [SerializeField] private TMP_Text _messageLabel;

        /// <summary>
        /// Кнопка «Да».
        /// </summary>
        [SerializeField] private StateButton _yesButton;

        /// <summary>
        /// Кнопка «Нет».
        /// </summary>
        [SerializeField] private StateButton _noButton;

        /// <summary>
        /// Переключатель видимости окна.
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _visibilitySwitcher;

        /// <summary>
        /// Ожидание ответа на открытый вопрос. Пусто — окно закрыто.
        /// </summary>
        private AwaitableCompletionSource<bool> _answer;

        /// <summary>
        /// Открыто ли окно.
        /// </summary>
        public bool IsOpen => _answer != null;

        /// <summary>
        /// Показывает вопрос и ждёт ответ: истина — «да», ложь — «нет», Escape или уничтожение окна.
        /// </summary>
        public Awaitable<bool> Ask(string message)
        {
            EnsureConfigured();

            if (IsOpen)
            {
                Debug.LogError($"Окно подтверждения '{name}': новый вопрос, пока прежний открыт. Прежнее ожидание не тронуто.", this);
                return Answered(false);
            }

            _messageLabel.text = message ?? string.Empty;
            _answer = new AwaitableCompletionSource<bool>();
            _visibilitySwitcher.Set(VisibilityState.Visible);
            return _answer.Awaitable;
        }

        /// <summary>
        /// Закрывает открытое окно ответом «нет»: так спросивший убирает вопрос сам. Закрытое окно не трогается.
        /// </summary>
        public void Dismiss()
        {
            if (IsOpen)
                Finish(false);
        }

        /// <summary>
        /// Закрывает окно и слушает кнопки.
        /// </summary>
        private void Awake()
        {
            EnsureConfigured();
            _visibilitySwitcher.Set(VisibilityState.Hidden);
            _yesButton.Clicked += OnYesClicked;
            _noButton.Clicked += OnNoClicked;
        }

        /// <summary>
        /// Снимает подписки; открытый вопрос получает «нет».
        /// </summary>
        private void OnDestroy()
        {
            if (_yesButton != null)
                _yesButton.Clicked -= OnYesClicked;

            if (_noButton != null)
                _noButton.Clicked -= OnNoClicked;

            Dismiss();
        }

        /// <summary>
        /// «Да».
        /// </summary>
        private void OnYesClicked(StateButton button)
        {
            if (IsOpen)
                Finish(true);
        }

        /// <summary>
        /// «Нет».
        /// </summary>
        private void OnNoClicked(StateButton button)
        {
            if (IsOpen)
                Finish(false);
        }

        /// <summary>
        /// Закрывает окно и отдаёт ответ ожидающему.
        /// </summary>
        private void Finish(bool result)
        {
            var answer = _answer;
            _answer = null;

            if (_visibilitySwitcher != null)
                _visibilitySwitcher.Set(VisibilityState.Hidden);

            answer.SetResult(result);
        }

        /// <summary>
        /// Уже отвеченное ожидание: для вопроса, который задали поверх открытого.
        /// </summary>
        private static Awaitable<bool> Answered(bool result)
        {
            var answer = new AwaitableCompletionSource<bool>();
            answer.SetResult(result);
            return answer.Awaitable;
        }

        /// <summary>
        /// Бросает понятную ошибку, если деталь окна не задана.
        /// </summary>
        private void EnsureConfigured()
        {
            if (_messageLabel == null || _yesButton == null || _noButton == null || _visibilitySwitcher == null)
                throw new InvalidOperationException(
                    $"Окно подтверждения '{name}': нужны текст, две кнопки и switcher видимости.");
        }
    }
}
