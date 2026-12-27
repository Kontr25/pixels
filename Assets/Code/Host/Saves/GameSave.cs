using System;
using Game.Player;
using UnityEngine;

namespace Game.Host
{
    /// <summary>
    /// Координатор сохранения активной игры: подключает <see cref="SceneVariablesSection"/> к модели игрока,
    /// собирает единый снимок в спокойных точках, передаёт его в <see cref="GameSaveQueue"/>,
    /// отслеживает сбои записи и блокирует сохранения при ошибке посреди изменения данных.
    /// </summary>
    internal sealed class GameSave : IDisposable
    {
        /// <summary>
        /// Модель игрока со всеми подключёнными разделами.
        /// </summary>
        private readonly PlayerState _player;

        /// <summary>
        /// Проигрыватель сцен, с которого снимаются и которому возвращаются переменные сценария.
        /// </summary>
        private readonly IScenePlayer _scenePlayer;

        /// <summary>
        /// Собственный раздел хозяина с переменными сценария.
        /// </summary>
        private readonly SceneVariablesSection _variables = new SceneVariablesSection();

        /// <summary>
        /// Фоновая очередь записи автосохранения.
        /// </summary>
        private readonly GameSaveQueue _queue;

        /// <summary>
        /// Уведомление хозяина о завершении записи автосохранения.
        /// </summary>
        private readonly Action<bool> _autosaveWritten;

        /// <summary>
        /// Уведомление хозяина об изменении флага сбоя записи.
        /// </summary>
        private readonly Action<bool> _saveFailedChanged;

        /// <summary>
        /// Уведомление хозяина об изменении флага блокировки сохранений.
        /// </summary>
        private readonly Action<bool> _savesBlockedChanged;

        /// <summary>
        /// Создаёт координатор сохранений и подключает раздел переменных сценария к модели игрока.
        /// </summary>
        public GameSave(
            PlayerState player,
            IPlayerStateStorage storage,
            IScenePlayer scenePlayer,
            Action<bool> autosaveWritten,
            Action<bool> saveFailedChanged,
            Action<bool> savesBlockedChanged)
        {
            _player = player ?? throw new ArgumentNullException(nameof(player));
            _scenePlayer = scenePlayer ?? throw new ArgumentNullException(nameof(scenePlayer));
            _autosaveWritten = autosaveWritten ?? throw new ArgumentNullException(nameof(autosaveWritten));
            _saveFailedChanged = saveFailedChanged ?? throw new ArgumentNullException(nameof(saveFailedChanged));
            _savesBlockedChanged = savesBlockedChanged ?? throw new ArgumentNullException(nameof(savesBlockedChanged));
            _queue = new GameSaveQueue(storage, OnQueueWritten);
            _player.Attach(_variables);
        }

        /// <summary>
        /// Заблокированы ли сохранения после исключения посреди изменения данных игрока.
        /// </summary>
        public bool SavesBlocked { get; private set; }

        /// <summary>
        /// Завершилась ли последняя попытка записи автосохранения сбоем.
        /// </summary>
        public bool SaveFailed { get; private set; }

        /// <summary>
        /// Освобождает очередь операций вместе с хозяином.
        /// </summary>
        public void Dispose()
        {
            _queue.Dispose();
        }

        /// <summary>
        /// Ожидает завершения всех поставленных в очередь фоновых записей и служебных операций.
        /// </summary>
        public Awaitable WhenIdle()
        {
            return _queue.WhenIdle();
        }

        /// <summary>
        /// Ставит служебную дисковую операцию в единую FIFO-очередь сохранений.
        /// </summary>
        public Awaitable<bool> EnqueueOperation(Func<Awaitable<bool>> operation)
        {
            return _queue.EnqueueOperation(operation);
        }

        /// <summary>
        /// Ставит операцию чтения снимка в единую FIFO-очередь сохранений.
        /// </summary>
        public async Awaitable<PlayerStateRead> EnqueueRead(Func<Awaitable<PlayerStateRead>> readOperation)
        {
            return Validate(await _queue.EnqueueRead(readOperation));
        }

        /// <summary>Отклоняет снимок с повреждённым разделом до сброса сцены или записи на диск.</summary>
        public PlayerStateRead Validate(PlayerStateRead read)
        {
            if (read.Result != PlayerStateReadResult.Ok)
                return read;

            var problem = _player.FindPayloadProblem(read.Snapshot);
            if (problem == null)
                return read;

            Debug.LogError(problem);
            return PlayerStateRead.Unreadable(problem);
        }

        /// <summary>
        /// Сбрасывает ожидающий записи снимок автосохранения перед служебной перезаписью файла на диске.
        /// </summary>
        public void DiscardPendingAutosave()
        {
            _queue.DiscardPendingAutosave();
        }

        /// <summary>
        /// Обновляет раздел переменных из проигрывателя сцен и снимает единый снимок состояния игрока.
        /// </summary>
        public PlayerStateSnapshot TakeCurrentSnapshot()
        {
            _variables.Keep(_scenePlayer.TakeVariables());
            return _player.TakeSnapshot();
        }

        /// <summary>
        /// Ставит снимок текущей спокойной точки в фоновую очередь записи, если сохранения не заблокированы.
        /// </summary>
        public void WriteCalmPoint()
        {
            if (SavesBlocked)
            {
                Debug.LogWarning("Автосохранение пропущено: сохранения заблокированы после сбоя изменения данных.");
                return;
            }

            try
            {
                var snapshot = TakeCurrentSnapshot();
                _queue.Put(snapshot);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                SetSaveFailed(true);
            }
        }

        /// <summary>
        /// Блокирует дальнейшие сохранения до новой игры или загрузки снимка.
        /// </summary>
        public void Block(Exception exception)
        {
            if (SavesBlocked)
                return;

            SavesBlocked = true;
            Debug.LogError(
                "Сбой посреди изменения данных игрока: сохранения заблокированы до новой игры или загрузки сохранения.");
            Debug.LogException(exception);
            _savesBlockedChanged(true);
        }

        /// <summary>
        /// Снимает блокировку сохранений и флаг сбоя записи (при старте новой игры или восстановлении).
        /// </summary>
        public void Unblock()
        {
            var wasBlocked = SavesBlocked;
            SavesBlocked = false;
            SetSaveFailed(false);

            if (wasBlocked)
                _savesBlockedChanged(false);
        }

        /// <summary>
        /// Применяет проверенный снимок к модели игрока, возвращает переменные сценария и снимает блокировку.
        /// </summary>
        public void Restore(PlayerStateSnapshot snapshot)
        {
            _player.Restore(snapshot);
            _scenePlayer.RestoreVariables(_variables.Variables);
            Unblock();
        }

        /// <summary>
        /// Обновляет флаг сбоя записи и уведомляет хозяина при его изменении.
        /// </summary>
        public void SetSaveFailed(bool failed)
        {
            if (SaveFailed == failed)
                return;

            SaveFailed = failed;
            _saveFailedChanged(failed);
        }

        /// <summary>
        /// Обрабатывает завершение одной записи из фоновой очереди.
        /// </summary>
        private void OnQueueWritten(bool success)
        {
            if (!success)
                Debug.LogError("Не удалось записать автосохранение на диск: прежний файл остаётся нетронутым.");

            SetSaveFailed(!success);
            _autosaveWritten(success);
        }
    }
}
