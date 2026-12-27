using System;
using StarterKit.UI;
using UnityEngine;
using UnityEngine.UI;
using Vortex.Tools.UI.Attributes;
using Vortex.Tools.UI.StateSwitcher;

namespace Game.ShopView
{
    /// <summary>
    /// Корневой вид сцены рабочего дня магазина: координирует HUD, фон биома, окно гостя и панели фаз дня,
    /// переключает активную панель через <see cref="UIStateSwitcher"/> и передаёт нажатия контроллеру.
    /// Передаёт HUD только доступные для чтения показатели игрока и визита.
    /// Методы отображения находятся в ShopDayViewDisplay.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed partial class ShopDayView : MonoBehaviour
    {
        /// <summary>
        /// Группа канваса для блокировки ввода экрана магазина во время паузы.
        /// </summary>
        [SerializeField] private CanvasGroup _inputCanvasGroup;

        /// <summary>
        /// Изображение фона магазина для опциональной смены по текущему биому.
        /// </summary>
        [SerializeField] private Image _backgroundImage;

        /// <summary>
        /// Переключатель активной панели действий экрана дня.
        /// </summary>
        [StateSwitcher(typeof(ShopPanelMode))]
        [SerializeField] private UIStateSwitcher _panelSwitcher;

        /// <summary>
        /// Верхний HUD биома, дня, валют, счётчика гостей и настроения.
        /// </summary>
        [SerializeField] private ShopHudView _hud;

        /// <summary>
        /// Окно отображения текущего гостя и его имени.
        /// </summary>
        [SerializeField] private ShopGuestWindowView _guestWindow;

        /// <summary>
        /// Кнопка «Продолжить» на панели-заглушке утреннего инструктажа.
        /// </summary>
        [SerializeField] private StateButton _morningContinueButton;

        /// <summary>
        /// Кнопка «Следующий» на панели свободного времени.
        /// </summary>
        [SerializeField] private StateButton _nextGuestButton;

        /// <summary>
        /// Общая кнопка-компьютер открытия магазина ресурсов на прилавке магазина.
        /// </summary>
        [SerializeField] private StateButton _resourceShopButton;

        /// <summary>
        /// Кнопка открытия панели гардероба Хорни в паузе «Пустой магазин».
        /// </summary>
        [SerializeField] private StateButton _wardrobeButton;

        /// <summary>
        /// Изображение текущего надетого облика Хорни на экране рабочего дня.
        /// </summary>
        [SerializeField] private Image _horneyImage;

        /// <summary>
        /// Панель-заглушка диалога с гостем.
        /// </summary>
        [SerializeField] private DialogStubPanelView _dialogStub;

        /// <summary>
        /// Панель этапа 1 дедукции (выбор гипотезы).
        /// </summary>
        [SerializeField] private HypothesisPanelView _hypothesisPanel;

        /// <summary>
        /// Панель этапа 2 дедукции (выбор товара).
        /// </summary>
        [SerializeField] private ProductPanelView _productPanel;

        /// <summary>
        /// Панель-заглушка режима крафта.
        /// </summary>
        [SerializeField] private CraftStubPanelView _craftStub;

        /// <summary>
        /// Панель-заглушка реакции или ухода гостя.
        /// </summary>
        [SerializeField] private ReactionStubPanelView _reactionStub;

        /// <summary>
        /// Панель итогов рабочего дня.
        /// </summary>
        [SerializeField] private DayEndPanelView _dayEndPanel;

        /// <summary>
        /// Всплывающая панель магазина ресурсов и обмена валют поверх экрана дня.
        /// </summary>
        [SerializeField] private ResourceShopPanelView _resourceShopPanel;

        /// <summary>
        /// Всплывающая панель гардероба Хорни поверх экрана дня.
        /// </summary>
        [SerializeField] private WardrobePanelView _wardrobePanel;

        /// <summary>
        /// Каталог внешнего вида и названий биомов.
        /// </summary>
        private BiomeLookCatalog _biomeLooks;

        /// <summary>
        /// Каталог внешности и имён гостей.
        /// </summary>
        private GuestLookCatalog _guestLooks;

        /// <summary>
        /// Каталог внешности и подсказок товаров.
        /// </summary>
        private ProductLookCatalog _productLooks;

        /// <summary>
        /// Каталог внешности и подсказок визуальных вариантов товаров.
        /// </summary>
        private ProductVariantLookCatalog _variantLooks;

        /// <summary>
        /// Каталог внешнего вида и подсказок скинов Хорни.
        /// </summary>
        private HorneySkinLookCatalog _horneySkinLooks;

        /// <summary>
        /// Каталог внешнего вида и подсказок аутфитов Хорни.
        /// </summary>
        private HorneyOutfitLookCatalog _horneyOutfitLooks;

        /// <summary>
        /// Исходный спрайт фона сцены на случай, если у биома не задан отдельный фон.
        /// </summary>
        private Sprite _defaultBackgroundSprite;

        /// <summary>
        /// Запоминался ли исходный спрайт фона сцены.
        /// </summary>
        private bool _defaultBackgroundCaptured;

        /// <summary>
        /// Подготовлен ли экран и подписан ли на дочерние панели.
        /// </summary>
        private bool _prepared;

        /// <summary>
        /// Нажата кнопка «Продолжить» на заглушке утреннего инструктажа.
        /// </summary>
        public event Action MorningContinueClicked;

        /// <summary>
        /// Нажата кнопка «Следующий» в пустом магазине.
        /// </summary>
        public event Action NextGuestClicked;

        /// <summary>
        /// Нажата общая кнопка-компьютер открытия магазина ресурсов.
        /// </summary>
        public event Action ResourceShopClicked;

        /// <summary>
        /// Нажата кнопка открытия гардероба Хорни.
        /// </summary>
        public event Action WardrobeClicked;

        /// <summary>Источник ввода панели DialogStubPanelView.</summary>
        public DialogStubPanelView DialogStub => _dialogStub;

        /// <summary>Источник ввода панели HypothesisPanelView.</summary>
        public HypothesisPanelView HypothesisPanel => _hypothesisPanel;

        /// <summary>Источник ввода панели ProductPanelView.</summary>
        public ProductPanelView ProductPanel => _productPanel;

        /// <summary>Источник ввода панели CraftStubPanelView.</summary>
        public CraftStubPanelView CraftStub => _craftStub;

        /// <summary>Источник ввода панели ReactionStubPanelView.</summary>
        public ReactionStubPanelView ReactionStub => _reactionStub;

        /// <summary>Источник ввода панели DayEndPanelView.</summary>
        public DayEndPanelView DayEndPanel => _dayEndPanel;

        /// <summary>
        /// Кадровый шаг времени (в секундах) для внешнего управления таймером обслуживания.
        /// Поднимается в Update только при наличии подписчиков.
        /// </summary>
        public event Action<float> FrameTicked;

        /// <summary>
        /// Всплывающая панель магазина ресурсов и обмена валют экрана дня.
        /// </summary>
        public ResourceShopPanelView ResourceShopPanel => _resourceShopPanel;

        /// <summary>
        /// Всплывающая панель гардероба Хорни экрана дня.
        /// </summary>
        public WardrobePanelView WardrobePanel => _wardrobePanel;

        /// <summary>
        /// Передаёт каталоги вида, подготавливает все дочерние панели и подписывается на их события.
        /// </summary>
        public void Prepare(
            BiomeLookCatalog biomeLooks,
            GuestLookCatalog guestLooks,
            ProductLookCatalog productLooks,
            ProductVariantLookCatalog variantLooks = null,
            IngredientLookCatalog ingredientLooks = null,
            HorneySkinLookCatalog horneySkinLooks = null,
            HorneyOutfitLookCatalog horneyOutfitLooks = null)
        {
            _biomeLooks = biomeLooks;
            _guestLooks = guestLooks;
            _productLooks = productLooks;
            _variantLooks = variantLooks;
            _horneySkinLooks = horneySkinLooks;
            _horneyOutfitLooks = horneyOutfitLooks;

            if (!_defaultBackgroundCaptured && _backgroundImage != null)
            {
                _defaultBackgroundSprite = _backgroundImage.sprite;
                _defaultBackgroundCaptured = true;
            }

            if (_prepared)
            {
                _resourceShopPanel?.Prepare(ingredientLooks);
                _wardrobePanel?.Prepare(_horneySkinLooks, _horneyOutfitLooks);
                return;
            }

            _prepared = true;

            _hud?.Prepare();
            _guestWindow?.Prepare();
            _dialogStub?.Prepare();
            _hypothesisPanel?.Prepare();
            _productPanel?.Prepare();
            _craftStub?.Prepare();
            _reactionStub?.Prepare();
            _dayEndPanel?.Prepare();
            _resourceShopPanel?.Prepare(ingredientLooks);
            _wardrobePanel?.Prepare(_horneySkinLooks, _horneyOutfitLooks);

            if (_morningContinueButton != null)
                _morningContinueButton.Clicked += OnMorningContinueClicked;

            if (_nextGuestButton != null)
                _nextGuestButton.Clicked += OnNextGuestClicked;

            if (_resourceShopButton != null)
                _resourceShopButton.Clicked += OnResourceShopClicked;

            if (_wardrobeButton != null)
                _wardrobeButton.Clicked += OnWardrobeClicked;

            SetResourceShopAvailable(false);
            SetWardrobeAvailable(false);

        }

        /// <summary>Подключает баланс к верхней панели, если она есть на экране.</summary>
        public void BindCurrencies(Game.Player.PlayerCurrencies currencies)
        {
            _hud?.BindCurrencies(currencies);
        }

        /// <summary>
        /// Снимает все подписки корневого вида и дочерних панелей.
        /// </summary>
        public void DisposeView()
        {
            _hud?.DisposeView();
            if (!_prepared)
                return;

            _prepared = false;

            if (_morningContinueButton != null)
                _morningContinueButton.Clicked -= OnMorningContinueClicked;

            if (_nextGuestButton != null)
                _nextGuestButton.Clicked -= OnNextGuestClicked;

            if (_resourceShopButton != null)
                _resourceShopButton.Clicked -= OnResourceShopClicked;

            if (_wardrobeButton != null)
                _wardrobeButton.Clicked -= OnWardrobeClicked;

            _dialogStub?.DisposeView();
            _hypothesisPanel?.DisposeView();
            _productPanel?.DisposeView();
            _craftStub?.DisposeView();
            _reactionStub?.DisposeView();
            _dayEndPanel?.DisposeView();
            _resourceShopPanel?.DisposeView();
            _wardrobePanel?.DisposeView();
            _guestWindow?.DisposeView();
        }

        /// <summary>
        /// Пробрасывает нажатие «Продолжить» утренней заглушки.
        /// </summary>
        private void OnMorningContinueClicked(StateButton button) => MorningContinueClicked?.Invoke();

        /// <summary>
        /// Пробрасывает нажатие «Следующий».
        /// </summary>
        private void OnNextGuestClicked(StateButton button) => NextGuestClicked?.Invoke();

        /// <summary>
        /// Пробрасывает нажатие общей кнопки-компьютера магазина ресурсов.
        /// </summary>
        private void OnResourceShopClicked(StateButton button) => ResourceShopClicked?.Invoke();

        /// <summary>
        /// Пробрасывает нажатие кнопки открытия гардероба Хорни.
        /// </summary>
        private void OnWardrobeClicked(StateButton button) => WardrobeClicked?.Invoke();

        /// <summary>
        /// Передаёт кадровый шаг времени подписчикам, только если они подключены.
        /// </summary>
        private void Update()
        {
            FrameTicked?.Invoke(Time.deltaTime);
        }

        /// <summary>
        /// Гарантирует снятие всех подписок при уничтожении экрана.
        /// </summary>
        private void OnDestroy()
        {
            DisposeView();
        }
    }
}
