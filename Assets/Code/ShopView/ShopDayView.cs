using System;
using System.Collections.Generic;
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
    /// Не содержит правил игры и не ссылается на модели.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShopDayView : MonoBehaviour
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
        /// Каталог внешности и подсказок ингредиентов.
        /// </summary>
        private IngredientLookCatalog _ingredientLooks;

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

        /// <summary>
        /// Нажата кнопка «К гипотезам» на заглушке диалога.
        /// </summary>
        public event Action DialogContinueClicked;

        /// <summary>
        /// Нажата кнопка «Отказать» на заглушке диалога.
        /// </summary>
        public event Action DialogRefuseClicked;

        /// <summary>
        /// Нажат слот гипотезы с указанным индексом.
        /// </summary>
        public event Action<int> HypothesisSlotClicked;

        /// <summary>
        /// Нажата кнопка «Продолжить» на панели выбора гипотезы.
        /// </summary>
        public event Action HypothesisConfirmClicked;

        /// <summary>
        /// Нажат слот товара с указанным индексом.
        /// </summary>
        public event Action<int> ProductSlotClicked;

        /// <summary>
        /// Нажата кнопка «Отпустить гостя (не хватает ресурсов)» на панели выбора товара.
        /// </summary>
        public event Action ReleaseGuestClicked;

        /// <summary>
        /// Нажата кнопка «Успех» на заглушке крафта.
        /// </summary>
        public event Action CraftSucceedClicked;

        /// <summary>
        /// Нажата кнопка «Провал» на заглушке крафта.
        /// </summary>
        public event Action CraftFailClicked;

        /// <summary>
        /// Нажата кнопка «Продолжить» на заглушке реакции или ухода.
        /// </summary>
        public event Action ReactionContinueClicked;

        /// <summary>
        /// Нажата кнопка перехода к следующему дню или следующему биому на экране конца дня.
        /// </summary>
        public event Action ContinueNextDayClicked;

        /// <summary>
        /// Нажата кнопка «В главное меню» на экране конца дня.
        /// </summary>
        public event Action ExitToMenuClicked;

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
            _ingredientLooks = ingredientLooks;
            _horneySkinLooks = horneySkinLooks;
            _horneyOutfitLooks = horneyOutfitLooks;

            if (!_defaultBackgroundCaptured && _backgroundImage != null)
            {
                _defaultBackgroundSprite = _backgroundImage.sprite;
                _defaultBackgroundCaptured = true;
            }

            if (_prepared)
            {
                _resourceShopPanel?.Prepare(_ingredientLooks);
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
            _resourceShopPanel?.Prepare(_ingredientLooks);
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

            if (_dialogStub != null)
            {
                _dialogStub.ContinueToHypothesesClicked += OnDialogContinueClicked;
                _dialogStub.RefuseClicked += OnDialogRefuseClicked;
            }

            if (_hypothesisPanel != null)
            {
                _hypothesisPanel.SlotClicked += OnHypothesisSlotClicked;
                _hypothesisPanel.ConfirmClicked += OnHypothesisConfirmClicked;
            }

            if (_productPanel != null)
            {
                _productPanel.SlotClicked += OnProductSlotClicked;
                _productPanel.ReleaseGuestClicked += OnReleaseGuestClicked;
            }

            if (_craftStub != null)
            {
                _craftStub.SucceedClicked += OnCraftSucceedClicked;
                _craftStub.FailClicked += OnCraftFailClicked;
            }

            if (_reactionStub != null)
                _reactionStub.ContinueClicked += OnReactionContinueClicked;

            if (_dayEndPanel != null)
            {
                _dayEndPanel.ContinueNextDayClicked += OnContinueNextDayClicked;
                _dayEndPanel.ExitToMenuClicked += OnExitToMenuClicked;
            }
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

            if (_dialogStub != null)
            {
                _dialogStub.ContinueToHypothesesClicked -= OnDialogContinueClicked;
                _dialogStub.RefuseClicked -= OnDialogRefuseClicked;
                _dialogStub.DisposeView();
            }

            if (_hypothesisPanel != null)
            {
                _hypothesisPanel.SlotClicked -= OnHypothesisSlotClicked;
                _hypothesisPanel.ConfirmClicked -= OnHypothesisConfirmClicked;
                _hypothesisPanel.DisposeView();
            }

            if (_productPanel != null)
            {
                _productPanel.SlotClicked -= OnProductSlotClicked;
                _productPanel.ReleaseGuestClicked -= OnReleaseGuestClicked;
                _productPanel.DisposeView();
            }

            if (_craftStub != null)
            {
                _craftStub.SucceedClicked -= OnCraftSucceedClicked;
                _craftStub.FailClicked -= OnCraftFailClicked;
                _craftStub.DisposeView();
            }

            if (_reactionStub != null)
            {
                _reactionStub.ContinueClicked -= OnReactionContinueClicked;
                _reactionStub.DisposeView();
            }

            if (_dayEndPanel != null)
            {
                _dayEndPanel.ContinueNextDayClicked -= OnContinueNextDayClicked;
                _dayEndPanel.ExitToMenuClicked -= OnExitToMenuClicked;
                _dayEndPanel.DisposeView();
            }

            _resourceShopPanel?.DisposeView();
            _wardrobePanel?.DisposeView();
            _guestWindow?.DisposeView();
        }

        /// <summary>
        /// Включает или отключает доступность общей кнопки-компьютера магазина ресурсов.
        /// </summary>
        public void SetResourceShopAvailable(bool available)
        {
            if (_resourceShopButton != null)
                _resourceShopButton.SetInteractable(available);
        }

        /// <summary>
        /// Включает или отключает доступность кнопки открытия гардероба Хорни.
        /// </summary>
        public void SetWardrobeAvailable(bool available)
        {
            if (_wardrobeButton != null)
                _wardrobeButton.SetInteractable(available);
        }

        /// <summary>
        /// Обновляет спрайт текущего облика Хорни на экране дня по ключам скина и аутфита.
        /// </summary>
        public void SetHorneyAppearance(string skinId, string outfitId)
        {
            if (_horneyImage == null)
                return;

            Sprite sprite = null;

            if (!string.IsNullOrEmpty(outfitId)
                && _horneyOutfitLooks != null
                && _horneyOutfitLooks.TryGetEntry(outfitId, out var outfitEntry))
            {
                sprite = outfitEntry.ShopSprite;
            }
            else if (_horneySkinLooks != null
                && _horneySkinLooks.TryGetEntry(skinId, out var skinEntry))
            {
                sprite = skinEntry.ShopSprite;
            }

            _horneyImage.sprite = sprite;
        }

        /// <summary>
        /// Блокирует или возвращает ввод экрана магазина (используется при паузе).
        /// </summary>
        public void SetInputBlocked(bool blocked)
        {
            if (_inputCanvasGroup == null)
                return;

            _inputCanvasGroup.interactable = !blocked;
            _inputCanvasGroup.blocksRaycasts = !blocked;
        }

        /// <summary>
        /// Обновляет название биома, номер дня в HUD и опциональный фон магазина по ключу биома.
        /// </summary>
        public void SetBiomeAndDay(string biomeId, int dayNumber, int totalDaysInBiome)
        {
            var nameKey = biomeId ?? string.Empty;
            Sprite background = null;

            if (_biomeLooks != null && _biomeLooks.TryGetBiome(biomeId, out var entry))
            {
                nameKey = entry.DisplayNameKey;
                background = entry.BackgroundSprite;
            }

            _hud?.SetProgress(nameKey, dayNumber, totalDaysInBiome);

            if (_backgroundImage != null)
                _backgroundImage.sprite = background != null ? background : _defaultBackgroundSprite;
        }

        /// <summary>
        /// Обновляет баланс монет и похоти в HUD.
        /// </summary>
        public void SetCurrencies(int coins, int lust)
        {
            _hud?.SetCurrencies(coins, lust);
        }

        /// <summary>
        /// Обновляет счётчик гостей в HUD.
        /// </summary>
        public void SetGuestCounter(int current, int total)
        {
            _hud?.SetGuestCounter(current, total);
        }

        /// <summary>
        /// Обновляет шкалу настроения гостя в HUD.
        /// </summary>
        public void SetMood(int mood, int moodMax)
        {
            _hud?.SetMood(mood, moodMax);
        }

        /// <summary>
        /// Скрывает шкалу настроения в пустом магазине.
        /// </summary>
        public void HideMood()
        {
            _hud?.HideMood();
        }

        /// <summary>
        /// Показывает и обновляет таймер обслуживания в HUD.
        /// </summary>
        public void SetTimer(float remainingSeconds, float totalSeconds)
        {
            _hud?.SetTimer(remainingSeconds, totalSeconds);
        }

        /// <summary>
        /// Скрывает таймер обслуживания в HUD.
        /// </summary>
        public void HideTimer()
        {
            _hud?.HideTimer();
        }

        /// <summary>
        /// Показывает гостя в окне магазина по паре идентификаторов (тип гостя, скин).
        /// </summary>
        public void ShowGuest(string guestId, string skinId)
        {
            if (_guestLooks != null && _guestLooks.TryGetSkin(guestId, skinId, out var skin))
                _guestWindow?.ShowGuest(skin.Sprite, skin.NameKey);
            else
                _guestWindow?.ShowGuest(null, guestId);
        }

        /// <summary>
        /// Очищает окно магазина (скрывает гостя).
        /// </summary>
        public void ClearGuest()
        {
            _guestWindow?.HideGuest();
        }

        /// <summary>
        /// Скрывает все панели действий (например, на время показа сцены новеллы).
        /// </summary>
        public void HidePanels()
        {
            SetPanelMode(ShopPanelMode.None);
        }

        /// <summary>
        /// Показывает панель-заглушку утреннего инструктажа.
        /// </summary>
        public void ShowMorningStub()
        {
            SetPanelMode(ShopPanelMode.MorningStub);
        }

        /// <summary>
        /// Показывает панель свободного времени с кнопкой «Следующий».
        /// </summary>
        public void ShowFreeTime()
        {
            SetPanelMode(ShopPanelMode.FreeTime);
        }

        /// <summary>
        /// Показывает панель-заглушку диалога с именем гостя и опциональной кнопкой отказа.
        /// </summary>
        public void ShowDialogStub(string guestId, string skinId, bool canRefuse)
        {
            var nameKey = _guestLooks != null && _guestLooks.TryGetSkin(guestId, skinId, out var skin)
                ? skin.NameKey
                : guestId;
            _dialogStub?.Bind(nameKey, canRefuse);
            SetPanelMode(ShopPanelMode.DialogStub);
        }

        /// <summary>
        /// Показывает панель выбора гипотезы и обновляет её слоты.
        /// </summary>
        public void ShowHypotheses(IReadOnlyList<HypothesisSlotViewData> slots, bool canConfirm)
        {
            _hypothesisPanel?.Bind(slots, canConfirm);
            SetPanelMode(ShopPanelMode.HypothesisSelection);
        }

        /// <summary>
        /// Показывает панель выбора товара, обновляет её слоты с подсказками и видимость кнопки отпуска гостя.
        /// </summary>
        public void ShowProducts(IReadOnlyList<ProductSlotViewData> slots, bool canReleaseGuest = false)
        {
            _productPanel?.Bind(slots, _productLooks, _variantLooks, canReleaseGuest);
            SetPanelMode(ShopPanelMode.ProductSelection);
        }

        /// <summary>
        /// Показывает панель-заглушку режима крафта для указанного товара или его визуального варианта.
        /// </summary>
        public void ShowCraftStub(string productId, string variantId = "")
        {
            Sprite icon = null;
            var nameKey = string.IsNullOrEmpty(variantId) ? productId : variantId;

            if (!string.IsNullOrEmpty(variantId)
                && _variantLooks != null
                && _variantLooks.TryGetEntry(variantId, out var variantEntry))
            {
                icon = variantEntry.Icon;
                nameKey = variantEntry.NameKey;
            }
            else if (_productLooks != null && _productLooks.TryGetEntry(productId, out var entry))
            {
                icon = entry.Icon;
                nameKey = entry.NameKey;
            }

            _craftStub?.Bind(icon, nameKey);
            SetPanelMode(ShopPanelMode.CraftStub);
        }

        /// <summary>
        /// Показывает панель-заглушку реакции или ухода гостя.
        /// </summary>
        public void ShowReactionStub(ReactionStubKind kind, string messageKey)
        {
            _reactionStub?.Bind(kind, messageKey);
            SetPanelMode(ShopPanelMode.ReactionStub);
        }

        /// <summary>
        /// Показывает экран итогов рабочего дня.
        /// </summary>
        public void ShowDayEnd(DaySummaryViewData summary)
        {
            _dayEndPanel?.Bind(summary);
            SetPanelMode(ShopPanelMode.DayEnd);
        }

        /// <summary>
        /// Переключает активную панель действий через свитчер состояний.
        /// </summary>
        private void SetPanelMode(ShopPanelMode mode)
        {
            if (_panelSwitcher != null)
                _panelSwitcher.Set(mode);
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
        /// Пробрасывает нажатие «К гипотезам» заглушки диалога.
        /// </summary>
        private void OnDialogContinueClicked() => DialogContinueClicked?.Invoke();

        /// <summary>
        /// Пробрасывает нажатие «Отказать» заглушки диалога.
        /// </summary>
        private void OnDialogRefuseClicked() => DialogRefuseClicked?.Invoke();

        /// <summary>
        /// Пробрасывает нажатие слота гипотезы.
        /// </summary>
        private void OnHypothesisSlotClicked(int index) => HypothesisSlotClicked?.Invoke(index);

        /// <summary>
        /// Пробрасывает нажатие «Продолжить» на панели гипотез.
        /// </summary>
        private void OnHypothesisConfirmClicked() => HypothesisConfirmClicked?.Invoke();

        /// <summary>
        /// Пробрасывает нажатие слота товара.
        /// </summary>
        private void OnProductSlotClicked(int index) => ProductSlotClicked?.Invoke(index);

        /// <summary>
        /// Пробрасывает нажатие «Отпустить гостя (не хватает ресурсов)» на панели выбора товара.
        /// </summary>
        private void OnReleaseGuestClicked() => ReleaseGuestClicked?.Invoke();

        /// <summary>
        /// Пробрасывает нажатие «Успех» на заглушке крафта.
        /// </summary>
        private void OnCraftSucceedClicked() => CraftSucceedClicked?.Invoke();

        /// <summary>
        /// Пробрасывает нажатие «Провал» на заглушке крафта.
        /// </summary>
        private void OnCraftFailClicked() => CraftFailClicked?.Invoke();

        /// <summary>
        /// Пробрасывает нажатие «Продолжить» на заглушке реакции.
        /// </summary>
        private void OnReactionContinueClicked() => ReactionContinueClicked?.Invoke();

        /// <summary>
        /// Пробрасывает нажатие перехода к следующему дню или биому.
        /// </summary>
        private void OnContinueNextDayClicked() => ContinueNextDayClicked?.Invoke();

        /// <summary>
        /// Пробрасывает нажатие «В главное меню».
        /// </summary>
        private void OnExitToMenuClicked() => ExitToMenuClicked?.Invoke();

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
