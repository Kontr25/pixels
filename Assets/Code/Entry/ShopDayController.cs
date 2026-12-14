using System;
using System.Threading;
using Game.Host;
using Game.Ids;
using Game.Player;
using Game.Shop;
using Game.ShopView;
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
        /// Создаёт контроллер кампании со стандартным аддитивным загрузчиком сцены и заглушкой крафта.
        /// </summary>
        public ShopDayController(
            GameHost host,
            IdCatalog idCatalog,
            GuestCatalog guestCatalog,
            CampaignConfig campaignConfig,
            BiomeLookCatalog biomeLooks,
            GuestLookCatalog guestLooks,
            ProductLookCatalog productLooks,
            string shopDaySceneName,
            ErrorDialog errorDialog = null,
            string errorSaveUnreadableKey = null,
            string errorContentInvalidKey = null)
            : this(
                host,
                idCatalog,
                guestCatalog,
                campaignConfig,
                biomeLooks,
                guestLooks,
                productLooks,
                new ShopSceneLoader(shopDaySceneName),
                null,
                null,
                errorDialog,
                errorSaveUnreadableKey,
                errorContentInvalidKey)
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
            BiomeLookCatalog biomeLooks,
            GuestLookCatalog guestLooks,
            ProductLookCatalog productLooks,
            Func<CancellationToken, Awaitable<ShopDayView>> loadView,
            Func<Awaitable> unloadView,
            Func<ShopDayView, ICraftMode> craftModeFactory,
            System.Random random = null,
            ErrorDialog errorDialog = null,
            string errorSaveUnreadableKey = null,
            string errorContentInvalidKey = null)
        {
            _host = host != null ? host : throw new ArgumentNullException(nameof(host));
            _idCatalog = idCatalog;
            _guestCatalog = guestCatalog;
            _campaignConfig = campaignConfig;
            _biomeLooks = biomeLooks;
            _guestLooks = guestLooks;
            _productLooks = productLooks;
            _errorDialog = errorDialog;
            _errorSaveUnreadableKey = errorSaveUnreadableKey ?? string.Empty;
            _errorContentInvalidKey = errorContentInvalidKey ?? string.Empty;
            _loadView = loadView != null ? loadView : throw new ArgumentNullException(nameof(loadView));
            _unloadView = unloadView != null ? unloadView : throw new ArgumentNullException(nameof(unloadView));
            _craftModeFactory = craftModeFactory ?? (view => new StubCraftMode(view));

            var rng = random ?? new System.Random();
            _serviceController = new ServiceController(_host, rng);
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
            BiomeLookCatalog biomeLooks,
            GuestLookCatalog guestLooks,
            ProductLookCatalog productLooks,
            ShopSceneLoader sceneLoader,
            Func<ShopDayView, ICraftMode> craftModeFactory,
            System.Random random,
            ErrorDialog errorDialog,
            string errorSaveUnreadableKey,
            string errorContentInvalidKey)
            : this(
                host,
                idCatalog,
                guestCatalog,
                campaignConfig,
                biomeLooks,
                guestLooks,
                productLooks,
                sceneLoader.LoadAsync,
                sceneLoader.UnloadAsync,
                craftModeFactory,
                random,
                errorDialog,
                errorSaveUnreadableKey,
                errorContentInvalidKey)
        {
        }

        /// <summary>
        /// Отменяет активный день и снимает все подписки с хозяина и экрана.
        /// </summary>
        public void Dispose()
        {
            CancelDay();
            _host.NewGameRequested -= OnNewGameRequested;
            _host.ContinueRequested -= OnContinueRequested;
            _host.RollbackRequested -= OnRollbackRequested;
            _host.ExitRequested -= OnExitRequested;
            _host.PauseChanged -= OnPauseChanged;
            _host.CurrenciesChanged -= OnCurrenciesChanged;
            ReleaseView();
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
        /// Проверяет контент до очистки диска, сбрасывает старые сохранения, загружает сцену и стартует кампанию.
        /// </summary>
        private async void StartNewGameFlowAsync()
        {
            var cancellationToken = BeginFlowCancellation();

            try
            {
                await _host.WaitSaveIdleAsync();

                if (!ValidateCampaignOrShowError())
                {
                    _host.AbortToMenu();
                    return;
                }

                await _host.PrepareNewGameAsync();

                if (!await EnsureViewLoadedAsync(cancellationToken))
                {
                    _host.AbortToMenu();
                    return;
                }

                _host.EnterShopDay();
                await RunCampaignLoopAsync(startFromRestored: false, cancellationToken);
            }
            catch (Exception exception)
            {
                HandleFlowException(exception);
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
                var read = await _host.TryLoadAutosaveAsync();

                if (read.Result != PlayerStateReadResult.Ok)
                {
                    Debug.LogError($"Продолжение игры невозможно ({read.Result}: {read.Reason}).");

                    if (read.Result == PlayerStateReadResult.Unreadable)
                        ShowError(_errorSaveUnreadableKey);

                    _host.AbortToMenu();
                    return;
                }

                if (!ValidateCampaignOrShowError())
                {
                    _host.AbortToMenu();
                    return;
                }

                await _host.ApplyLoadedSnapshotAsync(read.Snapshot);

                if (!await EnsureViewLoadedAsync(cancellationToken))
                {
                    _host.AbortToMenu();
                    return;
                }

                _host.EnterShopDay();
                await RunCampaignLoopAsync(startFromRestored: true, cancellationToken);
            }
            catch (Exception exception)
            {
                HandleFlowException(exception);
            }
        }

        /// <summary>
        /// Перезапускает экран и цикл дня из состояния, восстановленного откатом контрольной точки.
        /// </summary>
        private async void RollbackFlowAsync()
        {
            var cancellationToken = BeginFlowCancellation();
            TooltipController.HideAll();

            try
            {
                if (!ValidateCampaignOrShowError())
                {
                    ReleaseView();
                    await _unloadView();
                    _host.AbortToMenu();
                    return;
                }

                if (!await EnsureViewLoadedAsync(cancellationToken))
                {
                    _host.AbortToMenu();
                    return;
                }

                _host.EnterShopDay();
                await RunCampaignLoopAsync(startFromRestored: true, cancellationToken);
            }
            catch (Exception exception)
            {
                HandleFlowException(exception);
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
                SyncDayHud(context);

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

                var mode = ResolveDayEndMode(biomeIndex, dayIndex);
                var advanceRequested = await WaitDayEndChoiceAsync(daySession, mode, cancellationToken);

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

                if (!await WaitNextGuestAsync(cancellationToken))
                    return false;

                if (!daySession.TryStartNextVisit(out var visit))
                    break;

                _view.SetGuestCounter(daySession.CurrentVisitIndex + 1, daySession.TotalVisits);
                var outcome = await _serviceController.RunVisitAsync(
                    visit,
                    _campaignConfig,
                    _view,
                    craftMode,
                    cancellationToken);

                if (outcome == null || cancellationToken.IsCancellationRequested)
                    return false;

                var isFinalCampaignComplete = context.IsFinalCampaignDay && !daySession.HasNextVisit;
                CommitVisitOutcome(context, visit, outcome, writeAutosave: !isFinalCampaignComplete);
                daySession.CompleteVisit(outcome);

                if (isFinalCampaignComplete)
                    await _host.RestoreFinalDayStartToAutosaveAsync();
            }

            return true;
        }

        /// <summary>
        /// Атомарно применяет валюты, статистику дня, сдвиг очереди и возможный перенос заскриптованного визита.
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

            var completion = new AwaitableCompletionSource<bool>();

            void OnContinue() => completion.TrySetResult(true);

            _view.MorningContinueClicked += OnContinue;
            _view.ShowMorningStub();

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
                _view.MorningContinueClicked -= OnContinue;
            }
        }

        /// <summary>
        /// Показывает панель свободного времени и ждёт нажатия «Следующий» или отмены дня.
        /// </summary>
        private async Awaitable<bool> WaitNextGuestAsync(CancellationToken cancellationToken)
        {
            var completion = new AwaitableCompletionSource<bool>();

            void OnNext() => completion.TrySetResult(true);

            _view.NextGuestClicked += OnNext;
            _view.ShowFreeTime();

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
                _view.NextGuestClicked -= OnNext;
            }
        }

        /// <summary>
        /// Показывает экран итогов дня и возвращает истину при переходе вперёд или ложь при выходе в меню.
        /// </summary>
        private async Awaitable<bool> WaitDayEndChoiceAsync(
            ShopDaySession daySession,
            DayEndMode mode,
            CancellationToken cancellationToken)
        {
            var completion = new AwaitableCompletionSource<bool>();

            void OnContinueNext() => completion.TrySetResult(true);
            void OnExit() => completion.TrySetResult(false);

            var summary = new DaySummaryViewData(
                daySession.ServedCount,
                daySession.RefusedCount,
                daySession.FailedCount,
                daySession.TotalCoinsDelta,
                daySession.TotalLustDelta,
                mode);

            _view.ContinueNextDayClicked += OnContinueNext;
            _view.ExitToMenuClicked += OnExit;
            _view.ShowDayEnd(summary);

            try
            {
                using (cancellationToken.Register(() => completion.TrySetResult(false)))
                {
                    return await completion.Awaitable;
                }
            }
            finally
            {
                _view.ContinueNextDayClicked -= OnContinueNext;
                _view.ExitToMenuClicked -= OnExit;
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
        /// Проверяет контент кампании и каталоги вида; при ошибках выводит полный отчёт и показывает окно ошибки.
        /// </summary>
        private bool ValidateCampaignOrShowError()
        {
            var problems = ShopContentLookValidator.ValidateCampaign(
                _idCatalog,
                _guestCatalog,
                _campaignConfig,
                _biomeLooks,
                _guestLooks,
                _productLooks);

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
                _view.Prepare(_biomeLooks, _guestLooks, _productLooks);
                _view.SetInputBlocked(false);
                return !cancellationToken.IsCancellationRequested;
            }

            var view = await _loadView(cancellationToken);

            if (view == null || cancellationToken.IsCancellationRequested)
                return false;

            _view = view;
            _view.Prepare(_biomeLooks, _guestLooks, _productLooks);
            _view.SetInputBlocked(false);
            return true;
        }

        /// <summary>
        /// Показывает переведённое сообщение об ошибке в <see cref="ErrorDialog"/>, если окно подключено.
        /// </summary>
        private void ShowError(string localizationKey)
        {
            if (_errorDialog != null)
                _errorDialog.Show(ShopLocalization.Resolve(localizationKey));
        }

        /// <summary>
        /// Логирует необработанное исключение потока дня и безопасно возвращает игру в меню.
        /// </summary>
        private void HandleFlowException(Exception exception)
        {
            Debug.LogException(exception);

            if (_host.Stage == GameStage.Transition)
                _host.AbortToMenu();
            else if (_host.Stage == GameStage.ShopDay)
                _host.ExitToMenu();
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
            if (_view == null)
                return;

            var view = _view;
            _view = null;
            view.DisposeView();
        }
    }
}
