using System;
using System.Threading;
using Game.Host;
using Game.Ids;
using Game.Shop;
using Game.ShopView;
using StarterKit.Tooltips;
using UnityEngine;

namespace Game.Entry
{
    /// <summary>
    /// Контроллер цикла рабочего дня магазина: проверяет контент перед стартом, загружает сцену дня,
    /// ведёт утренний инструктаж, паузу «пустой магазин», вызов гостей, атомарное начисление итогов,
    /// экран конца дня, перезапуск дня и безопасное прерывание при выходе в главное меню.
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
        /// Конфиг рабочего дня.
        /// </summary>
        private readonly ShopDayConfig _dayConfig;

        /// <summary>
        /// Каталог внешности и имён гостей.
        /// </summary>
        private readonly GuestLookCatalog _guestLooks;

        /// <summary>
        /// Каталог внешности и подсказок товаров.
        /// </summary>
        private readonly ProductLookCatalog _productLooks;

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
        /// Источник случайных чисел для очереди дня и обслуживания.
        /// </summary>
        private readonly System.Random _random;

        /// <summary>
        /// Контроллер обслуживания одного гостя.
        /// </summary>
        private readonly ServiceController _serviceController;

        /// <summary>
        /// Текущий открытый экран рабочего дня или пусто.
        /// </summary>
        private ShopDayView _view;

        /// <summary>
        /// Источник отмены активного рабочего дня.
        /// </summary>
        private CancellationTokenSource _dayCancellation;

        /// <summary>
        /// Создаёт контроллер дня со стандартным аддитивным загрузчиком сцены и заглушкой крафта.
        /// </summary>
        public ShopDayController(
            GameHost host,
            IdCatalog idCatalog,
            GuestCatalog guestCatalog,
            ShopDayConfig dayConfig,
            GuestLookCatalog guestLooks,
            ProductLookCatalog productLooks,
            string shopDaySceneName)
            : this(
                host,
                idCatalog,
                guestCatalog,
                dayConfig,
                guestLooks,
                productLooks,
                new ShopSceneLoader(shopDaySceneName),
                null,
                null)
        {
        }

        /// <summary>
        /// Создаёт контроллер дня с настраиваемыми загрузчиком экрана и фабрикой крафта (для автоматических проверок).
        /// </summary>
        public ShopDayController(
            GameHost host,
            IdCatalog idCatalog,
            GuestCatalog guestCatalog,
            ShopDayConfig dayConfig,
            GuestLookCatalog guestLooks,
            ProductLookCatalog productLooks,
            Func<CancellationToken, Awaitable<ShopDayView>> loadView,
            Func<Awaitable> unloadView,
            Func<ShopDayView, ICraftMode> craftModeFactory,
            System.Random random = null)
        {
            _host = host != null ? host : throw new ArgumentNullException(nameof(host));
            _idCatalog = idCatalog;
            _guestCatalog = guestCatalog;
            _dayConfig = dayConfig;
            _guestLooks = guestLooks;
            _productLooks = productLooks;
            _loadView = loadView != null ? loadView : throw new ArgumentNullException(nameof(loadView));
            _unloadView = unloadView != null ? unloadView : throw new ArgumentNullException(nameof(unloadView));
            _craftModeFactory = craftModeFactory ?? (view => new StubCraftMode(view));
            _random = random ?? new System.Random();
            _serviceController = new ServiceController(_host, _random);

            _host.NewGameRequested += OnNewGameRequested;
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
            ShopDayConfig dayConfig,
            GuestLookCatalog guestLooks,
            ProductLookCatalog productLooks,
            ShopSceneLoader sceneLoader,
            Func<ShopDayView, ICraftMode> craftModeFactory,
            System.Random random)
            : this(
                host,
                idCatalog,
                guestCatalog,
                dayConfig,
                guestLooks,
                productLooks,
                sceneLoader.LoadAsync,
                sceneLoader.UnloadAsync,
                craftModeFactory,
                random)
        {
        }

        /// <summary>
        /// Отменяет активный день и снимает все подписки с хозяина и экрана.
        /// </summary>
        public void Dispose()
        {
            CancelDay();
            _host.NewGameRequested -= OnNewGameRequested;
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
        /// Подготавливает новую игру, проверяет весь контент дня, загружает экран и запускает цикл дня.
        /// </summary>
        private async void StartNewGameFlowAsync()
        {
            CancelDay();
            _dayCancellation = new CancellationTokenSource();
            var cancellationToken = _dayCancellation.Token;

            try
            {
                await _host.PrepareNewGameAsync();

                var problems = ShopContentLookValidator.Validate(
                    _idCatalog,
                    _guestCatalog,
                    _dayConfig,
                    _guestLooks,
                    _productLooks);

                if (problems.Count > 0)
                {
                    Debug.LogError(ShopContentLookValidator.FormatReport(problems));
                    _host.AbortToMenu();
                    return;
                }

                var view = await _loadView(cancellationToken);

                if (view == null || cancellationToken.IsCancellationRequested)
                {
                    _host.AbortToMenu();
                    return;
                }

                _view = view;
                _view.Prepare(_guestLooks, _productLooks);
                _view.SetInputBlocked(false);
                _host.EnterShopDay();

                await RunDaysLoopAsync(cancellationToken);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);

                if (_host.Stage == GameStage.Transition)
                    _host.AbortToMenu();
                else if (_host.Stage == GameStage.ShopDay)
                    _host.ExitToMenu();
            }
        }

        /// <summary>
        /// Ведёт цикл рабочих дней (включая повторный запуск дня с экрана итогов без сброса данных игрока).
        /// </summary>
        private async Awaitable RunDaysLoopAsync(CancellationToken cancellationToken)
        {
            var craftMode = _craftModeFactory(_view);

            while (!cancellationToken.IsCancellationRequested)
            {
                var visits = _host.ChangeSection<ShopNoRepeatSection, System.Collections.Generic.List<PlannedVisit>>(
                    section => DayQueueBuilder.Build(_dayConfig, _guestCatalog, section, _random));
                var daySession = new ShopDaySession(_dayConfig, visits);

                _view.SetCurrencies(_host.Coins, _host.Lust);
                _view.SetGuestCounter(0, daySession.TotalVisits);
                _view.ClearGuest();
                _view.HideMood();

                if (!await RunMorningBriefingAsync(daySession, cancellationToken))
                    return;

                while (daySession.Phase == ShopDayPhase.FreeTime && !cancellationToken.IsCancellationRequested)
                {
                    _view.ClearGuest();
                    _view.HideMood();

                    if (!await WaitNextGuestAsync(cancellationToken))
                        return;

                    if (!daySession.TryStartNextVisit(out var visit))
                        break;

                    _view.SetGuestCounter(daySession.CurrentVisitIndex + 1, daySession.TotalVisits);
                    var outcome = await _serviceController.RunVisitAsync(
                        visit,
                        _dayConfig,
                        _view,
                        craftMode,
                        cancellationToken);

                    if (outcome == null || cancellationToken.IsCancellationRequested)
                        return;

                    _host.ApplyCurrenciesDelta(outcome.CoinsDelta, outcome.LustDelta);
                    daySession.CompleteVisit(outcome);
                }

                if (cancellationToken.IsCancellationRequested || daySession.Phase != ShopDayPhase.DayEnd)
                    return;

                _view.ClearGuest();
                _view.HideMood();

                var restartRequested = await WaitDayEndChoiceAsync(daySession, cancellationToken);

                if (cancellationToken.IsCancellationRequested)
                    return;

                if (!restartRequested)
                {
                    _host.ExitToMenu();
                    return;
                }
            }
        }

        /// <summary>
        /// Проводит утренний инструктаж Делайлы (сцену новеллы или панель-заглушку утра).
        /// </summary>
        private async Awaitable<bool> RunMorningBriefingAsync(
            ShopDaySession daySession,
            CancellationToken cancellationToken)
        {
            if (!string.IsNullOrWhiteSpace(_dayConfig.MorningScene))
            {
                _view.HidePanels();

                if (!await _host.PlayScene(_dayConfig.MorningScene) || cancellationToken.IsCancellationRequested)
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
        /// Показывает экран итогов дня и возвращает истину при выборе «Начать день заново» или ложь при выходе в меню.
        /// </summary>
        private async Awaitable<bool> WaitDayEndChoiceAsync(
            ShopDaySession daySession,
            CancellationToken cancellationToken)
        {
            var completion = new AwaitableCompletionSource<bool>();

            void OnRestart() => completion.TrySetResult(true);
            void OnExit() => completion.TrySetResult(false);

            var summary = new DaySummaryViewData(
                daySession.ServedCount,
                daySession.RefusedCount,
                daySession.FailedCount,
                daySession.TotalCoinsDelta,
                daySession.TotalLustDelta);

            _view.RestartDayClicked += OnRestart;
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
                _view.RestartDayClicked -= OnRestart;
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
