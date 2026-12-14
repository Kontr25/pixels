using System;
using System.Globalization;
using StarterKit.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using Vortex.Tools.UI.Attributes;
using Vortex.Tools.UI.StateSwitcher;

namespace Game.ShopView
{
    /// <summary>
    /// Панель итогов рабочего дня: числовые показатели дня, переключение режима окончания
    /// («Следующий день» / «Следующий биом» / «Кампания пройдена») через <see cref="UIStateSwitcher"/>
    /// и кнопки перехода вперёд или выхода в главное меню.
    /// </summary>
    public sealed class DayEndPanelView : MonoBehaviour
    {
        /// <summary>
        /// Переключатель режима экрана итогов дня (заголовки, подпись и видимость кнопки перехода вперёд).
        /// </summary>
        [StateSwitcher(typeof(DayEndMode))]
        [SerializeField] private UIStateSwitcher _modeSwitcher;

        /// <summary>
        /// Число успешно обслуженных гостей.
        /// </summary>
        [SerializeField] private TMP_Text _servedValueText;

        /// <summary>
        /// Число отказов.
        /// </summary>
        [SerializeField] private TMP_Text _refusedValueText;

        /// <summary>
        /// Число недовольных уходов.
        /// </summary>
        [SerializeField] private TMP_Text _failedValueText;

        /// <summary>
        /// Суммарное изменение монет за день.
        /// </summary>
        [SerializeField] private TMP_Text _coinsDeltaText;

        /// <summary>
        /// Суммарное изменение похоти за день.
        /// </summary>
        [SerializeField] private TMP_Text _lustDeltaText;

        /// <summary>
        /// Кнопка перехода вперёд («Следующий день» или «Следующий биом»).
        /// </summary>
        [FormerlySerializedAs("_restartDayButton")]
        [SerializeField] private StateButton _nextButton;

        /// <summary>
        /// Кнопка «В главное меню».
        /// </summary>
        [SerializeField] private StateButton _toMenuButton;

        /// <summary>
        /// Выполнялась ли подписка панели.
        /// </summary>
        private bool _prepared;

        /// <summary>
        /// Игрок нажал кнопку перехода на следующий день или следующий биом.
        /// </summary>
        public event Action ContinueNextDayClicked;

        /// <summary>
        /// Игрок нажал «В главное меню».
        /// </summary>
        public event Action ExitToMenuClicked;

        /// <summary>
        /// Подписывается на кнопки экрана конца дня.
        /// </summary>
        public void Prepare()
        {
            if (_prepared)
                return;

            _prepared = true;

            if (_nextButton != null)
                _nextButton.Clicked += OnNextClicked;

            if (_toMenuButton != null)
                _toMenuButton.Clicked += OnExitClicked;
        }

        /// <summary>
        /// Снимает подписки панели.
        /// </summary>
        public void DisposeView()
        {
            if (!_prepared)
                return;

            _prepared = false;

            if (_nextButton != null)
                _nextButton.Clicked -= OnNextClicked;

            if (_toMenuButton != null)
                _toMenuButton.Clicked -= OnExitClicked;
        }

        /// <summary>
        /// Заполняет числовые поля статистики завершённого рабочего дня и выставляет режим экрана.
        /// </summary>
        public void Bind(DaySummaryViewData summary)
        {
            if (_modeSwitcher != null)
                _modeSwitcher.Set(summary.Mode);

            if (_servedValueText != null)
                _servedValueText.text = summary.ServedCount.ToString(CultureInfo.InvariantCulture);

            if (_refusedValueText != null)
                _refusedValueText.text = summary.RefusedCount.ToString(CultureInfo.InvariantCulture);

            if (_failedValueText != null)
                _failedValueText.text = summary.FailedCount.ToString(CultureInfo.InvariantCulture);

            if (_coinsDeltaText != null)
                _coinsDeltaText.text = FormatDelta(summary.TotalCoinsDelta);

            if (_lustDeltaText != null)
                _lustDeltaText.text = FormatDelta(summary.TotalLustDelta);
        }

        /// <summary>
        /// Форматирует итоговую дельту со знаком плюс для положительных чисел.
        /// </summary>
        private static string FormatDelta(int delta)
        {
            return delta > 0
                ? "+" + delta.ToString(CultureInfo.InvariantCulture)
                : delta.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Сообщает о нажатии кнопки перехода вперёд.
        /// </summary>
        private void OnNextClicked(StateButton button)
        {
            ContinueNextDayClicked?.Invoke();
        }

        /// <summary>
        /// Сообщает о нажатии «В главное меню».
        /// </summary>
        private void OnExitClicked(StateButton button)
        {
            ExitToMenuClicked?.Invoke();
        }

        /// <summary>
        /// Снимает подписки при уничтожении объекта.
        /// </summary>
        private void OnDestroy()
        {
            DisposeView();
        }
    }
}
