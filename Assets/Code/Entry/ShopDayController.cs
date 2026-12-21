using System;
using System.Threading;
using Game.Appearance;
using Game.Economy;
using Game.Host;
using Game.Ids;
using Game.Modifiers;
using Game.Player;
using Game.Shop;
using Game.ShopView;
using StarterKit.Localization;
using StarterKit.Tooltips;
using StarterKit.UI;
using UnityEngine;

namespace Game.Entry
{
    /// <summary>
    /// Контроллер кампании и рабочего дня магазина: ведёт новую игру, продолжение и откат контрольной точки,
    /// проверяет контент кампании до старта, координирует переходы по биомам и дням, записывает спокойные точки
    /// через <see cref="GameHost.ChangeTogether"/> и финал кампании (1Б), и безопасно обрывает день при выходе в меню.
    /// </summary>
    public sealed class ShopDayController : IDisposable
    {
        /// <summary>
        /// Хозяин игры.
        /// </summary>
        private readonly GameHost _host;

        /// <summary>
        /// Каталог идентификаторов для валидации контента.
        /// </summary>
        private readonly IdCatalog _idCatalog;

        /// <summary>
        /// Реестр гостей.
        /// </summary>
        private readonly GuestCatalog _guestCatalog;

        /// <summary>
        /// Корневой конфиг кампании.
        /// </summary>
        private readonly CampaignConfig _campaignConfig;

        /// <summary>
        /// Каталог ингредиентов экономики.
        /// </summary>
        private readonly IngredientCatalog _ingredientCatalog;

        /// <summary>
        /// Конфиг экономики (стартовый склад, курсы обмена, правило расхода при провале крафта).
        /// </summary>
        private readonly EconomyConfig _economyConfig;

        /// <summary>
        /// Каталог скинов и аутфитов Хорни в правилах.
        /// </summary>
        private readonly HorneyAppearanceCatalog _appearanceCatalog;

        /// <summary>
        /// Каталог внешнего вида биомов.
        /// </summary>
        private readonly BiomeLookCatalog _biomeLooks;

        /// <summary>
        /// Каталог внешности и имён гостей.
        /// </summary>
        private readonly GuestLookCatalog _guestLooks;

        /// <summary>
        /// Каталог внешности и подсказок товаров.
        /// </summary>
        private readonly ProductLookCatalog _productLooks;

        /// <summary>
        /// Каталог внешности и подсказок визуальных вариантов товаров.
        /// </summary>
        private readonly ProductVariantLookCatalog _variantLooks;

        /// <summary>
        /// Каталог внешности и подсказок ингредиентов.
        /// </summary>
        private readonly IngredientLookCatalog _ingredientLooks;

        /// <summary>
        /// Каталог внешнего вида и подсказок скинов Хорни.
        /// </summary>
        private readonly HorneySkinLookCatalog _horneySkinLooks;

        /// <summary>
        /// Каталог внешнего вида и подсказок аутфитов Хорни.
        /// </summary>
        private readonly HorneyOutfitLookCatalog _horneyOutfitLooks;

        /// <summary>
        /// Опциональное окно сообщения об ошибке.
        /// </summary>
        private readonly ErrorDialog _errorDialog;

        /// <summary>
        /// Ключ локализации ошибки повреждённого сохранения.
        /// </summary>
        private readonly string _errorSaveUnreadableKey;

        /// <summary>
        /// Ключ локализации ошибки конфигурации контента.
        /// </summary>
        private readonly string _errorContentInvalidKey;

        /// <summary>
        /// Ключ локализации ошибки очистки старых файлов сохранений при начале новой игры.
        /// </summary>
        private readonly string _errorSaveClearFailedKey;

        /// <summary>
        /// Асинхронная загрузка экрана рабочего дня.
        /// </summary>
        private readonly Func<CancellationToken, Awaitable<ShopDayView>> _loadView;

        /// <summary>
        /// Асинхронная выгрузка экрана рабочего дня.
        /// </summary>
        private readonly Func<Awaitable> _unloadView;

        /// <summary>
        /// Фабрика режима крафта для открытого экрана дня.
        /// </summary>
        private readonly Func<ShopDayView, ICraftMode> _craftModeFactory;

        /// <summary>
        /// Контроллер магазина ресурсов, корзины и обмена валют.
        /// </summary>
        private readonly ResourceShopController _resourceShopController;

        /// <summary>
        /// Контроллер гардероба и прокачки внешности Хорни (пусто при создании через совместимый конструктор без внешности).
        /// </summary>
        private readonly WardrobeController _wardrobeController;

        /// <summary>
        /// Включена ли проверка и работа подсистемы внешности Хорни.
        /// </summary>
        private readonly bool _appearanceEnabled;

        /// <summary>
        /// Единый реестр активных источников модификаторов параметров визита.
        /// </summary>
        private readonly VisitModifierRegistry _visitModifiers = new VisitModifierRegistry();

        /// <summary>
        /// Контроллер обслуживания одного гостя.
        /// </summary>
        private readonly ServiceController _serviceController;

        /// <summary>
        /// Помощник сборки и восстановления сессии дня.
        /// </summary>
        private readonly ShopCampaignDayPreparer _dayPreparer;

        /// <summary>
        /// Текущий открытый экран рабочего дня или пусто.
        /// </summary>
        private ShopDayView _view;

        /// <summary>
        /// Источник отмены активного рабочего дня.
        /// </summary>
        private CancellationTokenSource _dayCancellation;

        /// <summary>
        /// Освобождён ли контроллер.
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// Создаёт контроллер кампании со стандартным аддитивным загрузчиком сцены и заглушкой крафта.
        /// </summary>
        public ShopDayController(
            GameHost host,
            IdCatalog idCatalog,
            GuestCatalog guestCatalog,
            CampaignConfig campaignConfig,
            IngredientCatalog ingredientCatalog,
            EconomyConfig economyConfig,
            HorneyAppearanceCatalog appearanceCatalog,
            BiomeLookCatalog biomeLooks,
            GuestLookCatalog guestLooks,
            ProductLookCatalog productLooks,
            ProductVariantLookCatalog variantLooks,
            IngredientLookCatalog ingredientLooks,
            HorneySkinLookCatalog horneySkinLooks,
            HorneyOutfitLookCatalog horneyOutfitLooks,
            string shopDaySceneName,
            ErrorDialog errorDialog = null,
            string errorSaveUnreadableKey = null,
            string errorContentInvalidKey = null,
            string errorSaveClearFailedKey = null)
            : this(
                host,
                idCatalog,
                guestCatalog,
                campaignConfig,
                ingredientCatalog,
                economyConfig,
                appearanceCatalog,
                biomeLooks,
                guestLooks,
                productLooks,
                variantLooks,
                ingredientLooks,
                horneySkinLooks,
                horneyOutfitLooks,
                new ShopSceneLoader(shopDaySceneName),
                null,
                null,
                errorDialog,
                errorSaveUnreadableKey,
                errorContentInvalidKey,
                errorSaveClearFailedKey)
        {
        }

        /// <summary>
        /// Создаёт контроллер кампании без подсистемы внешности Хорни (совместимость со стендами узлов 03–04).
        /// </summary>
        public ShopDayController(
            GameHost host,
            IdCatalog idCatalog,
            GuestCatalog guestCatalog,
            CampaignConfig campaignConfig,
            IngredientCatalog ingredientCatalog,
            EconomyConfig economyConfig,
            BiomeLookCatalog biomeLooks,
            GuestLookCatalog guestLooks,
            ProductLookCatalog productLooks,
            ProductVariantLookCatalog variantLooks,
            IngredientLookCatalog ingredientLooks,
            Func<CancellationToken, Awaitable<ShopDayView>> loadView,
            Func<Awaitable> unloadView,
            Func<ShopDayView, ICraftMode> craftModeFactory,
            System.Random random = null,
            ErrorDialog errorDialog = null,
            string errorSaveUnreadableKey = null,
            string errorContentInvalidKey = null,
            string errorSaveClearFailedKey = null)
            : this(
                host,
                idCatalog,
                guestCatalog,
                campaignConfig,
                ingredientCatalog,
                economyConfig,
                appearanceCatalog: null,
                biomeLooks,
                guestLooks,
                productLooks,
                variantLooks,
                ingredientLooks,
                horneySkinLooks: null,
                horneyOutfitLooks: null,
                appearanceEnabled: false,
                loadView,
                unloadView,
                craftModeFactory,
                random,
                errorDialog,
                errorSaveUnreadableKey,
                errorContentInvalidKey,
                errorSaveClearFailedKey)
        {
        }

        /// <summary>
        /// Создаёт контроллер кампании с настраиваемыми загрузчиком экрана и фабрикой крафта (для автопроверок).
        /// </summary>
        public ShopDayController(
            GameHost host,
            IdCatalog idCatalog,
            GuestCatalog guestCatalog,
            CampaignConfig campaignConfig,
            IngredientCatalog ingredientCatalog,
            EconomyConfig economyConfig,
            HorneyAppearanceCatalog appearanceCatalog,
            BiomeLookCatalog biomeLooks,
            GuestLookCatalog guestLooks,
            ProductLookCatalog productLooks,
            ProductVariantLookCatalog variantLooks,
            IngredientLookCatalog ingredientLooks,
            HorneySkinLookCatalog horneySkinLooks,
            HorneyOutfitLookCatalog horneyOutfitLooks,
            Func<CancellationToken, Awaitable<ShopDayView>> loadView,
            Func<Awaitable> unloadView,
            Func<ShopDayView, ICraftMode> craftModeFactory,
            System.Random random = null,
            ErrorDialog errorDialog = null,
            string errorSaveUnreadableKey = null,
            string errorContentInvalidKey = null,
            string errorSaveClearFailedKey = null)
            : this(
                host,
                idCatalog,
                guestCatalog,
                campaignConfig,
                ingredientCatalog,
                economyConfig,
                appearanceCatalog,
                biomeLooks,
                guestLooks,
                productLooks,
                variantLooks,
                ingredientLooks,
                horneySkinLooks,
                horneyOutfitLooks,
                appearanceEnabled: true,
                loadView,
                unloadView,
                craftModeFactory,
                random,
                errorDialog,
                errorSaveUnreadableKey,
                errorContentInvalidKey,
                errorSaveClearFailedKey)
        {
        }

        /// <summary>
        /// Внутренний конструктор инициализации контроллера кампании и всех его подконтроллеров.
        /// </summary>
        private ShopDayController(
            GameHost host,
            IdCatalog idCatalog,
            GuestCatalog guestCatalog,
            CampaignConfig campaignConfig,
            IngredientCatalog ingredientCatalog,
            EconomyConfig economyConfig,
            HorneyAppearanceCatalog appearanceCatalog,
            BiomeLookCatalog biomeLooks,
            GuestLookCatalog guestLooks,
            ProductLookCatalog productLooks,
            ProductVariantLookCatalog variantLooks,
            IngredientLookCatalog ingredientLooks,
            HorneySkinLookCatalog horneySkinLooks,
            HorneyOutfitLookCatalog horneyOutfitLooks,
            bool appearanceEnabled,
            Func<CancellationToken, Awaitable<ShopDayView>> loadView,
            Func<Awaitable> unloadView,
            Func<ShopDayView, ICraftMode> craftModeFactory,
            System.Random random,
            ErrorDialog errorDialog,
            string errorSaveUnreadableKey,
            string errorContentInvalidKey,
            string errorSaveClearFailedKey)
        {
            _host = host != null ? host : throw new ArgumentNullException(nameof(host));
            _idCatalog = idCatalog;
            _guestCatalog = guestCatalog;
            _campaignConfig = campaignConfig;
            _ingredientCatalog = ingredientCatalog;
            _economyConfig = economyConfig;
            _appearanceCatalog = appearanceCatalog;
            _biomeLooks = biomeLooks;
            _guestLooks = guestLooks;
            _productLooks = productLooks;
            _variantLooks = variantLooks;
            _ingredientLooks = ingredientLooks;
            _horneySkinLooks = horneySkinLooks;
            _horneyOutfitLooks = horneyOutfitLooks;
            _appearanceEnabled = appearanceEnabled;
            _errorDialog = errorDialog;
            _errorSaveUnreadableKey = errorSaveUnreadableKey ?? string.Empty;
            _errorContentInvalidKey = errorContentInvalidKey ?? string.Empty;
            _errorSaveClearFailedKey = errorSaveClearFailedKey ?? string.Empty;
            _loadView = loadView != null ? loadView : throw new ArgumentNullException(nameof(loadView));
            _unloadView = unloadView != null ? unloadView : throw new ArgumentNullException(nameof(unloadView));
            var rng = random ?? new System.Random();
            _craftModeFactory = craftModeFactory ?? (view => new StubCraftMode(view, _economyConfig, rng));

            _visitModifiers.Register(new GuestSkinModifierSource(_guestCatalog));
            _visitModifiers.Register(new HorneyAppearanceModifierSource(_appearanceCatalog));
            _visitModifiers.Register(new GuestPreferenceModifierSource(_campaignConfig, _guestCatalog));

            _resourceShopController = new ResourceShopController(_host, _ingredientCatalog, _economyConfig);

            if (_appearanceEnabled)
            {
                _wardrobeController = new WardrobeController(_host, _appearanceCatalog);
                _resourceShopController.Opening += _wardrobeController.Close;
                _wardrobeController.Opening += _resourceShopController.Close;
                _wardrobeController.AppearanceChanged += OnHorneyAppearanceChanged;
            }

            _serviceController = new ServiceController(
                _host,
                _ingredientCatalog,
                _economyConfig,
                _ingredientLooks,
                _resourceShopController,
                rng,
                _visitModifiers,
                _wardrobeController);
            _dayPreparer = new ShopCampaignDayPreparer(_host, _campaignConfig, _guestCatalog, rng);

            _host.NewGameRequested += OnNewGameRequested;
            _host.ContinueRequested += OnContinueRequested;
            _host.RollbackRequested += OnRollbackRequested;
            _host.ExitRequested += OnExitRequested;
            _host.PauseChanged += OnPauseChanged;
            _host.CurrenciesChanged += OnCurrenciesChanged;
        }

        /// <summary>
        /// Вспомогательный конструктор, связывающий делегаты с одним экземпляром <see cref="ShopSceneLoader"/>.
        /// </summary>
        private ShopDayController(
            GameHost host,
            IdCatalog idCatalog,
            GuestCatalog guestCatalog,
            CampaignConfig campaignConfig,
            IngredientCatalog ingredientCatalog,
            EconomyConfig economyConfig,
            HorneyAppearanceCatalog appearanceCatalog,
            BiomeLookCatalog biomeLooks,
            GuestLookCatalog guestLooks,
            ProductLookCatalog productLooks,
            ProductVariantLookCatalog variantLooks,
            IngredientLookCatalog ingredientLooks,
            HorneySkinLookCatalog horneySkinLooks,
            HorneyOutfitLookCatalog horneyOutfitLooks,
            ShopSceneLoader sceneLoader,
            Func<ShopDayView, ICraftMode> craftModeFactory,
            System.Random random,
            ErrorDialog errorDialog,
            string errorSaveUnreadableKey,
            string errorContentInvalidKey,
            string errorSaveClearFailedKey)
            : this(
                host,
                idCatalog,
                guestCatalog,
                campaignConfig,
                ingredientCatalog,
                economyConfig,
                appearanceCatalog,
                biomeLooks,
                guestLooks,
                productLooks,
                variantLooks,
                ingredientLooks,
                horneySkinLooks,
                horneyOutfitLooks,
                sceneLoader.LoadAsync,
                sceneLoader.UnloadAsync,
                craftModeFactory,
                random,
                errorDialog,
                errorSaveUnreadableKey,
                errorContentInvalidKey,
                errorSaveClearFailedKey)
        {
        }

        /// <summary>
        /// Контроллер магазина ресурсов, обмена валют и программного API экономики.
        /// </summary>
        public ResourceShopController ResourceShop => _resourceShopController;

        /// <summary>
        /// Контроллер гардероба Хорни и программного API открытия/выдачи скинов и аутфитов.
        /// </summary>
        public WardrobeController Wardrobe => _wardrobeController;

        /// <summary>
        /// Реестр источников модификаторов параметров визита (точка подключения внешности, статусов, сюжета и стендов).
        /// </summary>
        public VisitModifierRegistry VisitModifiers => _visitModifiers;

        /// <summary>
        /// Отменяет активный день и снимает все подписки с хозяина и экрана.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            CancelDay();
            _host.NewGameRequested -= OnNewGameRequested;
            _host.ContinueRequested -= OnContinueRequested;
            _host.RollbackRequested -= OnRollbackRequested;
            _host.ExitRequested -= OnExitRequested;
            _host.PauseChanged -= OnPauseChanged;
            _host.CurrenciesChanged -= OnCurrenciesChanged;
            ReleaseView();

            if (_wardrobeController != null)
            {
                _resourceShopController.Opening -= _wardrobeController.Close;
                _wardrobeController.Opening -= _resourceShopController.Close;
                _wardrobeController.AppearanceChanged -= OnHorneyAppearanceChanged;
                _wardrobeController.Dispose();
            }

            _resourceShopController.Dispose();
        }

        /// <summary>
        /// Обрабатывает запрос новой игры от хозяина.
        /// </summary>
        private void OnNewGameRequested()
        {
            StartNewGameFlowAsync();
        }

        /// <summary>
        /// Обрабатывает запрос продолжения сохранённой игры от хозяина.
        /// </summary>
        private void OnContinueRequested()
        {
            ContinueFlowAsync();
        }

        /// <summary>
        /// Обрабатывает завершённый откат к контрольной точке от хозяина.
        /// </summary>
        private void OnRollbackRequested()
        {
            RollbackFlowAsync();
        }

        /// <summary>
        /// Обрабатывает запрос выхода в главное меню от хозяина.
        /// </summary>
        private void OnExitRequested()
        {
            ExitToMenuFlowAsync();
        }

        /// <summary>
        /// Блокирует или возвращает ввод экрана магазина при изменении паузы.
        /// </summary>
        private void OnPauseChanged(bool paused)
        {
            _view?.SetInputBlocked(paused);
        }

        /// <summary>
        /// Синхронизирует отображение валют в HUD при обновлении состояния игрока.
        /// </summary>
        private void OnCurrenciesChanged(int coins, int lust)
        {
            _view?.SetCurrencies(coins, lust);
        }

        /// <summary>
        /// Обновляет спрайт Хорни на экране магазина и переменные внешности в Naninovel при переодевании.
        /// </summary>
        private void OnHorneyAppearanceChanged(string skinId, string outfitId)
        {
            _view?.SetHorneyAppearance(skinId, outfitId);
            AppearanceSceneVariablesSync.WriteAppearance(_host, _campaignConfig, skinId, outfitId);
        }

        /// <summary>
        /// Проверяет контент до очистки диска, сбрасывает старые сохранения, загружает сцену и стартует кампанию.
        /// </summary>
        private async void StartNewGameFlowAsync()
        {
            var cancellationToken = BeginFlowCancellation();

            try
            {
                await _host.WaitSaveIdleAsync();

                if (_disposed || cancellationToken.IsCancellationRequested)
                    return;

                if (!ValidateCampaignOrShowError())
                {
                    await AbortTransitionToMenuAsync();
                    return;
                }

                var prepared = await _host.PrepareNewGameAsync();

                if (_disposed || cancellationToken.IsCancellationRequested)
                    return;

                if (!prepared)
                {
                    Debug.LogError("Старт новой игры отменён: не удалось очистить старые файлы сохранений.");
                    ShowError(_errorSaveClearFailedKey);
                    await AbortTransitionToMenuAsync();
                    return;
                }

                if (!await EnsureViewLoadedAsync(cancellationToken))
                {
                    if (!_disposed)
                        await AbortTransitionToMenuAsync();

                    return;
                }

                if (_disposed || cancellationToken.IsCancellationRequested)
                    return;

                _host.EnterShopDay();
                await RunCampaignLoopAsync(startFromRestored: false, cancellationToken);
            }
            catch (Exception exception)
            {
                await HandleFlowExceptionAsync(exception);
            }
        }

        /// <summary>
        /// Читает и проверяет автосохранение до изменения памяти, валидирует кампанию и продолжает день.
        /// </summary>
        private async void ContinueFlowAsync()
        {
            var cancellationToken = BeginFlowCancellation();

            try
            {
                await _host.WaitSaveIdleAsync();

                if (_disposed || cancellationToken.IsCancellationRequested)
                    return;

                var read = await _host.TryLoadAutosaveAsync();

                if (_disposed || cancellationToken.IsCancellationRequested)
                    return;

                if (read.Result != PlayerStateReadResult.Ok)
                {
                    Debug.LogError($"Продолжение игры невозможно ({read.Result}: {read.Reason}).");

                    if (read.Result == PlayerStateReadResult.Unreadable)
                        ShowError(_errorSaveUnreadableKey);

                    await AbortTransitionToMenuAsync();
                    return;
                }

                if (!ValidateCampaignOrShowError())
                {
                    await AbortTransitionToMenuAsync();
                    return;
                }

                await _host.ApplyLoadedSnapshotAsync(read.Snapshot);

                if (_disposed || cancellationToken.IsCancellationRequested)
                    return;

                if (!await EnsureViewLoadedAsync(cancellationToken))
                {
                    if (!_disposed)
                        await AbortTransitionToMenuAsync();

                    return;
                }

                if (_disposed || cancellationToken.IsCancellationRequested)
                    return;

                _host.EnterShopDay();
                await RunCampaignLoopAsync(startFromRestored: true, cancellationToken);
            }
            catch (Exception exception)
            {
                await HandleFlowExceptionAsync(exception);
            }
        }

        /// <summary>
        /// Перезапускает экран и цикл дня из состояния, восстановленного откатом контрольной точки.
        /// </summary>
        private async void RollbackFlowAsync()
        {
            var cancellationToken = BeginFlowCancellation();
            _wardrobeController?.Close();
            _resourceShopController.Close();
            TooltipController.HideAll();

            try
            {
                if (_disposed || cancellationToken.IsCancellationRequested)
                    return;

                if (!ValidateCampaignOrShowError())
                {
                    await AbortTransitionToMenuAsync();
                    return;
                }

                if (!await EnsureViewLoadedAsync(cancellationToken))
                {
                    if (!_disposed)
                        await AbortTransitionToMenuAsync();

                    return;
                }

                if (_disposed || cancellationToken.IsCancellationRequested)
                    return;

                _host.EnterShopDay();
                await RunCampaignLoopAsync(startFromRestored: true, cancellationToken);
            }
            catch (Exception exception)
            {
                await HandleFlowExceptionAsync(exception);
            }
        }

        /// <summary>
        /// Ведёт линейный цикл кампании по биомам и дням с тремя спокойными точками автосохранения.
        /// </summary>
        private async Awaitable RunCampaignLoopAsync(bool startFromRestored, CancellationToken cancellationToken)
        {
            var craftMode = _craftModeFactory(_view);
            var restoring = startFromRestored;
            var biomeIndex = 0;
            var dayIndex = 0;
            var clearRetriesOnStart = false;

            while (!cancellationToken.IsCancellationRequested)
            {
                var context = restoring
                    ? await _dayPreparer.RestoreDayAsync()
                    : await _dayPreparer.StartFreshDayAsync(biomeIndex, dayIndex, clearRetriesOnStart);

                restoring = false;
                clearRetriesOnStart = false;
                biomeIndex = context.BiomeIndex;
                dayIndex = context.DayIndex;

                if (cancellationToken.IsCancellationRequested)
                    return;

                var daySession = context.Session;
                _wardrobeController?.NormalizeOnDayStart();
                SyncDayHud(context);
                SyncHorneyAppearanceAndResetFlags();

                if (daySession.Phase == ShopDayPhase.MorningBriefing)
                {
                    if (!await RunMorningBriefingAsync(daySession, context.DayConfig, cancellationToken))
                        return;

                    _host.ChangeSection<ProgressionSection>(section => section.MarkMorningCompleted());
                }

                if (!await RunDayVisitsAsync(context, craftMode, cancellationToken))
                    return;

                if (cancellationToken.IsCancellationRequested || daySession.Phase != ShopDayPhase.DayEnd)
                    return;

                _view.ClearGuest();
                _view.HideMood();
                _view.HideTimer();
                AppearanceSceneVariablesSync.ResetPreferenceFlags(_host, _campaignConfig);

                var mode = ResolveDayEndMode(biomeIndex, dayIndex);
                var advanceRequested = await WaitDayEndChoiceAsync(mode, cancellationToken);

                if (cancellationToken.IsCancellationRequested)
                    return;

                if (!advanceRequested || mode == DayEndMode.CampaignComplete)
                {
                    _host.ExitToMenu();
                    return;
                }

                if (mode == DayEndMode.NextDay)
                {
                    dayIndex++;
                }
                else
                {
                    biomeIndex++;
                    dayIndex = 0;
                    clearRetriesOnStart = true;
                }
            }
        }

        /// <summary>
        /// Проводит цикл вызова и обслуживания оставшихся гостей дня со спокойной точкой 3 после каждого гостя.
        /// </summary>
        private async Awaitable<bool> RunDayVisitsAsync(
            ShopCampaignDayPreparer.PreparedDayContext context,
            ICraftMode craftMode,
            CancellationToken cancellationToken)
        {
            var daySession = context.Session;

            while (daySession.Phase == ShopDayPhase.FreeTime && !cancellationToken.IsCancellationRequested)
            {
                _view.ClearGuest();
                _view.HideMood();
                _view.HideTimer();
                AppearanceSceneVariablesSync.ResetPreferenceFlags(_host, _campaignConfig);

                if (!await WaitNextGuestAsync(context.BiomeIndex, context.DayIndex, cancellationToken))
                    return false;

                if (!daySession.TryStartNextVisit(out var visit))
                    break;

                _view.SetGuestCounter(daySession.CurrentVisitIndex + 1, daySession.TotalVisits);
                var outcome = await _serviceController.RunVisitAsync(
                    visit,
                    _campaignConfig,
                    context.Biome,
                    context.BiomeIndex,
                    context.DayConfig.DayId,
                    context.DayIndex,
                    _view,
                    craftMode,
                    cancellationToken);

                if (outcome == null || cancellationToken.IsCancellationRequested)
                    return false;

                var isFinalCampaignComplete = context.IsFinalCampaignDay && !daySession.HasNextVisit;
                CommitVisitOutcome(context, visit, outcome, writeAutosave: !isFinalCampaignComplete);
                daySession.CompleteVisit();

                if (isFinalCampaignComplete)
                {
                    var restored = await _host.RestoreFinalDayStartToAutosaveAsync();

                    if (!restored && !cancellationToken.IsCancellationRequested)
                        _host.WriteCalmPoint();
                }
            }

            return true;
        }

        /// <summary>
        /// Атомарно применяет валюты, безопасное списание потраченных ингредиентов (Inv-5),
        /// статистику дня, сдвиг очереди и возможный перенос заскриптованного визита.
        /// </summary>
        private void CommitVisitOutcome(
            ShopCampaignDayPreparer.PreparedDayContext context,
            PlannedVisit visit,
            ServiceOutcome outcome,
            bool writeAutosave)
        {
            _host.ChangeTogether(
                () =>
                {
                    _host.ApplyCurrenciesDelta(outcome.CoinsDelta, outcome.LustDelta);

                    if (outcome.ConsumedIngredients != null && outcome.ConsumedIngredients.Count > 0)
                    {
                        _host.ChangeSection<InventorySection>(inventory =>
                        {
                            for (var index = 0; index < outcome.ConsumedIngredients.Count; index++)
                            {
                                var consumed = outcome.ConsumedIngredients[index];

                                if (consumed != null && consumed.Amount > 0)
                                    inventory.TakeUpTo(consumed.IngredientId, consumed.Amount);
                            }
                        });
                    }

                    _host.ChangeSection<ProgressionSection>(section => section.RecordVisitCompleted(
                        outcome,
                        visit,
                        context.Biome.BiomeId,
                        context.DayIndex,
                        context.Biome.Days.Count));
                },
                writeAutosave);
        }

        /// <summary>
        /// Обновляет верхний HUD экрана дня: биом, номер дня, валюты, счётчик гостей и очищает окно гостя.
        /// </summary>
        private void SyncDayHud(ShopCampaignDayPreparer.PreparedDayContext context)
        {
            _view.SetBiomeAndDay(context.Biome.BiomeId, context.DayIndex + 1, context.Biome.Days.Count);
            _view.SetCurrencies(_host.Coins, _host.Lust);
            _view.SetGuestCounter(context.Session.CurrentVisitIndex + 1, context.Session.TotalVisits);
            _view.ClearGuest();
            _view.HideMood();
        }

        /// <summary>
        /// Обновляет отображение Хорни и пробрасывает актуальные переменные внешности в Naninovel со сбросом флагов предпочтений.
        /// </summary>
        private void SyncHorneyAppearanceAndResetFlags()
        {
            if (_wardrobeController == null)
            {
                AppearanceSceneVariablesSync.ResetPreferenceFlags(_host, _campaignConfig);
                return;
            }

            var skinId = _wardrobeController.EquippedSkinId;
            var outfitId = _wardrobeController.EquippedOutfitId;
            _view?.SetHorneyAppearance(skinId, outfitId);
            AppearanceSceneVariablesSync.WriteAppearance(_host, _campaignConfig, skinId, outfitId);
            AppearanceSceneVariablesSync.ResetPreferenceFlags(_host, _campaignConfig);
        }

        /// <summary>
        /// Определяет режим экрана итогов дня по текущим индексам биома и дня в кампании.
        /// </summary>
        private DayEndMode ResolveDayEndMode(int biomeIndex, int dayIndex)
        {
            var biome = _campaignConfig.Biomes[biomeIndex];

            if (dayIndex + 1 < biome.Days.Count)
                return DayEndMode.NextDay;

            return biomeIndex + 1 < _campaignConfig.Biomes.Count
                ? DayEndMode.NextBiome
                : DayEndMode.CampaignComplete;
        }

        /// <summary>
        /// Проводит утренний инструктаж Делайлы (сцену новеллы или панель-заглушку утра).
        /// </summary>
        private async Awaitable<bool> RunMorningBriefingAsync(
            ShopDaySession daySession,
            ShopDayConfig dayConfig,
            CancellationToken cancellationToken)
        {
            if (!string.IsNullOrWhiteSpace(dayConfig.MorningScene))
            {
                _view.HidePanels();

                if (!await _host.PlayScene(dayConfig.MorningScene) || cancellationToken.IsCancellationRequested)
                    return false;

                daySession.CompleteMorningBriefing();
                return true;
            }

            var view = _view;
            var completion = new AwaitableCompletionSource<bool>();

            void OnContinue() => completion.TrySetResult(true);

            view.MorningContinueClicked += OnContinue;
            view.ShowMorningStub();

            try
            {
                using (cancellationToken.Register(() => completion.TrySetResult(false)))
                {
                    var completed = await completion.Awaitable;

                    if (!completed || cancellationToken.IsCancellationRequested)
                        return false;

                    daySession.CompleteMorningBriefing();
                    return true;
                }
            }
            finally
            {
                view.MorningContinueClicked -= OnContinue;
            }
        }

        /// <summary>
        /// Показывает панель свободного времени (пустой магазин с доступом к магазину ресурсов)
        /// и ждёт нажатия «Следующий» или отмены дня.
        /// </summary>
        private async Awaitable<bool> WaitNextGuestAsync(
            int biomeIndex,
            int dayIndex,
            CancellationToken cancellationToken)
        {
            var view = _view;
            var completion = new AwaitableCompletionSource<bool>();

            void OnNext()
            {
                _resourceShopController.Close();
                _wardrobeController?.Close();
                completion.TrySetResult(true);
            }

            void OnResourceShop()
            {
                _wardrobeController?.Close();
                _resourceShopController.Open(biomeIndex, dayIndex);
            }

            void OnWardrobe()
            {
                _resourceShopController.Close();
                _wardrobeController?.Open(biomeIndex, dayIndex);
            }

            view.NextGuestClicked += OnNext;
            view.ResourceShopClicked += OnResourceShop;
            view.WardrobeClicked += OnWardrobe;
            view.SetResourceShopAvailable(true);
            view.SetWardrobeAvailable(_wardrobeController != null);
            view.ShowFreeTime();

            try
            {
                using (cancellationToken.Register(() => completion.TrySetResult(false)))
                {
                    var completed = await completion.Awaitable;
                    return completed && !cancellationToken.IsCancellationRequested;
                }
            }
            finally
            {
                _wardrobeController?.Close();
                _resourceShopController.Close();
                view.SetWardrobeAvailable(false);
                view.SetResourceShopAvailable(false);
                view.NextGuestClicked -= OnNext;
                view.ResourceShopClicked -= OnResourceShop;
                view.WardrobeClicked -= OnWardrobe;
            }
        }

        /// <summary>
        /// Показывает экран итогов дня по статистике из <see cref="ProgressionSection"/>
        /// и возвращает истину при переходе вперёд или ложь при выходе в меню.
        /// </summary>
        private async Awaitable<bool> WaitDayEndChoiceAsync(
            DayEndMode mode,
            CancellationToken cancellationToken)
        {
            var view = _view;
            var completion = new AwaitableCompletionSource<bool>();

            void OnContinueNext() => completion.TrySetResult(true);
            void OnExit() => completion.TrySetResult(false);

            var summary = _host.ReadSection<ProgressionSection, DaySummaryViewData>(section => new DaySummaryViewData(
                section.ServedCount,
                section.RefusedCount,
                section.FailedCount,
                section.TotalCoinsDelta,
                section.TotalLustDelta,
                mode));

            view.ContinueNextDayClicked += OnContinueNext;
            view.ExitToMenuClicked += OnExit;
            view.ShowDayEnd(summary);

            try
            {
                using (cancellationToken.Register(() => completion.TrySetResult(false)))
                {
                    return await completion.Awaitable;
                }
            }
            finally
            {
                view.ContinueNextDayClicked -= OnContinueNext;
                view.ExitToMenuClicked -= OnExit;
            }
        }

        /// <summary>
        /// Немедленно отменяет активный день, освобождает экран, выгружает сцену и завершает возврат в меню.
        /// </summary>
        private async void ExitToMenuFlowAsync()
        {
            CancelDay();
            TooltipController.HideAll();
            ReleaseView();

            try
            {
                await _unloadView();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }

            try
            {
                await _host.CompleteExitToMenuAsync();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        /// <summary>
        /// Проверяет контент кампании, экономики и каталоги вида; при ошибках выводит полный отчёт и показывает окно ошибки.
        /// </summary>
        private bool ValidateCampaignOrShowError()
        {
            var problems = _appearanceEnabled
                ? ShopContentLookValidator.ValidateCampaign(
                    _idCatalog,
                    _guestCatalog,
                    _campaignConfig,
                    _ingredientCatalog,
                    _economyConfig,
                    _appearanceCatalog,
                    _biomeLooks,
                    _guestLooks,
                    _productLooks,
                    _variantLooks,
                    _ingredientLooks,
                    _horneySkinLooks,
                    _horneyOutfitLooks)
                : ShopContentLookValidator.ValidateCampaign(
                    _idCatalog,
                    _guestCatalog,
                    _campaignConfig,
                    _ingredientCatalog,
                    _economyConfig,
                    _biomeLooks,
                    _guestLooks,
                    _productLooks,
                    _variantLooks,
                    _ingredientLooks);

            if (problems.Count == 0)
                return true;

            Debug.LogError(ShopContentLookValidator.FormatReport(problems));
            ShowError(_errorContentInvalidKey);
            return false;
        }

        /// <summary>
        /// Загружает и подготавливает экран дня, если он ещё не открыт.
        /// </summary>
        private async Awaitable<bool> EnsureViewLoadedAsync(CancellationToken cancellationToken)
        {
            if (_view != null)
            {
                _view.Prepare(
                    _biomeLooks,
                    _guestLooks,
                    _productLooks,
                    _variantLooks,
                    _ingredientLooks,
                    _horneySkinLooks,
                    _horneyOutfitLooks);
                _resourceShopController.AttachView(_view.ResourceShopPanel);
                _wardrobeController?.AttachView(_view.WardrobePanel);
                _view.SetInputBlocked(false);
                return !cancellationToken.IsCancellationRequested;
            }

            var view = await _loadView(cancellationToken);

            if (view == null || cancellationToken.IsCancellationRequested)
                return false;

            _view = view;
            _view.Prepare(
                _biomeLooks,
                _guestLooks,
                _productLooks,
                _variantLooks,
                _ingredientLooks,
                _horneySkinLooks,
                _horneyOutfitLooks);
            _resourceShopController.AttachView(_view.ResourceShopPanel);
            _wardrobeController?.AttachView(_view.WardrobePanel);
            _view.SetInputBlocked(false);
            return true;
        }

        /// <summary>
        /// Показывает переведённое сообщение об ошибке в <see cref="ErrorDialog"/>, если окно подключено.
        /// </summary>
        private void ShowError(string localizationKey)
        {
            if (!_disposed && _errorDialog != null)
                _errorDialog.Show(TextDictionary.TranslateOrKey(localizationKey));
        }

        /// <summary>
        /// Логирует необработанное исключение потока дня и безопасно возвращает игру в меню с выгрузкой сцены.
        /// </summary>
        private async Awaitable HandleFlowExceptionAsync(Exception exception)
        {
            Debug.LogException(exception);

            if (_disposed)
                return;

            if (_host.Stage == GameStage.Transition)
                await AbortTransitionToMenuAsync();
            else if (_host.Stage == GameStage.ShopDay)
                _host.ExitToMenu();
        }

        /// <summary>
        /// Освобождает и выгружает экран дня (если успел загрузиться) и отменяет незавершённый переход в меню.
        /// </summary>
        private async Awaitable AbortTransitionToMenuAsync()
        {
            TooltipController.HideAll();
            ReleaseView();

            try
            {
                await _unloadView();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }

            if (!_disposed && _host.Stage == GameStage.Transition)
                _host.AbortToMenu();
        }

        /// <summary>
        /// Отменяет прошлый цикл дня и создаёт новый токен отмены для следующего потока.
        /// </summary>
        private CancellationToken BeginFlowCancellation()
        {
            CancelDay();
            _dayCancellation = new CancellationTokenSource();
            return _dayCancellation.Token;
        }

        /// <summary>
        /// Отменяет и освобождает токен отмены текущего дня.
        /// </summary>
        private void CancelDay()
        {
            if (_dayCancellation == null)
                return;

            var cancellation = _dayCancellation;
            _dayCancellation = null;
            cancellation.Cancel();
            cancellation.Dispose();
        }

        /// <summary>
        /// Отписывает экран дня и сбрасывает ссылку на него.
        /// </summary>
        private void ReleaseView()
        {
            _wardrobeController?.DetachView();
            _resourceShopController.DetachView();

            if (_view == null)
                return;

            var view = _view;
            _view = null;
            view.DisposeView();
        }
    }
}
