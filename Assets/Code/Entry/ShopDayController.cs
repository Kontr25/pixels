using System;
using System.Threading;
using Game.Host;
using Game.Modifiers;
using Game.Player;
using Game.Shop;
using Game.ShopView;
using StarterKit.Tooltips;
using UnityEngine;

namespace Game.Entry
{
    /// <summary>Вход, отмена и срок жизни экрана дня. Перегрузки собраны в ShopDayControllerConstructors.</summary>
    public sealed partial class ShopDayController : IDisposable
    {
        /// <summary>Хозяин игры.</summary>
        private readonly GameHost _host;

        /// <summary>Корневой конфиг кампании.</summary>
        private readonly CampaignConfig _campaignConfig;

        /// <summary>Набор каталогов внешнего вида экрана дня для валидации и подготовки представления.</summary>
        private readonly ShopLookCatalogs _looks;

        /// <summary>Асинхронная загрузка экрана рабочего дня.</summary>
        private readonly Func<CancellationToken, Awaitable<ShopDayView>> _loadView;

        /// <summary>Асинхронная выгрузка экрана рабочего дня.</summary>
        private readonly Func<Awaitable> _unloadView;

        /// <summary>Исполнители, живущие до освобождения режима.</summary>
        private readonly ShopDayComposition _parts;

        /// <summary>Текущий открытый экран рабочего дня или пусто.</summary>
        private ShopDayView _view;

        /// <summary>Источник отмены активного рабочего дня.</summary>
        private CancellationTokenSource _dayCancellation;

        /// <summary>Ожидание полного завершения текущего цикла кампании перед повторным входом или освобождением экрана.</summary>
        private AwaitableCompletionSource _activeLoopCompletion;

        /// <summary>Освобождён ли контроллер.</summary>
        private bool _disposed;

        /// <summary>Контроллер магазина ресурсов, обмена валют и программного API экономики.</summary>
        public ResourceShopController ResourceShop => _parts.ResourceShop;

        /// <summary>Контроллер гардероба Хорни и программного API открытия/выдачи скинов и аутфитов.</summary>
        public WardrobeController Wardrobe => _parts.Wardrobe;

        /// <summary>Реестр источников модификаторов параметров визита (точка подключения внешности, статусов, сюжета и стендов).</summary>
        public VisitModifierRegistry VisitModifiers => _parts.VisitModifiers;

        /// <summary>Останавливает режим, оставляя хозяина и переданные окна владельцу.</summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _host.NewGameRequested -= OnNewGameRequested;
            _host.ContinueRequested -= OnContinueRequested;
            _host.RollbackRequested -= OnRollbackRequested;
            _host.ExitRequested -= OnExitRequested;
            _host.PauseChanged -= OnPauseChanged;
            if (Wardrobe != null)
                Wardrobe.AppearanceChanged -= OnHorneyAppearanceChanged;

            _dayCancellation?.Cancel();
            ReleaseView();
            _parts.Dispose();
        }

        /// <summary>Проверяет кампанию перед очисткой старого прохождения.</summary>
        private async void OnNewGameRequested() => await RunAsync(PrepareNewAsync, false);

        /// <summary>Возвращает игрока к последней спокойной точке.</summary>
        private async void OnContinueRequested() => await RunAsync(LoadAsync, true);

        /// <summary>Использует уже применённую хозяином контрольную точку.</summary>
        private async void OnRollbackRequested() => await RunAsync(null, true);

        /// <summary>Сериализует запуски, включая ожидание загрузчика и завершение старых обработчиков.</summary>
        private async Awaitable RunAsync(Func<CancellationToken, Awaitable<bool>> prepare, bool restoring)
        {
            if (_disposed)
                return;

            var previous = _activeLoopCompletion;
            var oldCancellation = _dayCancellation;
            using var cancellation = new CancellationTokenSource();
            var token = cancellation.Token;
            var completion = new AwaitableCompletionSource();
            _dayCancellation = cancellation;
            _activeLoopCompletion = completion;
            try
            {
                oldCancellation?.Cancel();
                if (prepare == null)
                {
                    Wardrobe?.Close();
                    ResourceShop.Close();
                    TooltipController.HideAll();
                }

                if (previous != null)
                    await previous.Awaitable;

                token.ThrowIfCancellationRequested();
                var ready = prepare == null ? _parts.Validation.Validate() : await prepare(token);
                token.ThrowIfCancellationRequested();
                if (!ready || !await EnsureViewLoadedAsync(token))
                {
                    if (!token.IsCancellationRequested)
                        await ReturnToMenuAsync(token, abort: true);
                    return;
                }

                token.ThrowIfCancellationRequested();
                await _parts.Campaign.RunCampaignLoopAsync(_view, restoring, token);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                if (token.IsCancellationRequested)
                    return;

                _parts.Dialogs.ShowUnexpectedStop();
                if (_host.Stage == GameStage.Transition)
                    await ReturnToMenuAsync(token, abort: true);
                else if (_host.Stage == GameStage.ShopDay)
                    _host.ExitToMenu();
            }
            finally
            {
                if (_activeLoopCompletion == completion)
                {
                    _activeLoopCompletion = null;
                    _dayCancellation = null;
                }

                completion.TrySetResult();
            }
        }

        /// <summary>Ждёт записи и запускает сброс только при корректном контенте.</summary>
        private async Awaitable<bool> PrepareNewAsync(CancellationToken token)
        {
            await _host.WaitSaveIdleAsync();
            token.ThrowIfCancellationRequested();
            if (!_parts.Validation.Validate())
                return false;

            var prepared = await _host.PrepareNewGameAsync();
            token.ThrowIfCancellationRequested();
            if (!prepared)
            {
                Debug.LogError("Старт новой игры отменён: не удалось очистить старые файлы сохранений.");
                _parts.Dialogs.ShowClearFailed();
            }

            return prepared;
        }

        /// <summary>Проверяет снимок и кампанию до изменения памяти.</summary>
        private async Awaitable<bool> LoadAsync(CancellationToken token)
        {
            await _host.WaitSaveIdleAsync();
            token.ThrowIfCancellationRequested();
            var read = await _host.TryLoadAutosaveAsync();
            token.ThrowIfCancellationRequested();
            if (read.Result != PlayerStateReadResult.Ok)
            {
                Debug.LogError($"Продолжение игры невозможно ({read.Result}: {read.Reason}).");
                if (read.Result == PlayerStateReadResult.Unreadable)
                    _parts.Dialogs.ShowUnreadable();
                return false;
            }

            if (!_parts.Validation.Validate())
                return false;

            await _host.ApplyLoadedSnapshotAsync(read.Snapshot);
            return !token.IsCancellationRequested;
        }

        /// <summary>Ждёт выхода из цикла до освобождения его экрана.</summary>
        private async void OnExitRequested()
        {
            try
            {
                var previous = _activeLoopCompletion;
                _dayCancellation?.Cancel();
                if (previous != null)
                    await previous.Awaitable;

                if (!_disposed)
                    await ReturnToMenuAsync(CancellationToken.None, abort: false);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        /// <summary>Закрывает магазин и завершает прерванный вход или обычный выход.</summary>
        private async Awaitable ReturnToMenuAsync(CancellationToken token, bool abort)
        {
            TooltipController.HideAll();
            var loaded = _view != null;
            ReleaseView();
            if (loaded)
                await UnloadAsync();

            if (_disposed || token.IsCancellationRequested || _host.Stage != GameStage.Transition)
                return;

            if (abort)
                _host.AbortToMenu();
            else
                await _host.CompleteExitToMenuAsync();
        }

        /// <summary>Сообщает о сбое выгрузки без блокировки возврата в меню.</summary>
        private async Awaitable UnloadAsync()
        {
            try
            {
                await _unloadView();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        /// <summary>Блокирует или возвращает ввод экрана магазина при изменении паузы.</summary>
        private void OnPauseChanged(bool paused)
        {
            if (_view != null)
                _view.SetInputBlocked(paused);
        }

        /// <summary>Обновляет спрайт Хорни на экране магазина и переменные внешности в Naninovel при переодевании.</summary>
        private void OnHorneyAppearanceChanged(string skinId, string outfitId)
        {
            ShopDayFlow.SyncAppearance(_host, _campaignConfig, _view, skinId, outfitId);
        }

        /// <summary>Загружает и подготавливает экран дня, если он ещё не открыт.</summary>
        private async Awaitable<bool> EnsureViewLoadedAsync(CancellationToken cancellationToken)
        {
            if (_view == null)
            {
                var view = await _loadView(cancellationToken);
                if (view == null)
                    return false;
                if (cancellationToken.IsCancellationRequested)
                {
                    await UnloadAsync();
                    return false;
                }

                _view = view;
            }

            PrepareAndAttachView();
            return true;
        }

        /// <summary>Подготавливает загруженный экран дня, подключает подконтроллеры и разблокирует ввод.</summary>
        private void PrepareAndAttachView()
        {
            _view.Prepare(_looks.Biomes, _looks.Guests, _looks.Products, _looks.Variants,
                _looks.Ingredients, _looks.HorneySkins, _looks.HorneyOutfits);
            _view.BindCurrencies(_host.Currencies);
            ResourceShop.AttachView(_view.ResourceShopPanel);
            Wardrobe?.AttachView(_view.WardrobePanel);
            _view.SetInputBlocked(_host.IsPaused);
        }

        /// <summary>Отписывает экран дня и сбрасывает ссылку на него.</summary>
        private void ReleaseView()
        {
            Wardrobe?.DetachView();
            ResourceShop.DetachView();

            if (_view != null)
                _view.DisposeView();
            _view = null;
        }
    }
}
