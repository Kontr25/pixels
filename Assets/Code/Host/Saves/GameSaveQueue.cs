using System;
using System.Collections.Generic;
using Game.Player;
using UnityEngine;

namespace Game.Host
{
    /// <summary>
    /// Фоновая очередь операций с файлами сохранений: схлопывает частые автосохранения до последнего снимка,
    /// выполняет служебные дисковые операции (точка финала, контрольные точки) в строгом порядке без гонок
    /// и откладывает закрытие приложения через <see cref="Application.wantsToQuit"/> до опустошения очереди.
    /// </summary>
    internal sealed class GameSaveQueue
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
        /// Очередь служебных дисковых операций, выполняемых последовательно под защитой <see cref="Application.wantsToQuit"/>.
        /// </summary>
        private readonly Queue<QueuedOperation> _operations = new Queue<QueuedOperation>();

        /// <summary>
        /// Последний снимок автосохранения, ожидающий окончания текущей фоновой операции.
        /// </summary>
        private PlayerStateSnapshot _pending;

        /// <summary>
        /// Запрашивался ли выход из приложения во время работы очереди.
        /// </summary>
        private bool _quitRequested;

        /// <summary>
        /// Создаёт очередь записи поверх указанного носителя.
        /// </summary>
        public GameSaveQueue(IPlayerStateStorage storage, Action<bool> written)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _written = written ?? throw new ArgumentNullException(nameof(written));
        }

        /// <summary>
        /// Идёт ли сейчас запись или служебная операция в фоне.
        /// </summary>
        public bool Busy { get; private set; }

        /// <summary>
        /// Кладёт снимок автосохранения в слот ожидания (заменяя предыдущий непринятый) и запускает цикл очереди.
        /// </summary>
        public void Put(PlayerStateSnapshot snapshot)
        {
            if (snapshot == null)
                throw new ArgumentNullException(nameof(snapshot));

            _pending = snapshot;

            if (!Busy)
                Run();
        }

        /// <summary>
        /// Ставит служебную дисковую операцию в последовательную очередь под защитой закрытия приложения.
        /// </summary>
        public Awaitable<bool> EnqueueOperation(Func<Awaitable<bool>> operation)
        {
            if (operation == null)
                throw new ArgumentNullException(nameof(operation));

            var completion = new AwaitableCompletionSource<bool>();
            _operations.Enqueue(new QueuedOperation(operation, completion));

            if (!Busy)
                Run();

            return completion.Awaitable;
        }

        /// <summary>
        /// Ожидает полного опустошения очереди записи и служебных операций. Если очередь пуста, завершается сразу.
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
        /// Последовательно выполняет ожидающие снимки автосохранения и служебные операции,
        /// защищая незавершённую работу от закрытия приложения.
        /// </summary>
        private async void Run()
        {
            Busy = true;
            Application.wantsToQuit += OnWantsToQuit;

            try
            {
                while (_pending != null || _operations.Count > 0)
                {
                    if (_pending != null)
                    {
                        var snapshot = _pending;
                        _pending = null;
                        var success = await WriteOneAsync(snapshot);
                        NotifyWritten(success);
                        continue;
                    }

                    var item = _operations.Dequeue();
                    var result = await ExecuteOperationAsync(item.Operation);
                    item.Completion.TrySetResult(result);
                }
            }
            finally
            {
                Busy = false;
                Application.wantsToQuit -= OnWantsToQuit;
                ReleaseWaiters();
                QuitIfRequested();
            }
        }

        /// <summary>
        /// Записывает один снимок автосохранения на носитель, перехватывая исключения в лог.
        /// </summary>
        private async Awaitable<bool> WriteOneAsync(PlayerStateSnapshot snapshot)
        {
            try
            {
                return await _storage.WriteAutosaveAsync(snapshot);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return false;
            }
        }

        /// <summary>
        /// Выполняет одну служебную дисковую операцию, перехватывая исключения в лог.
        /// </summary>
        private static async Awaitable<bool> ExecuteOperationAsync(Func<Awaitable<bool>> operation)
        {
            try
            {
                return await operation();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return false;
            }
        }

        /// <summary>
        /// Безопасно передаёт итог записи автосохранения подписчику без обрыва цикла очереди.
        /// </summary>
        private void NotifyWritten(bool success)
        {
            try
            {
                _written(success);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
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
                waiters[index].TrySetResult();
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
        /// Повторяет отложенный выход из приложения после полного опустошения очереди.
        /// </summary>
        private void QuitIfRequested()
        {
            if (!_quitRequested || Busy)
                return;

            _quitRequested = false;
            Application.Quit();
        }

        /// <summary>
        /// Элемент очереди служебных дисковых операций с точкой завершения для вызывающего.
        /// </summary>
        private readonly struct QueuedOperation
        {
            /// <summary>
            /// Создаёт запись отложенной дисковой операции.
            /// </summary>
            public QueuedOperation(Func<Awaitable<bool>> operation, AwaitableCompletionSource<bool> completion)
            {
                Operation = operation;
                Completion = completion;
            }

            /// <summary>
            /// Асинхронная операция записи или удаления файла.
            /// </summary>
            public Func<Awaitable<bool>> Operation { get; }

            /// <summary>
            /// Источник завершения, возвращаемый вызывающему.
            /// </summary>
            public AwaitableCompletionSource<bool> Completion { get; }
        }
    }
}
