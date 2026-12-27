using System;
using System.IO;
using System.Text;
using System.Threading;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Устройство папки сохранений на диске: расположение автосохранения, служебной точки начала финального дня
    /// и папки контрольных точек, строгий белый список идентификаторов контрольных точек, предупреждения о чужих
    /// и брошенных временных файлах, а также атомарная запись подменой через временный файл с повторами.
    /// </summary>
    public sealed class PlayerSaveLayout
    {
        /// <summary>
        /// Окончание имени временного файла при атомарной подмене.
        /// </summary>
        public const string TemporarySuffix = ".tmp";

        /// <summary>
        /// Расширение файлов снимков.
        /// </summary>
        public const string JsonExtension = ".json";

        /// <summary>
        /// Имя файла активного автосохранения.
        /// </summary>
        public const string AutosaveFileName = "autosave.json";

        /// <summary>
        /// Имя файла служебной точки начала финального дня кампании.
        /// </summary>
        public const string FinalDayStartFileName = "final_day_start.json";

        /// <summary>
        /// Имя подпапки именованных контрольных точек.
        /// </summary>
        public const string CheckpointsFolderName = "checkpoints";

        /// <summary>
        /// Максимально допустимая длина идентификатора контрольной точки.
        /// </summary>
        public const int MaxCheckpointIdLength = 64;

        /// <summary>
        /// Кодировка UTF-8 без метки порядка байтов для файлов сохранений.
        /// </summary>
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        /// <summary>
        /// Зарезервированные имена устройств Windows, запрещённые для имён файлов контрольных точек.
        /// </summary>
        private static readonly string[] ReservedWindowsNames =
        {
            "con", "prn", "aux", "nul",
            "com1", "com2", "com3", "com4", "com5", "com6", "com7", "com8", "com9",
            "lpt1", "lpt2", "lpt3", "lpt4", "lpt5", "lpt6", "lpt7", "lpt8", "lpt9"
        };

        /// <summary>
        /// Число попыток подмены файла при блокировке системой.
        /// </summary>
        private readonly int _writeAttempts;

        /// <summary>
        /// Пауза между попытками подмены файла в миллисекундах.
        /// </summary>
        private readonly int _retryPauseMilliseconds;

        /// <summary>
        /// Создаёт разметку папки сохранений с параметрами повторов при блокировке файла.
        /// </summary>
        public PlayerSaveLayout(string root, int writeAttempts, int retryPauseMilliseconds)
        {
            if (string.IsNullOrEmpty(root))
                throw new ArgumentException("Папка сохранений не задана.", nameof(root));

            if (writeAttempts < 1)
                throw new ArgumentOutOfRangeException(nameof(writeAttempts), "Число попыток записи меньше единицы.");

            if (retryPauseMilliseconds < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(retryPauseMilliseconds),
                    "Пауза между попытками записи отрицательная.");

            Root = root;
            _writeAttempts = writeAttempts;
            _retryPauseMilliseconds = retryPauseMilliseconds;
        }

        /// <summary>
        /// Полный путь к корневой папке сохранений.
        /// </summary>
        public string Root { get; }

        /// <summary>
        /// Полный путь к файлу активного автосохранения.
        /// </summary>
        public string AutosavePath => Path.Combine(Root, AutosaveFileName);

        /// <summary>
        /// Полный путь к файлу служебной точки начала финального дня кампании.
        /// </summary>
        public string FinalDayStartPath => Path.Combine(Root, FinalDayStartFileName);

        /// <summary>
        /// Полный путь к папке именованных контрольных точек.
        /// </summary>
        public string CheckpointsFolder => Path.Combine(Root, CheckpointsFolderName);

        /// <summary>
        /// Проверяет идентификатор контрольной точки по белому списку ASCII [a-z0-9_-]{1,64}
        /// с запретом зарезервированных имён Windows.
        /// </summary>
        public static bool IsValidCheckpointId(string checkpointId)
        {
            if (string.IsNullOrEmpty(checkpointId) || checkpointId.Length > MaxCheckpointIdLength)
                return false;

            for (var index = 0; index < checkpointId.Length; index++)
            {
                var symbol = checkpointId[index];
                var allowed = (symbol >= 'a' && symbol <= 'z')
                    || (symbol >= '0' && symbol <= '9')
                    || symbol == '_'
                    || symbol == '-';

                if (!allowed)
                    return false;
            }

            return !IsReservedWindowsName(checkpointId);
        }

        /// <summary>
        /// Возвращает полный путь к файлу контрольной точки после проверки её идентификатора.
        /// </summary>
        public string CheckpointPath(string checkpointId)
        {
            if (!IsValidCheckpointId(checkpointId))
                throw new ArgumentException($"Недопустимый идентификатор контрольной точки '{checkpointId}'.", nameof(checkpointId));

            return Path.Combine(CheckpointsFolder, checkpointId + JsonExtension);
        }

        /// <summary>
        /// Создаёт папку при её отсутствии.
        /// </summary>
        public void EnsureFolder(string folder)
        {
            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);
        }

        /// <summary>Читает снимок с повтором при временной блокировке файла.</summary>
        internal string ReadText(string path)
        {
            return Retry(path, () => File.ReadAllText(path, Utf8NoBom));
        }

        /// <summary>
        /// Пишет текст в файл атомарной подменой через временный файл с повторами при блокировке системой.
        /// При сбое временный файл удаляется, а прежний файл остаётся нетронутым.
        /// </summary>
        public void ReplaceFile(string path, string text)
        {
            var temporary = path + TemporarySuffix;

            try
            {
                Retry(path, () =>
                {
                    File.WriteAllText(temporary, text, Utf8NoBom);
                    PutInPlace(temporary, path);
                }, "подменён");
            }
            catch
            {
                ForgetTemporary(temporary);
                throw;
            }
        }

        /// <summary>Удаляет файл, если он ещё существует.</summary>
        public void DeleteFile(string path)
        {
            try
            {
                Retry(path, () => File.Delete(path));
            }
            catch (DirectoryNotFoundException)
            {
                return;
            }
        }

        /// <summary>Удаляет каталог вместе с контрольными точками.</summary>
        public void DeleteDirectory(string path)
        {
            Retry(path, () =>
            {
                if (Directory.Exists(path))
                    Directory.Delete(path, true);
            });
        }

        /// <summary>Применяет общую политику повторов к операциям без результата.</summary>
        private void Retry(string path, Action operation, string action = "удалён")
        {
            Retry(path, () =>
            {
                operation();
                return true;
            }, action);
        }

        /// <summary>Ограничивает число попыток и передаёт последнюю ошибку вызывающему коду.</summary>
        private T Retry<T>(string path, Func<T> operation, string action = "прочитан")
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    var result = operation();
                    if (attempt > 1)
                        Debug.LogWarning($"Объект '{path}' {action} с попытки {attempt}.");
                    return result;
                }
                catch (Exception exception) when (attempt < _writeAttempts && IsHeld(exception))
                {
                    if (_retryPauseMilliseconds > 0)
                        Thread.Sleep(_retryPauseMilliseconds);
                }
            }
        }

        /// <summary>
        /// Проверяет корневую папку сохранений и папку контрольных точек и пишет предупреждения
        /// о чужих файлах, папках и брошенных временных файлах, не изменяя их.
        /// </summary>
        public void ReportForeignEntries()
        {
            if (!Directory.Exists(Root))
                return;

            foreach (var path in Directory.GetFiles(Root))
            {
                var name = Path.GetFileName(path);

                if (string.Equals(name, AutosaveFileName, StringComparison.Ordinal)
                    || string.Equals(name, FinalDayStartFileName, StringComparison.Ordinal))
                    continue;

                ReportForeign(path);
            }

            foreach (var path in Directory.GetDirectories(Root))
            {
                var name = Path.GetFileName(path);

                if (string.Equals(name, CheckpointsFolderName, StringComparison.Ordinal))
                    continue;

                ReportForeign(path);
            }

            ReportForeignInCheckpoints();
        }

        /// <summary>
        /// Проверяет папку контрольных точек на чужие и брошенные временные файлы.
        /// </summary>
        private void ReportForeignInCheckpoints()
        {
            var folder = CheckpointsFolder;

            if (!Directory.Exists(folder))
                return;

            foreach (var path in Directory.GetFiles(folder))
            {
                if (!IsValidCheckpointFileName(Path.GetFileName(path)))
                    ReportForeign(path);
            }

            foreach (var path in Directory.GetDirectories(folder))
                ReportForeign(path);
        }

        /// <summary>
        /// Проверяет, соответствует ли имя файла формату допустимой контрольной точки.
        /// </summary>
        private static bool IsValidCheckpointFileName(string fileName)
        {
            if (string.IsNullOrEmpty(fileName) || !fileName.EndsWith(JsonExtension, StringComparison.Ordinal))
                return false;

            var stem = fileName.Substring(0, fileName.Length - JsonExtension.Length);
            return IsValidCheckpointId(stem);
        }

        /// <summary>
        /// Проверяет, входит ли имя в список зарезервированных имён устройств Windows.
        /// </summary>
        private static bool IsReservedWindowsName(string value)
        {
            for (var index = 0; index < ReservedWindowsNames.Length; index++)
                if (string.Equals(value, ReservedWindowsNames[index], StringComparison.Ordinal))
                    return true;

            return false;
        }

        /// <summary>
        /// Ставит временный файл на место целевого: подменой поверх существующего или переносом.
        /// </summary>
        private static void PutInPlace(string temporary, string path)
        {
            if (File.Exists(path))
                File.Replace(temporary, path, null);
            else
                File.Move(temporary, path);
        }

        /// <summary>
        /// Определяет, вызвано ли исключение временной блокировкой файла системой или антивирусом.
        /// </summary>
        private static bool IsHeld(Exception exception)
        {
            if (exception is FileNotFoundException || exception is DirectoryNotFoundException || exception is PathTooLongException || exception is DriveNotFoundException)
                return false;

            return exception is IOException || exception is UnauthorizedAccessException;
        }

        /// <summary>
        /// Убирает временный файл после неудачной записи.
        /// </summary>
        private static void ForgetTemporary(string temporary)
        {
            try
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Временный файл '{temporary}' не удалён: {exception.Message}");
            }
        }

        /// <summary>
        /// Пишет предупреждение о чужом файле, папке или брошенном временном файле.
        /// </summary>
        private static void ReportForeign(string path)
        {
            if (path.EndsWith(TemporarySuffix, StringComparison.Ordinal))
                Debug.LogWarning($"Временный файл '{path}' оставлен оборванной записью: пропущен.");
            else
                Debug.LogWarning($"'{path}' в папке сохранений — чужой файл или папка: пропущен.");
        }
    }
}
