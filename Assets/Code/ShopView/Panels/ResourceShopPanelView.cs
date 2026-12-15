using System;
using System.Collections.Generic;
using System.Text;
using DG.Tweening;
using StarterKit.Localization;
using StarterKit.Tooltips;
using StarterKit.UI;
using TMPro;
using UnityEngine;
using Vortex.Tools.UI.Attributes;
using Vortex.Tools.UI.StateSwitcher;

namespace Game.ShopView
{
    /// <summary>
    /// Черновая всплывающая панель «Магазин ресурсов и обмен»: каталог доступных ингредиентов,
    /// фильтр недостающего, корзина с показом только ненулевых валют, секция обмена валют
    /// и неблокирующая точка анимации доставки. Закрывается первым нажатием Escape через <see cref="EscapeLayer"/>.
    /// </summary>
    public sealed class ResourceShopPanelView : MonoBehaviour
    {
        /// <summary>
        /// Переключатель видимости всей всплывающей панели (управляет дочерним Content с EscapeLayer).
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _visibilitySwitcher;

        /// <summary>
        /// Переключатель активной вкладки панели (магазин ингредиентов или обмен валют).
        /// </summary>
        [StateSwitcher(typeof(ResourceShopTab))]
        [SerializeField] private UIStateSwitcher _tabSwitcher;

        /// <summary>
        /// Переключатель видимости вкладки обмена валют (скрыта, пока обмен не открыт).
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _exchangeTabVisibilitySwitcher;

        /// <summary>
        /// Кнопка переключения на вкладку магазина ингредиентов.
        /// </summary>
        [SerializeField] private StateButton _ingredientsTabButton;

        /// <summary>
        /// Кнопка переключения на вкладку обмена валют.
        /// </summary>
        [SerializeField] private StateButton _exchangeTabButton;

        /// <summary>
        /// Кнопка закрытия панели (подключается в EscapeLayer на объекте Content).
        /// </summary>
        [SerializeField] private StateButton _closeButton;

        /// <summary>
        /// Переключатель видимости баннера активного фильтра недостающих ингредиентов.
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _filterBannerSwitcher;

        /// <summary>
        /// Кнопка сброса фильтра ко всему каталогу.
        /// </summary>
        [SerializeField] private StateButton _resetFilterButton;

        /// <summary>
        /// Переключатель видимости блока недоступных к покупке недостающих ингредиентов.
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _unavailableMissingSwitcher;

        /// <summary>
        /// Текстовое поле списка недостающих ингредиентов, недоступных к покупке в магазине.
        /// </summary>
        [SerializeField] private TMP_Text _unavailableMissingText;

        /// <summary>
        /// Контейнер для строк каталога ингредиентов.
        /// </summary>
        [SerializeField] private Transform _itemsContainer;

        /// <summary>
        /// Шаблон строки каталога ингредиентов.
        /// </summary>
        [SerializeField] private ResourceShopItemView _itemTemplate;

        /// <summary>
        /// Переключатель видимости итоговой суммы корзины в монетах.
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _cartCoinsSwitcher;

        /// <summary>
        /// Поле итоговой суммы корзины в монетах.
        /// </summary>
        [SerializeField] private TMP_Text _cartCoinsText;

        /// <summary>
        /// Переключатель видимости итоговой суммы корзины в похоти.
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _cartLustSwitcher;

        /// <summary>
        /// Поле итоговой суммы корзины в похоти.
        /// </summary>
        [SerializeField] private TMP_Text _cartLustText;

        /// <summary>
        /// Кнопка очистки корзины.
        /// </summary>
        [SerializeField] private StateButton _clearCartButton;

        /// <summary>
        /// Кнопка оплаты всей корзины.
        /// </summary>
        [SerializeField] private StateButton _purchaseCartButton;

        /// <summary>
        /// Переключатель выбранного направления обмена валют.
        /// </summary>
        [StateSwitcher(typeof(CurrencyExchangeDirectionView))]
        [SerializeField] private UIStateSwitcher _exchangeDirectionSwitcher;

        /// <summary>
        /// Кнопка выбора направления «Монеты → Похоть».
        /// </summary>
        [SerializeField] private StateButton _coinsToLustButton;

        /// <summary>
        /// Кнопка выбора направления «Похоть → Монеты».
        /// </summary>
        [SerializeField] private StateButton _lustToCoinsButton;

        /// <summary>
        /// Поле числа отдаваемой валюты за одну порцию курса.
        /// </summary>
        [SerializeField] private TMP_Text _rateGiveText;

        /// <summary>
        /// Поле числа получаемой валюты за одну порцию курса.
        /// </summary>
        [SerializeField] private TMP_Text _rateReceiveText;

        /// <summary>
        /// Кнопка уменьшения числа порций обмена («−»).
        /// </summary>
        [SerializeField] private StateButton _decrementPortionsButton;

        /// <summary>
        /// Поле числа выбранных порций обмена.
        /// </summary>
        [SerializeField] private TMP_Text _portionsText;

        /// <summary>
        /// Кнопка увеличения числа порций обмена («+»).
        /// </summary>
        [SerializeField] private StateButton _incrementPortionsButton;

        /// <summary>
        /// Поле итоговой отдаваемой суммы обмена.
        /// </summary>
        [SerializeField] private TMP_Text _totalGiveText;

        /// <summary>
        /// Поле итоговой получаемой суммы обмена.
        /// </summary>
        [SerializeField] private TMP_Text _totalReceiveText;

        /// <summary>
        /// Кнопка подтверждения обмена валют.
        /// </summary>
        [SerializeField] private StateButton _exchangeButton;

        /// <summary>
        /// Переключатель видимости индикатора анимации доставки.
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _deliverySwitcher;

        /// <summary>
        /// Объект индикатора анимации доставки для неблокирующего DOTween-пульса.
        /// </summary>
        [SerializeField] private RectTransform _deliveryIndicator;

        /// <summary>
        /// Целевой масштаб пульса индикатора доставки.
        /// </summary>
        [SerializeField, Min(1f)] private float _deliveryPulseScale = 1.12f;

        /// <summary>
        /// Длительность половины пульса индикатора доставки в секундах.
        /// </summary>
        [SerializeField, Min(0.05f)] private float _deliveryPulseDuration = 0.16f;

        /// <summary>
        /// Задержка показа индикатора доставки до скрытия в секундах.
        /// </summary>
        [SerializeField, Min(0f)] private float _deliveryHoldDuration = 0.6f;

        /// <summary>
        /// Созданный пул строк каталога ингредиентов.
        /// </summary>
        private readonly List<ResourceShopItemView> _itemPool = new List<ResourceShopItemView>();

        /// <summary>
        /// Последний список недоступных к покупке недостающих позиций для обновления при смене языка.
        /// </summary>
        private readonly List<ResourceShopMissingUnavailableViewData> _lastUnavailable =
            new List<ResourceShopMissingUnavailableViewData>();

        /// <summary>
        /// Каталог внешнего вида ингредиентов.
        /// </summary>
        private IngredientLookCatalog _ingredientLooks;

        /// <summary>
        /// Активная последовательность анимации доставки.
        /// </summary>
        private Sequence _deliverySequence;

        /// <summary>
        /// Выполнялась ли подписка панели.
        /// </summary>
        private bool _prepared;

        /// <summary>
        /// Открыта ли панель сейчас.
        /// </summary>
        public bool IsOpen { get; private set; }

        /// <summary>
        /// Нажата кнопка закрытия панели (или Escape через EscapeLayer).
        /// </summary>
        public event Action CloseClicked;

        /// <summary>
        /// Выбрана вкладка панели (магазин или обмен).
        /// </summary>
        public event Action<ResourceShopTab> TabSelected;

        /// <summary>
        /// Нажата кнопка сброса фильтра недостающих ингредиентов.
        /// </summary>
        public event Action ResetFilterClicked;

        /// <summary>
        /// Нажата кнопка «+» у строки ингредиента.
        /// </summary>
        public event Action<string> IncrementItemClicked;

        /// <summary>
        /// Нажата кнопка «−» у строки ингредиента.
        /// </summary>
        public event Action<string> DecrementItemClicked;

        /// <summary>
        /// Нажата кнопка очистки корзины.
        /// </summary>
        public event Action ClearCartClicked;

        /// <summary>
        /// Нажата кнопка покупки всей корзины.
        /// </summary>
        public event Action PurchaseCartClicked;

        /// <summary>
        /// Выбрано направление обмена валют.
        /// </summary>
        public event Action<CurrencyExchangeDirectionView> ExchangeDirectionSelected;

        /// <summary>
        /// Нажата кнопка увеличения числа порций обмена.
        /// </summary>
        public event Action IncrementExchangePortionsClicked;

        /// <summary>
        /// Нажата кнопка уменьшения числа порций обмена.
        /// </summary>
        public event Action DecrementExchangePortionsClicked;

        /// <summary>
        /// Нажата кнопка «Обменять».
        /// </summary>
        public event Action ExchangeClicked;

        /// <summary>
        /// Запоминает каталог вида ингредиентов и подписывается на все кнопки панели.
        /// </summary>
        public void Prepare(IngredientLookCatalog ingredientLooks)
        {
            _ingredientLooks = ingredientLooks;

            if (_prepared)
                return;

            _prepared = true;

            if (_itemTemplate != null)
            {
                _itemTemplate.Prepare();
                _itemTemplate.Hide();
            }

            if (_ingredientsTabButton != null)
                _ingredientsTabButton.Clicked += OnIngredientsTabClicked;

            if (_exchangeTabButton != null)
                _exchangeTabButton.Clicked += OnExchangeTabClicked;

            if (_closeButton != null)
                _closeButton.Clicked += OnCloseClicked;

            if (_resetFilterButton != null)
                _resetFilterButton.Clicked += OnResetFilterClicked;

            if (_clearCartButton != null)
                _clearCartButton.Clicked += OnClearCartClicked;

            if (_purchaseCartButton != null)
                _purchaseCartButton.Clicked += OnPurchaseCartClicked;

            if (_coinsToLustButton != null)
                _coinsToLustButton.Clicked += OnCoinsToLustClicked;

            if (_lustToCoinsButton != null)
                _lustToCoinsButton.Clicked += OnLustToCoinsClicked;

            if (_decrementPortionsButton != null)
                _decrementPortionsButton.Clicked += OnDecrementPortionsClicked;

            if (_incrementPortionsButton != null)
                _incrementPortionsButton.Clicked += OnIncrementPortionsClicked;

            if (_exchangeButton != null)
                _exchangeButton.Clicked += OnExchangeClicked;

            TextDictionary.LanguageChanged += RefreshUnavailableText;
            StopDelivery();
            Hide();
        }

        /// <summary>
        /// Снимает подписки панели и всех строк пула, останавливает анимацию доставки.
        /// </summary>
        public void DisposeView()
        {
            StopDelivery();

            if (!_prepared)
                return;

            _prepared = false;

            if (_ingredientsTabButton != null)
                _ingredientsTabButton.Clicked -= OnIngredientsTabClicked;

            if (_exchangeTabButton != null)
                _exchangeTabButton.Clicked -= OnExchangeTabClicked;

            if (_closeButton != null)
                _closeButton.Clicked -= OnCloseClicked;

            if (_resetFilterButton != null)
                _resetFilterButton.Clicked -= OnResetFilterClicked;

            if (_clearCartButton != null)
                _clearCartButton.Clicked -= OnClearCartClicked;

            if (_purchaseCartButton != null)
                _purchaseCartButton.Clicked -= OnPurchaseCartClicked;

            if (_coinsToLustButton != null)
                _coinsToLustButton.Clicked -= OnCoinsToLustClicked;

            if (_lustToCoinsButton != null)
                _lustToCoinsButton.Clicked -= OnLustToCoinsClicked;

            if (_decrementPortionsButton != null)
                _decrementPortionsButton.Clicked -= OnDecrementPortionsClicked;

            if (_incrementPortionsButton != null)
                _incrementPortionsButton.Clicked -= OnIncrementPortionsClicked;

            if (_exchangeButton != null)
                _exchangeButton.Clicked -= OnExchangeClicked;

            for (var index = 0; index < _itemPool.Count; index++)
            {
                var item = _itemPool[index];

                if (item == null)
                    continue;

                item.IncrementClicked -= OnItemIncrementClicked;
                item.DecrementClicked -= OnItemDecrementClicked;
                item.DisposeView();
            }

            if (_itemTemplate != null)
                _itemTemplate.DisposeView();

            TextDictionary.LanguageChanged -= RefreshUnavailableText;
        }

        /// <summary>
        /// Показывает панель и отображает переданный снимок данных.
        /// </summary>
        public void Show(ResourceShopViewData data)
        {
            IsOpen = true;
            Bind(data);

            if (_visibilitySwitcher != null)
                _visibilitySwitcher.Set(VisibilityState.Visible);
        }

        /// <summary>
        /// Обновляет содержимое панели по новому снимку данных без изменения видимости.
        /// </summary>
        public void Bind(ResourceShopViewData data)
        {
            if (_exchangeTabVisibilitySwitcher != null)
                _exchangeTabVisibilitySwitcher.Set(
                    data.Exchange.IsUnlocked ? VisibilityState.Visible : VisibilityState.Hidden);

            var activeTab = data.Exchange.IsUnlocked ? data.ActiveTab : ResourceShopTab.Ingredients;

            if (_tabSwitcher != null)
                _tabSwitcher.Set(activeTab);

            BindFilter(data);
            BindItems(data.Items);
            BindCart(data.Cart);
            BindExchange(data.Exchange);
        }

        /// <summary>
        /// Скрывает панель, гасит подсказки и безопасно прерывает анимацию доставки.
        /// </summary>
        public void Hide()
        {
            IsOpen = false;
            StopDelivery();
            TooltipController.HideAll();

            if (_visibilitySwitcher != null)
                _visibilitySwitcher.Set(VisibilityState.Hidden);
        }

        /// <summary>
        /// Точка расширения для анимации доставки после успешной покупки корзины (не блокирует ввод).
        /// </summary>
        public void PlayDelivery(IReadOnlyList<string> deliveredIngredientIds)
        {
            StopDelivery();

            if (_deliverySwitcher != null)
                _deliverySwitcher.Set(VisibilityState.Visible);

            if (_deliveryIndicator == null)
                return;

            _deliveryIndicator.localScale = Vector3.one;
            _deliverySequence = DOTween.Sequence()
                .SetUpdate(true)
                .Append(_deliveryIndicator.DOScale(_deliveryPulseScale, _deliveryPulseDuration).SetEase(Ease.OutQuad))
                .Append(_deliveryIndicator.DOScale(1f, _deliveryPulseDuration).SetEase(Ease.InQuad))
                .AppendInterval(_deliveryHoldDuration)
                .OnComplete(HideDeliveryIndicator);
        }

        /// <summary>
        /// Безопасно останавливает активную анимацию доставки и скрывает индикатор.
        /// </summary>
        public void StopDelivery()
        {
            if (_deliverySequence != null)
            {
                _deliverySequence.Kill();
                _deliverySequence = null;
            }

            if (_deliveryIndicator != null)
                _deliveryIndicator.localScale = Vector3.one;

            HideDeliveryIndicator();
        }

        /// <summary>
        /// Скрывает индикатор доставки через переключатель видимости.
        /// </summary>
        private void HideDeliveryIndicator()
        {
            if (_deliverySwitcher != null)
                _deliverySwitcher.Set(VisibilityState.Hidden);
        }

        /// <summary>
        /// Обновляет баннер фильтра и список недоступных к покупке недостающих ингредиентов.
        /// </summary>
        private void BindFilter(ResourceShopViewData data)
        {
            if (_filterBannerSwitcher != null)
                _filterBannerSwitcher.Set(data.IsFilterActive ? VisibilityState.Visible : VisibilityState.Hidden);

            _lastUnavailable.Clear();

            for (var index = 0; index < data.UnavailableMissing.Count; index++)
                _lastUnavailable.Add(data.UnavailableMissing[index]);

            var hasUnavailable = data.IsFilterActive && _lastUnavailable.Count > 0;

            if (_unavailableMissingSwitcher != null)
                _unavailableMissingSwitcher.Set(hasUnavailable ? VisibilityState.Visible : VisibilityState.Hidden);

            RefreshUnavailableText();
        }

        /// <summary>
        /// Обновляет текстовый список недоступных к покупке недостающих ингредиентов на текущем языке.
        /// </summary>
        private void RefreshUnavailableText()
        {
            if (_unavailableMissingText == null)
                return;

            if (_lastUnavailable.Count == 0)
            {
                _unavailableMissingText.text = string.Empty;
                return;
            }

            var culture = TextDictionary.Culture;
            var builder = new StringBuilder();

            for (var index = 0; index < _lastUnavailable.Count; index++)
            {
                var item = _lastUnavailable[index];
                var nameKey = _ingredientLooks != null && _ingredientLooks.TryGetEntry(item.IngredientId, out var entry)
                    ? entry.NameKey
                    : item.IngredientId;

                if (index > 0)
                    builder.Append(", ");

                builder.Append(TextDictionary.TranslateOrKey(nameKey))
                    .Append(" ×")
                    .Append(item.MissingAmount.ToString(culture));
            }

            _unavailableMissingText.text = builder.ToString();
        }

        /// <summary>
        /// Обновляет строки каталога ингредиентов, при необходимости доращивая пул из шаблона.
        /// </summary>
        private void BindItems(IReadOnlyList<ResourceShopItemViewData> items)
        {
            EnsurePoolSize(items.Count);

            for (var index = 0; index < _itemPool.Count; index++)
            {
                var row = _itemPool[index];

                if (row == null)
                    continue;

                if (index < items.Count)
                    row.Bind(items[index], _ingredientLooks);
                else
                    row.Hide();
            }
        }

        /// <summary>
        /// Гарантирует достаточное число инстансов строк каталога в пуле.
        /// </summary>
        private void EnsurePoolSize(int requiredCount)
        {
            if (_itemTemplate == null || _itemsContainer == null)
                return;

            while (_itemPool.Count < requiredCount)
            {
                var instance = Instantiate(_itemTemplate, _itemsContainer);
                instance.Prepare();
                instance.IncrementClicked += OnItemIncrementClicked;
                instance.DecrementClicked += OnItemDecrementClicked;
                _itemPool.Add(instance);
            }
        }

        /// <summary>
        /// Обновляет подвал корзины: только ненулевые валюты и доступность кнопок очистки и покупки.
        /// </summary>
        private void BindCart(ResourceShopCartViewData cart)
        {
            var culture = TextDictionary.Culture;

            if (_cartCoinsSwitcher != null)
                _cartCoinsSwitcher.Set(cart.TotalCoins > 0 ? VisibilityState.Visible : VisibilityState.Hidden);

            if (_cartCoinsText != null)
                _cartCoinsText.text = cart.TotalCoins.ToString(culture);

            if (_cartLustSwitcher != null)
                _cartLustSwitcher.Set(cart.TotalLust > 0 ? VisibilityState.Visible : VisibilityState.Hidden);

            if (_cartLustText != null)
                _cartLustText.text = cart.TotalLust.ToString(culture);

            if (_clearCartButton != null)
                _clearCartButton.SetInteractable(cart.CanClear);

            if (_purchaseCartButton != null)
                _purchaseCartButton.SetInteractable(cart.CanPurchase);
        }

        /// <summary>
        /// Обновляет поля курса, выбранного направления, порций и итоговых сумм секции обмена валют.
        /// </summary>
        private void BindExchange(ResourceShopExchangeViewData exchange)
        {
            if (_exchangeDirectionSwitcher != null)
                _exchangeDirectionSwitcher.Set(exchange.Direction);

            var culture = TextDictionary.Culture;

            if (_rateGiveText != null)
                _rateGiveText.text = exchange.GivePerPortion.ToString(culture);

            if (_rateReceiveText != null)
                _rateReceiveText.text = exchange.ReceivePerPortion.ToString(culture);

            if (_portionsText != null)
                _portionsText.text = exchange.Portions.ToString(culture);

            if (_totalGiveText != null)
                _totalGiveText.text = exchange.TotalGive.ToString(culture);

            if (_totalReceiveText != null)
                _totalReceiveText.text = exchange.TotalReceive.ToString(culture);

            if (_incrementPortionsButton != null)
                _incrementPortionsButton.SetInteractable(exchange.CanIncrement);

            if (_decrementPortionsButton != null)
                _decrementPortionsButton.SetInteractable(exchange.CanDecrement);

            if (_exchangeButton != null)
                _exchangeButton.SetInteractable(exchange.CanExchange);
        }

        /// <summary>
        /// Пробрасывает выбор вкладки магазина ингредиентов.
        /// </summary>
        private void OnIngredientsTabClicked(StateButton button) => TabSelected?.Invoke(ResourceShopTab.Ingredients);

        /// <summary>
        /// Пробрасывает выбор вкладки обмена валют.
        /// </summary>
        private void OnExchangeTabClicked(StateButton button) => TabSelected?.Invoke(ResourceShopTab.Exchange);

        /// <summary>
        /// Пробрасывает нажатие кнопки закрытия панели.
        /// </summary>
        private void OnCloseClicked(StateButton button) => CloseClicked?.Invoke();

        /// <summary>
        /// Пробрасывает нажатие сброса фильтра.
        /// </summary>
        private void OnResetFilterClicked(StateButton button) => ResetFilterClicked?.Invoke();

        /// <summary>
        /// Пробрасывает нажатие «+» строки ингредиента.
        /// </summary>
        private void OnItemIncrementClicked(string ingredientId) => IncrementItemClicked?.Invoke(ingredientId);

        /// <summary>
        /// Пробрасывает нажатие «−» строки ингредиента.
        /// </summary>
        private void OnItemDecrementClicked(string ingredientId) => DecrementItemClicked?.Invoke(ingredientId);

        /// <summary>
        /// Пробрасывает нажатие очистки корзины.
        /// </summary>
        private void OnClearCartClicked(StateButton button) => ClearCartClicked?.Invoke();

        /// <summary>
        /// Пробрасывает нажатие оплаты корзины.
        /// </summary>
        private void OnPurchaseCartClicked(StateButton button) => PurchaseCartClicked?.Invoke();

        /// <summary>
        /// Пробрасывает выбор направления «Монеты → Похоть».
        /// </summary>
        private void OnCoinsToLustClicked(StateButton button) =>
            ExchangeDirectionSelected?.Invoke(CurrencyExchangeDirectionView.CoinsToLust);

        /// <summary>
        /// Пробрасывает выбор направления «Похоть → Монеты».
        /// </summary>
        private void OnLustToCoinsClicked(StateButton button) =>
            ExchangeDirectionSelected?.Invoke(CurrencyExchangeDirectionView.LustToCoins);

        /// <summary>
        /// Пробрасывает нажатие «−» порций обмена.
        /// </summary>
        private void OnDecrementPortionsClicked(StateButton button) => DecrementExchangePortionsClicked?.Invoke();

        /// <summary>
        /// Пробрасывает нажатие «+» порций обмена.
        /// </summary>
        private void OnIncrementPortionsClicked(StateButton button) => IncrementExchangePortionsClicked?.Invoke();

        /// <summary>
        /// Пробрасывает нажатие кнопки «Обменять».
        /// </summary>
        private void OnExchangeClicked(StateButton button) => ExchangeClicked?.Invoke();

        /// <summary>
        /// Гарантирует снятие подписок и остановку анимаций при уничтожении объекта.
        /// </summary>
        private void OnDestroy()
        {
            DisposeView();
        }
    }
}
