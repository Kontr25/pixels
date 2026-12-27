using System.Globalization;
using Game.Player;
using Game.Shop;
using StarterKit.Localization;
using StarterKit.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Vortex.Tools.UI.Attributes;
using Vortex.Tools.UI.StateSwitcher;

namespace Game.ShopView
{
    /// <summary>
    /// Верхний HUD экрана рабочего дня: отображает текущий биом и номер дня, монеты, похоть,
    /// счётчик гостей и настроение гостя.
    /// </summary>
    public sealed class ShopHudView : MonoBehaviour
    {
        /// <summary>
        /// Поле названия текущего биома.
        /// </summary>
        [SerializeField] private TMP_Text _biomeNameText;

        /// <summary>
        /// Числовое поле текущего 1-based номера дня в биоме.
        /// </summary>
        [SerializeField] private TMP_Text _dayNumberText;

        /// <summary>
        /// Числовое поле общего числа дней в текущем биоме.
        /// </summary>
        [SerializeField] private TMP_Text _biomeDaysTotalText;

        /// <summary>
        /// Числовое поле монет игрока.
        /// </summary>
        [SerializeField] private TMP_Text _coinsValueText;

        /// <summary>
        /// Числовое поле похоти игрока.
        /// </summary>
        [SerializeField] private TMP_Text _lustValueText;

        /// <summary>
        /// Поле счётчика гостей дня (формат «текущий/всего»).
        /// </summary>
        [SerializeField] private TMP_Text _guestCounterText;

        /// <summary>
        /// Переключатель видимости блока настроения гостя (скрывается в пустом магазине).
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _moodVisibilitySwitcher;

        /// <summary>
        /// Числовое поле значения настроения гостя.
        /// </summary>
        [SerializeField] private TMP_Text _moodValueText;

        /// <summary>
        /// Полоса заполнения шкалы настроения гостя.
        /// </summary>
        [SerializeField] private Image _moodFillImage;

        /// <summary>
        /// Переключатель дискретного состояния таймера обслуживания (скрыт, обычный, предупреждение).
        /// </summary>
        [StateSwitcher(typeof(ServiceTimerState))]
        [SerializeField] private UIStateSwitcher _timerStateSwitcher;

        /// <summary>
        /// Числовое поле остатка времени таймера в целых секундах (с округлением вверх).
        /// </summary>
        [SerializeField] private TMP_Text _timerValueText;

        /// <summary>
        /// Опциональная полоса заполнения остатка времени таймера.
        /// </summary>
        [SerializeField] private Image _timerFillImage;

        /// <summary>
        /// Порог остатка времени в секундах, ниже или равно которому таймер переходит в состояние Warning.
        /// </summary>
        [SerializeField, Min(0f)] private float _timerWarningThresholdSeconds = 10f;

        /// <summary>
        /// Текущий ключ локализации названия биома для обновления при смене языка.
        /// </summary>
        private string _currentBiomeNameKey = string.Empty;

        /// <summary>
        /// Подписан ли HUD на смену языка словаря.
        /// </summary>
        private bool _prepared;

        /// <summary>Источник баланса, подключаемый независимо от подписки на язык.</summary>
        private PlayerCurrencies _currencies;

        /// <summary>Показания подключённого визита без команд модели.</summary>
        private ServiceIndicators _service;

        /// <summary>Отключает предыдущего гостя и сразу рисует данные нового.</summary>
        public void BindService(ServiceIndicators service)
        {
            if (_service != null)
            {
                _service.MoodChanged -= RefreshMood;
                _service.TimerChanged -= RefreshTimer;
            }

            _service = service;
            if (service == null)
            {
                HideMood();
                HideTimer();
                return;
            }

            service.MoodChanged += RefreshMood;
            service.TimerChanged += RefreshTimer;
            RefreshMood();
            RefreshTimer();
        }

        /// <summary>Рисует настроение текущего гостя.</summary>
        private void RefreshMood()
        {
            if (_service != null)
                SetMood(_service.Mood, _service.MoodMax);
        }

        /// <summary>Отображает только активный отсчёт.</summary>
        private void RefreshTimer()
        {
            if (_service == null)
                return;

            if (_service.IsRunning)
                SetTimer(_service.Remaining, _service.Duration);
            else
                HideTimer();
        }

        /// <summary>
        /// Кэшировано ли предыдущее отображённое состояние таймера.
        /// </summary>
        private bool _hasTimerCache;

        /// <summary>
        /// Последнее отображённое целое число секунд таймера.
        /// </summary>
        private int _lastTimerWholeSeconds = -1;

        /// <summary>
        /// Последнее отображённое дискретное состояние таймера.
        /// </summary>
        private ServiceTimerState _lastTimerState = ServiceTimerState.Hidden;

        /// <summary>
        /// Порог остатка времени в секундах для переключения таймера в состояние предупреждения.
        /// </summary>
        public float TimerWarningThresholdSeconds => _timerWarningThresholdSeconds;

        /// <summary>Меняет подписку и сразу синхронизирует обе цифры, включая нули.</summary>
        public void BindCurrencies(PlayerCurrencies currencies)
        {
            if (_currencies != currencies)
            {
                if (_currencies != null)
                    _currencies.CurrenciesChanged -= RefreshCurrencies;

                _currencies = currencies;
                if (_currencies != null)
                    _currencies.CurrenciesChanged += RefreshCurrencies;
            }

            if (_currencies != null)
                RefreshCurrencies(_currencies.Coins, _currencies.Lust);
        }

        /// <summary>Изолирует ошибку отрисовки от изменения игрока и записи результата.</summary>
        private void RefreshCurrencies(int coins, int lust)
        {
            try
            {
                SetCurrencies(coins, lust);
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        /// <summary>
        /// Подписывается на смену языка для обновления названия биома.
        /// </summary>
        public void Prepare()
        {
            if (_prepared)
                return;

            _prepared = true;
            TextDictionary.LanguageChanged += RefreshBiomeName;
        }

        /// <summary>Снимает подписки на баланс и язык независимо от порядка подключения.</summary>
        public void DisposeView()
        {
            BindCurrencies(null);
            if (_service != null)
                BindService(null);
            if (!_prepared)
                return;

            _prepared = false;
            _currentBiomeNameKey = string.Empty;
            _hasTimerCache = false;
            _lastTimerWholeSeconds = -1;
            _lastTimerState = ServiceTimerState.Hidden;
            TextDictionary.LanguageChanged -= RefreshBiomeName;
        }

        /// <summary>
        /// Обновляет отображение названия текущего биома, номера дня (с 1) и числа дней в биоме.
        /// </summary>
        public void SetProgress(string biomeNameKey, int dayNumber, int totalDaysInBiome)
        {
            _currentBiomeNameKey = biomeNameKey ?? string.Empty;
            RefreshBiomeName();

            if (_dayNumberText != null)
                _dayNumberText.text = dayNumber.ToString(CultureInfo.InvariantCulture);

            if (_biomeDaysTotalText != null)
                _biomeDaysTotalText.text = totalDaysInBiome.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Обновляет отображение монет и похоти игрока.
        /// </summary>
        private void SetCurrencies(int coins, int lust)
        {
            if (_coinsValueText != null)
                _coinsValueText.text = coins.ToString(CultureInfo.InvariantCulture);

            if (_lustValueText != null)
                _lustValueText.text = lust.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Обновляет счётчик гостей дня.
        /// </summary>
        public void SetGuestCounter(int current, int total)
        {
            if (_guestCounterText != null)
                _guestCounterText.text = string.Format(CultureInfo.InvariantCulture, "{0}/{1}", current, total);
        }

        /// <summary>
        /// Показывает блок настроения гостя и обновляет его значение и заполнение шкалы.
        /// </summary>
        public void SetMood(int mood, int moodMax)
        {
            if (_moodVisibilitySwitcher != null)
                _moodVisibilitySwitcher.Set(VisibilityState.Visible);

            var ratio = moodMax > 0 ? Mathf.Clamp01((float)mood / moodMax) : 0f;

            if (_moodValueText != null)
                _moodValueText.text = string.Format(CultureInfo.InvariantCulture, "{0}%", Mathf.RoundToInt(ratio * 100f));

            if (_moodFillImage != null)
                _moodFillImage.fillAmount = ratio;
        }

        /// <summary>
        /// Скрывает блок настроения гостя в пустом магазине.
        /// </summary>
        public void HideMood()
        {
            if (_moodVisibilitySwitcher != null)
                _moodVisibilitySwitcher.Set(VisibilityState.Hidden);
        }

        /// <summary>
        /// Показывает блок таймера обслуживания, выбирает состояние Normal или Warning по порогу,
        /// выводит целые секунды с округлением вверх и обновляет полосу заполнения.
        /// </summary>
        public void SetTimer(float remainingSeconds, float totalSeconds)
        {
            var clampedRemaining = !float.IsNaN(remainingSeconds) && !float.IsInfinity(remainingSeconds) && remainingSeconds > 0f
                ? remainingSeconds
                : 0f;
            var ratio = !float.IsNaN(totalSeconds) && !float.IsInfinity(totalSeconds) && totalSeconds > 0f
                ? Mathf.Clamp01(clampedRemaining / totalSeconds)
                : 0f;
            var state = clampedRemaining <= _timerWarningThresholdSeconds
                ? ServiceTimerState.Warning
                : ServiceTimerState.Normal;
            var wholeSeconds = Mathf.CeilToInt(clampedRemaining);

            if ((!_hasTimerCache || _lastTimerState != state) && _timerStateSwitcher != null)
                _timerStateSwitcher.Set(state);

            if ((!_hasTimerCache || _lastTimerWholeSeconds != wholeSeconds) && _timerValueText != null)
                _timerValueText.text = wholeSeconds.ToString(CultureInfo.InvariantCulture);

            _hasTimerCache = true;
            _lastTimerState = state;
            _lastTimerWholeSeconds = wholeSeconds;

            if (_timerFillImage != null)
                _timerFillImage.fillAmount = ratio;
        }

        /// <summary>
        /// Скрывает блок таймера обслуживания.
        /// </summary>
        public void HideTimer()
        {
            _hasTimerCache = false;
            _lastTimerWholeSeconds = -1;
            _lastTimerState = ServiceTimerState.Hidden;

            if (_timerStateSwitcher != null)
                _timerStateSwitcher.Set(ServiceTimerState.Hidden);
        }

        /// <summary>
        /// Переводит и выставляет название текущего биома из словаря локализации.
        /// </summary>
        private void RefreshBiomeName()
        {
            if (_biomeNameText != null)
                _biomeNameText.text = TextDictionary.TranslateOrKey(_currentBiomeNameKey);
        }

        /// <summary>
        /// Гарантирует снятие подписки при уничтожении объекта.
        /// </summary>
        private void OnDestroy()
        {
            DisposeView();
        }
    }
}
