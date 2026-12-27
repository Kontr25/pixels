using System;
using System.Collections.Generic;
using Game.Player;
using UnityEngine;

namespace Game.Host
{
    /// <summary>
    /// Единая последовательная FIFO-очередь всех операций с файлами сохранений (запись автосохранений,
    /// чтение, служебная точка финала, контрольные точки, очистка): ни одна операция не может прервать
    /// или обогнать текущую, подряд идущие автосохранения в хвосте схлопываются до последнего снимка,
    /// а закрытие приложения откладывается через <see cref="Application.wantsToQuit"/> до опустошения очереди.
    /// </summary>
    internal sealed class GameSaveQueue : IDisposable
    {
        /// <summary>
        /// Носитель снимков состояния игрока.
        /// </summary>
        private readonly IPlayerStateStorage _storage;

        /// <summary>
        /// Обратный вызов с итогом каждой попытки записи автосохранения.
        /// </summary>
        private readonly Action<bool> _written;

        /// <summary>
        /// Список ожидающих полного опустошения очереди.
        /// </summary>
        private readonly List<AwaitableCompletionSource> _waiters = new List<AwaitableCompletionSource>();

        /// <summary>
        /// Единый список ожидающих операций в строгом порядке FIFO.
        /// </summary>
        private readonly LinkedList<QueueItem> _items = new LinkedList<QueueItem>();

        /// <summary>
        /// Запрашивался ли выход из приложения во время работы очереди.
        /// </summary>
        private bool _quitRequested;

        /// <summary>
        /// Освобождена ли очередь вместе с хозяином.
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// Создаёт единую очередь операций поверх указанного носителя.
        /// </summary>
        public GameSaveQueue(IPlayerStateStorage storage, Action<bool> written)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _written = written ?? throw new ArgumentNullException(nameof(written));
        }

        /// <summary>
        /// Выполняется ли сейчас операция в очереди.
        /// </summary>
        public bool Busy { get; private set; }

        /// <summary>
        /// Отмечает очередь освобождённой и отключает отложенный выход и уведомления после завершения текущей операции.
        /// </summary>
        public void Dispose()
        {
            _disposed = true;
            _quitRequested = false;
        }

        /// <summary>
        /// Ставит снимок автосохранения в хвост очереди; если последним элементом уже стоит непринятое автосохранение,
        /// заменяет его свежим снимком без нарушения порядка относительно остальных операций.
        /// </summary>
        public void Put(PlayerStateSnapshot snapshot)
        {
            if (snapshot == null)
                throw new ArgumentNullException(nameof(snapshot));

            if (_disposed)
                return;

            if (_items.Last != null && _items.Last.Value.IsAutosave)
                _items.RemoveLast();

            Schedule(new QueueItem(() => WriteAsync(snapshot), true));
        }

        /// <summary>Удаляет ожидающие автосохранения перед откатом контрольной точки.</summary>
        public void DiscardPendingAutosave()
        {
            var node = _items.First;
            while (node != null)
            {
                var next = node.Next;
                if (node.Value.IsAutosave)
                    _items.Remove(node);
                node = next;
            }
        }

        /// <summary>Ставит служебную запись в общую очередь.</summary>
        public Awaitable<bool> EnqueueOperation(Func<Awaitable<bool>> operation)
        {
            return Enqueue(operation, false, _ => false);
        }

        /// <summary>Возвращает ошибку чтения отдельно от отсутствующего файла.</summary>
        public Awaitable<PlayerStateRead> EnqueueRead(Func<Awaitable<PlayerStateRead>> operation)
        {
            return Enqueue(operation, PlayerStateRead.Missing(), error => PlayerStateRead.Unreadable(error.Message));
        }

        /// <summary>Связывает результат операции с ожидающим её вызовом до возможного синхронного завершения.</summary>
        private Awaitable<T> Enqueue<T>(Func<Awaitable<T>> operation, T cancelled, Func<Exception, T> failure)
        {
            if (operation == null)
                throw new ArgumentNullException(nameof(operation));

            var completion = new AwaitableCompletionSource<T>();
            var result = completion.Awaitable;
            if (_disposed)
                completion.SetResult(cancelled);
            else
                Schedule(new QueueItem(async () => { completion.SetResult(await ExecuteAsync(operation, failure)); }));

            return result;
        }

        /// <summary>Запускает обработчик только при переходе из простоя в работу.</summary>
        private void Schedule(QueueItem item)
        {
            _items.AddLast(item);
            if (!Busy)
                Run();
        }

        /// <summary>
        /// Ожидает полного опустошения очереди. Если очередь пуста, завершается сразу.
        /// </summary>
        public async Awaitable WhenIdle()
        {
            if (!Busy)
                return;

            var waiter = new AwaitableCompletionSource();
            _waiters.Add(waiter);
            await waiter.Awaitable;
        }

        /// <summary>
        /// Последовательно выполняет все элементы очереди в строгом порядке FIFO,
        /// защищая незавершённую работу от закрытия приложения.
        /// </summary>
        private async void Run()
        {
            Busy = true;
            Application.wantsToQuit += OnWantsToQuit;

            try
            {
                while (_items.Count > 0)
                {
                    var item = _items.First.Value;
                    _items.RemoveFirst();
                    try
                    {
                        await item.Execute();
                    }
                    catch (Exception exception)
                    {
                        Debug.LogException(exception);
                    }
                }
            }
            finally
            {
                Busy = false;
                Application.wantsToQuit -= OnWantsToQuit;
                ReleaseWaiters();

                if (!_disposed)
                    QuitIfRequested();
            }
        }

        /// <summary>Уведомляет хозяина об итоге фактической записи спокойной точки.</summary>
        private async Awaitable WriteAsync(PlayerStateSnapshot snapshot)
        {
            var written = await ExecuteAsync(() => _storage.WriteAutosaveAsync(snapshot), _ => false);
            if (!_disposed)
                _written(written);
        }

        /// <summary>Переводит исключение носителя в результат конкретной операции.</summary>
        private static async Awaitable<T> ExecuteAsync<T>(Func<Awaitable<T>> operation, Func<Exception, T> failure)
        {
            try
            {
                return await operation();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return failure(exception);
            }
        }

        /// <summary>
        /// Завершает все ожидания опустошения очереди.
        /// </summary>
        private void ReleaseWaiters()
        {
            var waiters = _waiters.ToArray();
            _waiters.Clear();

            for (var index = 0; index < waiters.Length; index++)
            {
                try
                {
                    waiters[index].TrySetResult();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }

        /// <summary>
        /// Откладывает выход из приложения, пока очередь не закончит текущую операцию.
        /// </summary>
        private bool OnWantsToQuit()
        {
            _quitRequested = true;
            return false;
        }

        /// <summary>
        /// Повторяет отложенный выход из приложения (или Play Mode в редакторе) после полного опустошения очереди.
        /// </summary>
        private void QuitIfRequested()
        {
            if (!_quitRequested || Busy)
                return;

            _quitRequested = false;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#else
            Application.Quit();
#endif
        }

        /// <summary>Команда очереди с признаком допустимой замены в хвосте.</summary>
        private readonly struct QueueItem
        {
            /// <summary>Запоминает операцию до начала её выполнения.</summary>
            public QueueItem(Func<Awaitable> execute, bool isAutosave = false)
            {
                Execute = execute;
                IsAutosave = isAutosave;
            }

            /// <summary>Запуск операции и передача результата ожидающему.</summary>
            public Func<Awaitable> Execute { get; }

            /// <summary>Разрешена ли замена более свежей спокойной точкой.</summary>
            public bool IsAutosave { get; }
        }
    }
}
