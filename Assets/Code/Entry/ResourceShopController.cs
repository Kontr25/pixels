using System;
using System.Collections.Generic;
using System.Threading;
using Game.Economy;
using Game.Host;
using Game.ShopView;
using UnityEngine;

namespace Game.Entry
{
    /// <summary>
    /// Узкий контроллер магазина ресурсов, корзины, обмена валют и программного API экономики.
    /// Работает поверх <see cref="GameHost"/> и <see cref="ResourceShopPanelView"/> и спроектирован
    /// для переиспользования в интерфейсе компьютера (узел 09) без дублирования правил.
    /// </summary>
    public sealed class ResourceShopController : IDisposable
    {
        /// <summary>
        /// Хозяин игры (единственная точка изменения валют, секции склада и автосохранений).
        /// </summary>
        private readonly GameHost _host;

        /// <summary>
        /// Каталог ингредиентов экономики.
        /// </summary>
        private readonly IngredientCatalog _ingredientCatalog;

        /// <summary>
        /// Конфиг экономики (курсы обмена, стартовый склад).
        /// </summary>
        private readonly EconomyConfig _economyConfig;

        /// <summary>
        /// Временная корзина покупок текущей открытой сессии окна.
        /// </summary>
        private readonly ShoppingCart _cart = new ShoppingCart();

        /// <summary>
        /// Набор идентификаторов недостающих ингредиентов для подсветки и фильтрации.
        /// </summary>
        private readonly HashSet<string> _highlightedMissingIds = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Недостающие ингредиенты, недоступные к покупке в магазине в текущей точке кампании.
        /// </summary>
        private readonly List<ResourceShopMissingUnavailableViewData> _unavailableMissing =
            new List<ResourceShopMissingUnavailableViewData>();

        /// <summary>
        /// Подключённое представление всплывающей панели магазина ресурсов.
        /// </summary>
        private ResourceShopPanelView _view;

        /// <summary>
        /// Источник завершения ожидания закрытия окна при вызове из режима крафта.
        /// </summary>
        private AwaitableCompletionSource _closeWaiter;

        /// <summary>
        /// 0-based индекс биома, для которого открыто окно.
        /// </summary>
        private int _currentBiomeIndex;

        /// <summary>
        /// 0-based индекс дня внутри биома, для которого открыто окно.
        /// </summary>
        private int _currentDayIndex;

        /// <summary>
        /// Активен ли фильтр показа только недостающих ингредиентов.
        /// </summary>
        private bool _filterActive;

        /// <summary>
        /// Текущая открытая вкладка панели.
        /// </summary>
        private ResourceShopTab _activeTab = ResourceShopTab.Ingredients;

        /// <summary>
        /// Текущее выбранное направление обмена валют.
        /// </summary>
        private CurrencyExchangeDirection _exchangeDirection = CurrencyExchangeDirection.CoinsToLust;

        /// <summary>
        /// Текущее выбранное число порций обмена (не меньше 1).
        /// </summary>
        private int _exchangePortions = 1;

        /// <summary>
        /// Открыта ли панель магазина ресурсов сейчас.
        /// </summary>
        private bool _isOpen;

        /// <summary>
        /// Освобождён ли контроллер.
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// Создаёт контроллер магазина ресурсов и обмена валют.
        /// </summary>
        public ResourceShopController(
            GameHost host,
            IngredientCatalog ingredientCatalog,
            EconomyConfig economyConfig)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _ingredientCatalog = ingredientCatalog;
            _economyConfig = economyConfig;
            _host.CurrenciesChanged += OnHostCurrenciesChanged;
        }

        /// <summary>
        /// Поднимается непосредственно перед открытием панели магазина ресурсов (для взаимоисключения с другими панелями).
        /// </summary>
        public event Action Opening;

        /// <summary>
        /// Изменились склад, флаги доступности или валюты через операции экономики (покупка, обмен, программное API).
        /// </summary>
        public event Action InventoryOrCurrenciesChanged;

        /// <summary>
        /// Открыта ли панель магазина ресурсов сейчас.
        /// </summary>
        public bool IsOpen => _isOpen;

        /// <summary>Баланс меняется внутри сделки, склад обновится до итогового уведомления.</summary>
        internal bool IsChangingBalance { get; private set; }

        /// <summary>Отделяет собственную оплату от внешнего изменения валют.</summary>
        private void ChangeBalance(int coins, int lust)
        {
            IsChangingBalance = true;
            try
            {
                _host.ApplyCurrenciesDelta(coins, lust);
            }
            finally
            {
                IsChangingBalance = false;
            }
        }

        /// <summary>
        /// Текущая корзина покупок (только чтение для проверок и диагностики).
        /// </summary>
        public ShoppingCart Cart => _cart;

        /// <summary>
        /// Подключает представление панели магазина ресурсов и подписывается на все её события.
        /// </summary>
        public void AttachView(ResourceShopPanelView view)
        {
            if (_view == view)
                return;

            DetachView();
            _view = view;

            if (_view == null)
                return;

            _view.CloseClicked += Close;
            _view.TabSelected += OnTabSelected;
            _view.ResetFilterClicked += OnResetFilterClicked;
            _view.IncrementItemClicked += OnIncrementItemClicked;
            _view.DecrementItemClicked += OnDecrementItemClicked;
            _view.ClearCartClicked += OnClearCartClicked;
            _view.PurchaseCartClicked += OnPurchaseCartClicked;
            _view.ExchangeDirectionSelected += OnExchangeDirectionSelected;
            _view.IncrementExchangePortionsClicked += OnIncrementExchangePortionsClicked;
            _view.DecrementExchangePortionsClicked += OnDecrementExchangePortionsClicked;
            _view.ExchangeClicked += OnExchangeClicked;
        }

        /// <summary>
        /// Отключает текущее представление панели и закрывает активную сессию окна.
        /// </summary>
        public void DetachView()
        {
            Close();

            if (_view == null)
                return;

            _view.CloseClicked -= Close;
            _view.TabSelected -= OnTabSelected;
            _view.ResetFilterClicked -= OnResetFilterClicked;
            _view.IncrementItemClicked -= OnIncrementItemClicked;
            _view.DecrementItemClicked -= OnDecrementItemClicked;
            _view.ClearCartClicked -= OnClearCartClicked;
            _view.PurchaseCartClicked -= OnPurchaseCartClicked;
            _view.ExchangeDirectionSelected -= OnExchangeDirectionSelected;
            _view.IncrementExchangePortionsClicked -= OnIncrementExchangePortionsClicked;
            _view.DecrementExchangePortionsClicked -= OnDecrementExchangePortionsClicked;
            _view.ExchangeClicked -= OnExchangeClicked;
            _view = null;
        }

        /// <summary>
        /// Освобождает контроллер и снимает все подписки.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            DetachView();
            _host.CurrenciesChanged -= OnHostCurrenciesChanged;
        }

        /// <summary>
        /// Открывает панель магазина ресурсов в обычном режиме (без фильтра, с пустой корзиной).
        /// </summary>
        public void Open(int biomeIndex, int dayIndex)
        {
            Opening?.Invoke();
            _currentBiomeIndex = biomeIndex;
            _currentDayIndex = dayIndex;
            _cart.Clear();
            _highlightedMissingIds.Clear();
            _unavailableMissing.Clear();
            _filterActive = false;
            _activeTab = ResourceShopTab.Ingredients;
            _exchangeDirection = CurrencyExchangeDirection.CoinsToLust;
            _exchangePortions = 1;
            _isOpen = true;

            if (_view != null)
                _view.Show(BuildViewData());
        }

        /// <summary>
        /// Открывает панель магазина ресурсов с фильтром недостающих ингредиентов указанного рецепта
        /// и предзаполняет корзину доступными к покупке позициями.
        /// </summary>
        public void OpenForMissingIngredients(
            IReadOnlyList<IngredientAmount> recipe,
            int biomeIndex,
            int dayIndex)
        {
            Opening?.Invoke();
            _currentBiomeIndex = biomeIndex;
            _currentDayIndex = dayIndex;
            _highlightedMissingIds.Clear();
            _unavailableMissing.Clear();
            _activeTab = ResourceShopTab.Ingredients;
            _exchangeDirection = CurrencyExchangeDirection.CoinsToLust;
            _exchangePortions = 1;

            var inventory = ReadInventory();
            var missing = RecipeEconomyRules.CollectMissingIngredients(recipe, inventory);

            for (var index = 0; index < missing.Count; index++)
                _highlightedMissingIds.Add(missing[index].IngredientId);

            var unavailable = RecipeEconomyRules.PrefillCartForRecipe(
                _cart,
                recipe,
                _ingredientCatalog,
                inventory,
                _currentBiomeIndex,
                _currentDayIndex);

            for (var index = 0; index < unavailable.Count; index++)
                _unavailableMissing.Add(
                    new ResourceShopMissingUnavailableViewData(unavailable[index].IngredientId, unavailable[index].Amount));

            _filterActive = _highlightedMissingIds.Count > 0;
            _isOpen = true;

            if (_view != null)
                _view.Show(BuildViewData());
        }

        /// <summary>
        /// Открывает панель магазина ресурсов и асинхронно ожидает её закрытия или отмены токена (для вызова из крафта).
        /// </summary>
        public async Awaitable OpenAndWaitClosedAsync(
            int biomeIndex,
            int dayIndex,
            CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested || _view == null)
                return;

            CompleteCloseWaiter();
            var waiter = new AwaitableCompletionSource();
            _closeWaiter = waiter;
            Open(biomeIndex, dayIndex);

            using (cancellationToken.Register(Close))
            {
                await waiter.Awaitable;
            }
        }

        /// <summary>
        /// Закрывает панель магазина ресурсов, очищает корзину, фильтр и счётчик обмена и останавливает доставку.
        /// </summary>
        public void Close()
        {
            var wasOpen = _isOpen;
            _isOpen = false;
            _cart.Clear();
            _highlightedMissingIds.Clear();
            _unavailableMissing.Clear();
            _filterActive = false;
            _exchangePortions = 1;

            if (_view != null && (wasOpen || _view.IsOpen))
                _view.Hide();

            CompleteCloseWaiter();
        }

        /// <summary>
        /// Программное API: выдаёт указанное количество ингредиента на склад без открытия его в магазине.
        /// </summary>
        public bool GrantIngredient(string ingredientId, int amount, bool writeAutosave = true)
        {
            if (string.IsNullOrWhiteSpace(ingredientId) || amount <= 0)
                return false;

            var added = 0;
            var committed = _host.ChangeTogether(
                () => added = _host.ChangeSection<InventorySection, int>(
                    section => section.AddClamped(ingredientId, amount)),
                writeAutosave);

            if (!committed || added <= 0)
                return false;

            NotifyEconomyChanged();
            return true;
        }

        /// <summary>
        /// Программное API: открывает ингредиент для покупки в магазине без добавления штук на склад.
        /// </summary>
        public bool UnlockIngredientForShop(string ingredientId, bool writeAutosave = true)
        {
            if (string.IsNullOrWhiteSpace(ingredientId))
                return false;

            var unlocked = false;
            var committed = _host.ChangeTogether(
                () => unlocked = _host.ChangeSection<InventorySection, bool>(
                    section => section.UnlockIngredientForShop(ingredientId)),
                writeAutosave);

            if (!committed || !unlocked)
                return false;

            NotifyEconomyChanged();
            return true;
        }

        /// <summary>
        /// Программное API: закрывает ингредиент в списке сюжетных открытий магазина без изменения склада.
        /// </summary>
        public bool LockIngredientForShop(string ingredientId, bool writeAutosave = true)
        {
            if (string.IsNullOrWhiteSpace(ingredientId))
                return false;

            var locked = false;
            var committed = _host.ChangeTogether(
                () => locked = _host.ChangeSection<InventorySection, bool>(
                    section => section.LockIngredientForShop(ingredientId)),
                writeAutosave);

            if (!committed || !locked)
                return false;

            NotifyEconomyChanged();
            return true;
        }

        /// <summary>
        /// Программное API: открывает или закрывает обмен валют и сохраняет состояние.
        /// </summary>
        public bool SetCurrencyExchangeUnlocked(bool unlocked, bool writeAutosave = true)
        {
            var committed = _host.ChangeTogether(
                () => _host.ChangeSection<InventorySection>(section => section.SetCurrencyExchangeUnlocked(unlocked)),
                writeAutosave);

            if (!committed)
                return false;

            if (!unlocked && _activeTab == ResourceShopTab.Exchange)
                _activeTab = ResourceShopTab.Ingredients;

            NotifyEconomyChanged();
            return true;
        }

        /// <summary>
        /// Атомарно оплачивает текущую корзину, зачисляет ингредиенты на склад и сразу записывает автосохранение.
        /// </summary>
        public bool TryPurchaseCart()
        {
            var inventory = ReadInventory();

            if (!RecipeEconomyRules.TryValidateCartPurchase(
                _cart,
                _ingredientCatalog,
                inventory,
                _currentBiomeIndex,
                _currentDayIndex,
                _host.Coins,
                _host.Lust,
                out var totalCoins,
                out var totalLust))
            {
                return false;
            }

            var purchasedSnapshot = new List<IngredientAmount>(_cart.Items.Count);
            var deliveredIds = new List<string>(_cart.Items.Count);

            for (var index = 0; index < _cart.Items.Count; index++)
            {
                var line = _cart.Items[index];
                purchasedSnapshot.Add(new IngredientAmount(line.IngredientId, line.Amount));
                deliveredIds.Add(line.IngredientId);
            }

            var committed = _host.ChangeTogether(
                () =>
                {
                    ChangeBalance(-totalCoins, -totalLust);
                    _host.ChangeSection<InventorySection>(section =>
                    {
                        for (var index = 0; index < purchasedSnapshot.Count; index++)
                            section.TryAdd(purchasedSnapshot[index].IngredientId, purchasedSnapshot[index].Amount);
                    });
                },
                writeAutosave: true);

            if (!committed)
                return false;

            _cart.Clear();
            NotifyEconomyChanged();
            _view?.PlayDelivery(deliveredIds);
            return true;
        }

        /// <summary>
        /// Атомарно выполняет обмен валют по выбранному направлению и числу порций и сразу записывает автосохранение.
        /// </summary>
        public bool TryPerformExchange()
        {
            var inventory = ReadInventory();

            if (!CurrencyExchangeRules.TryCalculateExchange(
                _economyConfig,
                inventory,
                _exchangeDirection,
                _exchangePortions,
                _host.Coins,
                _host.Lust,
                out var coinsDelta,
                out var lustDelta))
            {
                return false;
            }

            var committed = _host.ChangeTogether(
                () => ChangeBalance(coinsDelta, lustDelta),
                writeAutosave: true);

            if (!committed)
                return false;

            _exchangePortions = 1;
            NotifyEconomyChanged();
            return true;
        }

        /// <summary>
        /// Собирает полный снимок данных для отрисовки панели магазина ресурсов и обмена валют.
        /// </summary>
        public ResourceShopViewData BuildViewData()
        {
            var inventory = ReadInventory();
            var available = IngredientAvailabilityRules.GetAvailableIngredients(
                _ingredientCatalog,
                _currentBiomeIndex,
                _currentDayIndex,
                inventory);
            var rows = BuildItemRows(available, inventory);
            var cartData = BuildCartViewData(inventory);
            var exchangeData = BuildExchangeViewData(inventory);
            var activeTab = exchangeData.IsUnlocked ? _activeTab : ResourceShopTab.Ingredients;

            return new ResourceShopViewData(
                activeTab,
                rows,
                _filterActive,
                _unavailableMissing,
                cartData,
                exchangeData);
        }

        /// <summary>
        /// Формирует список видимых строк каталога с учётом активного фильтра недостающих ингредиентов.
        /// </summary>
        private List<ResourceShopItemViewData> BuildItemRows(
            List<IngredientDefinition> available,
            InventorySection inventory)
        {
            var rows = new List<ResourceShopItemViewData>(available.Count);

            for (var index = 0; index < available.Count; index++)
            {
                var def = available[index];
                var highlighted = _highlightedMissingIds.Contains(def.Id);

                if (_filterActive && !highlighted)
                    continue;

                var cartQty = _cart.QuantityOf(def.Id);
                var canInc = _cart.CanIncrement(
                    def.Id,
                    _ingredientCatalog,
                    inventory,
                    _currentBiomeIndex,
                    _currentDayIndex);

                rows.Add(new ResourceShopItemViewData(
                    def.Id,
                    inventory.CountOf(def.Id),
                    def.CoinsCost,
                    def.LustCost,
                    cartQty,
                    canInc,
                    cartQty > 0,
                    highlighted));
            }

            return rows;
        }

        /// <summary>
        /// Формирует снимок итогов корзины и доступности кнопок очистки и оплаты.
        /// </summary>
        private ResourceShopCartViewData BuildCartViewData(InventorySection inventory)
        {
            _cart.ComputeTotals(_ingredientCatalog, out var totalCoins, out var totalLust, out _);
            var canPurchase = RecipeEconomyRules.TryValidateCartPurchase(
                _cart,
                _ingredientCatalog,
                inventory,
                _currentBiomeIndex,
                _currentDayIndex,
                _host.Coins,
                _host.Lust,
                out _,
                out _);

            return new ResourceShopCartViewData(totalCoins, totalLust, canPurchase, !_cart.IsEmpty);
        }

        /// <summary>
        /// Формирует снимок секции обмена валют для отображения.
        /// </summary>
        private ResourceShopExchangeViewData BuildExchangeViewData(InventorySection inventory)
        {
            var unlocked = inventory != null && inventory.IsCurrencyExchangeUnlocked;
            var rate = CurrencyExchangeRules.GetRate(_economyConfig, _exchangeDirection);
            var maxPortions = CurrencyExchangeRules.CalculateMaxPortions(
                _economyConfig,
                inventory,
                _exchangeDirection,
                _host.Coins,
                _host.Lust);

            if (_exchangePortions < 1)
                _exchangePortions = 1;

            if (maxPortions >= 1 && _exchangePortions > maxPortions)
                _exchangePortions = maxPortions;

            var canExchange = CurrencyExchangeRules.TryCalculateExchange(
                _economyConfig,
                inventory,
                _exchangeDirection,
                _exchangePortions,
                _host.Coins,
                _host.Lust,
                out _,
                out _);

            var giveTotal = rate.IsValid ? ClampLongToInt((long)rate.GiveAmount * _exchangePortions) : 0;
            var receiveTotal = rate.IsValid ? ClampLongToInt((long)rate.ReceiveAmount * _exchangePortions) : 0;
            var directionView = _exchangeDirection == CurrencyExchangeDirection.CoinsToLust
                ? CurrencyExchangeDirectionView.CoinsToLust
                : CurrencyExchangeDirectionView.LustToCoins;

            return new ResourceShopExchangeViewData(
                unlocked,
                directionView,
                rate.IsValid ? rate.GiveAmount : 0,
                rate.IsValid ? rate.ReceiveAmount : 0,
                _exchangePortions,
                giveTotal,
                receiveTotal,
                canIncrement: unlocked && maxPortions > _exchangePortions,
                canDecrement: unlocked && _exchangePortions > 1,
                canExchange: canExchange);
        }

        /// <summary>
        /// Читает подключённую секцию склада из хозяина игры.
        /// </summary>
        private InventorySection ReadInventory()
        {
            return _host.ReadSection<InventorySection, InventorySection>(section => section);
        }

        /// <summary>
        /// Обновляет открытое окно и уведомляет подписчиков об изменении склада, флагов или валют.
        /// </summary>
        private void NotifyEconomyChanged()
        {
            RefreshIfOpen();
            InventoryOrCurrenciesChanged?.Invoke();
        }

        /// <summary>
        /// Перерисовывает панель, если она открыта сейчас.
        /// </summary>
        private void RefreshIfOpen()
        {
            if (_isOpen && _view != null)
                _view.Bind(BuildViewData());
        }

        /// <summary>
        /// Завершает ожидание закрытия окна, если оно активно.
        /// </summary>
        private void CompleteCloseWaiter()
        {
            var waiter = _closeWaiter;
            _closeWaiter = null;
            waiter?.TrySetResult();
        }

        /// <summary>
        /// Обновляет открытую панель при внешнем изменении валют игрока.
        /// </summary>
        private void OnHostCurrenciesChanged(int coins, int lust)
        {
            if (!IsChangingBalance)
                RefreshIfOpen();
        }

        /// <summary>
        /// Переключает активную вкладку панели.
        /// </summary>
        private void OnTabSelected(ResourceShopTab tab)
        {
            if (tab == ResourceShopTab.Exchange && !ReadInventory().IsCurrencyExchangeUnlocked)
                return;

            _activeTab = tab;
            RefreshIfOpen();
        }

        /// <summary>
        /// Сбрасывает фильтр недостающих ингредиентов, показывая весь доступный каталог.
        /// </summary>
        private void OnResetFilterClicked()
        {
            _filterActive = false;
            RefreshIfOpen();
        }

        /// <summary>
        /// Увеличивает количество ингредиента в корзине на единицу.
        /// </summary>
        private void OnIncrementItemClicked(string ingredientId)
        {
            var inventory = ReadInventory();

            if (_cart.TryIncrement(ingredientId, _ingredientCatalog, inventory, _currentBiomeIndex, _currentDayIndex))
                RefreshIfOpen();
        }

        /// <summary>
        /// Уменьшает количество ингредиента в корзине на единицу.
        /// </summary>
        private void OnDecrementItemClicked(string ingredientId)
        {
            if (_cart.TryDecrement(ingredientId))
                RefreshIfOpen();
        }

        /// <summary>
        /// Очищает корзину покупок.
        /// </summary>
        private void OnClearCartClicked()
        {
            if (_cart.IsEmpty)
                return;

            _cart.Clear();
            RefreshIfOpen();
        }

        /// <summary>
        /// Обрабатывает нажатие кнопки оплаты корзины.
        /// </summary>
        private void OnPurchaseCartClicked()
        {
            TryPurchaseCart();
        }

        /// <summary>
        /// Меняет направление обмена валют и сбрасывает число порций к единице.
        /// </summary>
        private void OnExchangeDirectionSelected(CurrencyExchangeDirectionView direction)
        {
            _exchangeDirection = direction == CurrencyExchangeDirectionView.CoinsToLust
                ? CurrencyExchangeDirection.CoinsToLust
                : CurrencyExchangeDirection.LustToCoins;
            _exchangePortions = 1;
            RefreshIfOpen();
        }

        /// <summary>
        /// Увеличивает число порций обмена на единицу в допустимых пределах.
        /// </summary>
        private void OnIncrementExchangePortionsClicked()
        {
            var maxPortions = CurrencyExchangeRules.CalculateMaxPortions(
                _economyConfig,
                ReadInventory(),
                _exchangeDirection,
                _host.Coins,
                _host.Lust);

            if (_exchangePortions < maxPortions)
            {
                _exchangePortions++;
                RefreshIfOpen();
            }
        }

        /// <summary>
        /// Уменьшает число порций обмена на единицу до минимума 1.
        /// </summary>
        private void OnDecrementExchangePortionsClicked()
        {
            if (_exchangePortions > 1)
            {
                _exchangePortions--;
                RefreshIfOpen();
            }
        }

        /// <summary>
        /// Обрабатывает нажатие кнопки «Обменять».
        /// </summary>
        private void OnExchangeClicked()
        {
            TryPerformExchange();
        }

        /// <summary>
        /// Ограничивает неотрицательное значение типа <see cref="long"/> диапазоном <see cref="int"/>.
        /// </summary>
        private static int ClampLongToInt(long value)
        {
            if (value <= 0L)
                return 0;

            return value >= int.MaxValue ? int.MaxValue : (int)value;
        }
    }
}
