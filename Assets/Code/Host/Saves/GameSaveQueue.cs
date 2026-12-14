using System;
using System.Collections.Generic;
using Game.Player;
using UnityEngine;

namespace Game.Host
{
    /// <summary>
    /// Фоновая очередь записи автосохранения с одним ожидающим снимком: одновременно выполняется не более одной
    /// записи, более новый снимок заменяет ожидающий, а выход из приложения откладывается через
    /// <see cref="Application.wantsToQuit"/> до завершения записи.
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
        /// Последний снимок, ожидающий окончания текущей фоновой записи.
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
        /// Идёт ли сейчас запись в фоне или есть ли ожидающий снимок.
        /// </summary>
        public bool Busy { get; private set; }

        /// <summary>
        /// Кладёт снимок в слот ожидания (заменяя предыдущий непринятый) и запускает цикл записи.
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
        /// Ожидает полного опустошения очереди записи. Если очередь пуста, завершается сразу.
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
        /// Последовательно записывает ожидающие снимки, защищая незавершённую запись от закрытия приложения.
        /// </summary>
        private async void Run()
        {
            Busy = true;
            Application.wantsToQuit += OnWantsToQuit;

            try
            {
                while (_pending != null)
                {
                    var snapshot = _pending;
                    _pending = null;
                    var success = await WriteOneAsync(snapshot);
                    _written(success);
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
        /// Записывает один снимок на носитель, перехватывая исключения в лог.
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
        /// Откладывает выход из приложения, пока очередь не закончит запись текущего снимка.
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
    }
}
