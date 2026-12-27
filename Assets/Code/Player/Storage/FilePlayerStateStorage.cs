using System;
using System.IO;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Файловый носитель снимков состояния игрока на диске: выполняет операции в фоновом потоке под общим замком,
    /// записывает файлы атомарной подменой через временный файл с повторами и проверяет целостность через
    /// <see cref="PlayerSnapshotCheck"/> до возврата снимка.
    /// </summary>
    public sealed class FilePlayerStateStorage : IPlayerStateStorage
    {
        /// <summary>
        /// Общий замок: одновременно выполняется не более одной дисковой операции носителя.
        /// </summary>
        private readonly object _gate = new object();

        /// <summary>
        /// Разметка папки сохранений и правила подмены файлов.
        /// </summary>
        private readonly PlayerSaveLayout _layout;

        /// <summary>
        /// Выполнялось ли уже первичное сканирование папки сохранений на чужие и временные файлы.
        /// </summary>
        private bool _foreignEntriesReported;

        /// <summary>
        /// Создаёт файловый носитель в указанной папке с настройками повторов подмены файла.
        /// </summary>
        public FilePlayerStateStorage(string folder, int writeAttempts, int retryPauseMilliseconds)
        {
            _layout = new PlayerSaveLayout(folder, writeAttempts, retryPauseMilliseconds);
        }

        /// <summary>
        /// Полный путь к корневой папке сохранений.
        /// </summary>
        public string Folder => _layout.Root;

        /// <summary>
        /// Проверяет папку на чужие и временные файлы и возвращает наличие целостного автосохранения.
        /// </summary>
        public Awaitable<bool> HasAutosaveAsync()
        {
            return InBackground(() => CheckAutosave().Result == PlayerStateReadResult.Ok);
        }

        /// <summary>
        /// Записывает активное автосохранение на диск подменой через временный файл.
        /// </summary>
        public Awaitable<bool> WriteAutosaveAsync(PlayerStateSnapshot snapshot)
        {
            if (snapshot == null)
                throw new ArgumentNullException(nameof(snapshot));

            return InBackground(() => WriteSnapshot(_layout.Root, _layout.AutosavePath, snapshot, "автосохранение"));
        }

        /// <summary>
        /// Читает и проверяет активное автосохранение, не изменяя файл на диске.
        /// </summary>
        public Awaitable<PlayerStateRead> ReadAutosaveAsync()
        {
            return InBackground(CheckAutosave);
        }

        /// <summary>
        /// Записывает служебную точку начала финального дня кампании.
        /// </summary>
        public Awaitable<bool> WriteFinalDayStartAsync(PlayerStateSnapshot snapshot)
        {
            if (snapshot == null)
                throw new ArgumentNullException(nameof(snapshot));

            return InBackground(() => WriteSnapshot(
                _layout.Root,
                _layout.FinalDayStartPath,
                snapshot,
                "служебная точка начала финального дня"));
        }

        /// <summary>
        /// Читает и проверяет служебную точку начала финального дня кампании.
        /// </summary>
        public Awaitable<PlayerStateRead> ReadFinalDayStartAsync()
        {
            return InBackground(() => ReadSnapshot(_layout.FinalDayStartPath, "служебная точка начала финального дня"));
        }

        /// <summary>
        /// Записывает именованную контрольную точку после проверки идентификатора по белому списку.
        /// </summary>
        public Awaitable<bool> WriteCheckpointAsync(string checkpointId, PlayerStateSnapshot snapshot)
        {
            if (snapshot == null)
                throw new ArgumentNullException(nameof(snapshot));

            if (!AcceptCheckpointId(checkpointId, "контрольная точка не записана"))
                return Completed(false);

            var path = _layout.CheckpointPath(checkpointId);
            return InBackground(() => WriteSnapshot(
                _layout.CheckpointsFolder,
                path,
                snapshot,
                $"контрольная точка '{checkpointId}'"));
        }

        /// <summary>
        /// Читает и проверяет именованную контрольную точку после проверки идентификатора.
        /// </summary>
        public Awaitable<PlayerStateRead> ReadCheckpointAsync(string checkpointId)
        {
            if (!AcceptCheckpointId(checkpointId, "контрольная точка не прочитана"))
                return Completed(PlayerStateRead.Unreadable($"недопустимый идентификатор контрольной точки '{checkpointId}'"));

            var path = _layout.CheckpointPath(checkpointId);
            return InBackground(() => ReadSnapshot(path, $"контрольная точка '{checkpointId}'"));
        }

        /// <summary>
        /// Удаляет файл именованной контрольной точки после проверки идентификатора.
        /// </summary>
        public Awaitable<bool> DeleteCheckpointAsync(string checkpointId)
        {
            if (!AcceptCheckpointId(checkpointId, "контрольная точка не удалена"))
                return Completed(false);

            var path = _layout.CheckpointPath(checkpointId);
            return InBackground(() => DeleteSnapshotFile(path, $"контрольная точка '{checkpointId}'"));
        }

        /// <summary>
        /// Удаляет автосохранение, служебную точку финала и папку контрольных точек.
        /// </summary>
        public Awaitable<bool> ClearAllAsync()
        {
            return InBackground(ClearAllFiles);
        }

        /// <summary>
        /// Выполняет проверку чужих файлов и читаемости автосохранения в фоне.
        /// </summary>
        private PlayerStateRead CheckAutosave()
        {
            if (!_foreignEntriesReported)
            {
                _foreignEntriesReported = true;

                try
                {
                    _layout.ReportForeignEntries();
                }
                catch (Exception exception)
                {
                    Debug.LogWarning($"Не удалось просканировать папку сохранений '{_layout.Root}': {exception.Message}");
                }
            }

            return ReadSnapshot(_layout.AutosavePath, "автосохранение");
        }

        /// <summary>
        /// Сериализует снимок и атомарно записывает его в целевой файл.
        /// </summary>
        private bool WriteSnapshot(string folder, string path, PlayerStateSnapshot snapshot, string label)
        {
            try
            {
                _layout.EnsureFolder(folder);
                var json = JsonUtility.ToJson(snapshot, true);
                _layout.ReplaceFile(path, json);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"Не удалось записать {label} '{path}': {exception.Message}");
                return false;
            }
        }

        /// <summary>
        /// Читает файл с диска и проверяет снимок через <see cref="PlayerSnapshotCheck"/>.
        /// </summary>
        private PlayerStateRead ReadSnapshot(string path, string label)
        {
            string json;

            try
            {
                json = _layout.ReadText(path);
            }
            catch (Exception exception) when (exception is FileNotFoundException || exception is DirectoryNotFoundException)
            {
                return PlayerStateRead.Missing();
            }
            catch (Exception exception)
            {
                var reason = $"ошибка чтения файла ({exception.Message})";
                Debug.LogError($"Не удалось прочитать {label} '{path}': {reason}.");
                return PlayerStateRead.Unreadable(reason);
            }

            var read = PlayerSnapshotCheck.ParseAndCheck(json);

            if (read.Result == PlayerStateReadResult.Unreadable)
                Debug.LogError($"Повреждено {label} '{path}': {read.Reason}.");

            return read;
        }

        /// <summary>
        /// Удаляет файл снимка и его возможный временный файл с повторами при блокировке системой.
        /// </summary>
        private bool DeleteSnapshotFile(string path, string label)
        {
            try
            {
                _layout.DeleteFile(path);
                _layout.DeleteFile(path + PlayerSaveLayout.TemporarySuffix);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"Не удалось удалить {label} '{path}': {exception.Message}");
                return false;
            }
        }

        /// <summary>
        /// Удаляет все игровые сохранения, не трогая посторонние файлы в корневой папке:
        /// сначала контрольные точки и точку финала, а активное автосохранение — в последнюю очередь.
        /// </summary>
        private bool ClearAllFiles()
        {
            var success = true;
            var checkpointsFolder = _layout.CheckpointsFolder;

            if (Directory.Exists(checkpointsFolder))
            {
                try
                {
                    _layout.DeleteDirectory(checkpointsFolder);
                }
                catch (Exception exception)
                {
                    Debug.LogError($"Не удалось удалить папку контрольных точек '{checkpointsFolder}': {exception.Message}");
                    success = false;
                }
            }

            if (success && !DeleteSnapshotFile(_layout.FinalDayStartPath, "служебная точка начала финального дня"))
                success = false;

            if (success && !DeleteSnapshotFile(_layout.AutosavePath, "автосохранение"))
                success = false;

            return success;
        }

        /// <summary>
        /// Проверяет идентификатор контрольной точки и пишет ошибку в лог при отказе.
        /// </summary>
        private static bool AcceptCheckpointId(string checkpointId, string action)
        {
            if (PlayerSaveLayout.IsValidCheckpointId(checkpointId))
                return true;

            Debug.LogError($"Недопустимый идентификатор контрольной точки '{checkpointId}': {action}.");
            return false;
        }

        /// <summary>
        /// Выполняет дисковую работу в фоновом потоке под общим замком и возвращает управление в главный поток.
        /// </summary>
        private async Awaitable<T> InBackground<T>(Func<T> work)
        {
            await Awaitable.BackgroundThreadAsync();

            try
            {
                lock (_gate)
                    return work();
            }
            finally
            {
                await Awaitable.MainThreadAsync();
            }
        }

        /// <summary>
        /// Возвращает уже завершённое ожидание с готовым значением.
        /// </summary>
        private static Awaitable<T> Completed<T>(T value)
        {
            var source = new AwaitableCompletionSource<T>();
            source.SetResult(value);
            return source.Awaitable;
        }
    }
}
