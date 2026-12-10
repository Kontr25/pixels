using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Исполнение плана записи: каждый файл пишется во временный рядом и подменяет старый; удаление — средствами
    /// Unity; опустевшие папки внутри корней загрузки удаляются; в конце — обновление ассетов. Сбой диска —
    /// «сломана таблица» с тем, сколько записано и на каком файле остановлено: повтор допишет остальное.
    /// </summary>
    internal static class FileWriter
    {
        /// <summary>
        /// Окончание временного файла рядом с записываемым.
        /// </summary>
        private const string TemporaryEnding = ".tmp";

        /// <summary>
        /// Исполняет план. Ложь — сбой диска, причина в отчёте.
        /// </summary>
        internal static bool TryApply(FilePlan plan, IReadOnlyList<string> roots, ImportReport report)
        {
            if (!TryWrite(plan, report))
            {
                AssetDatabase.Refresh();
                return false;
            }

            var deleted = TryDelete(plan, report);
            RemoveEmptyFolders(plan.Deletes, roots);
            AssetDatabase.Refresh();
            return deleted;
        }

        /// <summary>
        /// Пишет файлы плана по одному через временный файл.
        /// </summary>
        private static bool TryWrite(FilePlan plan, ImportReport report)
        {
            for (var index = 0; index < plan.Writes.Count; index++)
            {
                var path = plan.Writes[index].Key;

                try
                {
                    Write(path, plan.Writes[index].Value);
                    report.Written++;
                }
                catch (Exception exception)
                {
                    report.Broken(string.Empty, 0,
                        $"записано {report.Written} из {plan.Writes.Count}, остановлено на '{path}': {exception.Message}. " +
                        "Нажмите «Обновить всё» ещё раз");
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Пишет файл: сначала во временный рядом, затем подменяет им старый.
        /// </summary>
        private static void Write(string path, string content)
        {
            var directory = Path.GetDirectoryName(path);

            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            var temporary = path + TemporaryEnding;
            File.WriteAllBytes(temporary, FilePlan.FileEncoding.GetBytes(content));

            if (File.Exists(path))
                File.Replace(temporary, path, null);
            else
                File.Move(temporary, path);
        }

        /// <summary>
        /// Удаляет файлы плана средствами Unity. Ложь — что-то не удалилось, список в отчёте.
        /// </summary>
        private static bool TryDelete(FilePlan plan, ImportReport report)
        {
            if (plan.Deletes.Count == 0)
                return true;

            var failed = new List<string>();
            AssetDatabase.DeleteAssets(plan.Deletes.ToArray(), failed);
            report.Deleted += plan.Deletes.Count - failed.Count;

            if (failed.Count == 0)
                return true;

            report.Broken(string.Empty, 0,
                $"не удалились файлы: {string.Join(", ", failed)}. Нажмите «Обновить всё» ещё раз");
            return false;
        }

        /// <summary>
        /// Удаляет папки, опустевшие после удаления файлов, поднимаясь до корня загрузки (сам корень остаётся).
        /// </summary>
        private static void RemoveEmptyFolders(IReadOnlyList<string> deleted, IReadOnlyList<string> roots)
        {
            for (var index = 0; index < deleted.Count; index++)
            {
                var folder = NarrativePaths.Normalize(Path.GetDirectoryName(deleted[index]));

                while (IsInsideRoot(folder, roots) && Directory.Exists(folder)
                       && !Directory.EnumerateFileSystemEntries(folder).GetEnumerator().MoveNext())
                {
                    AssetDatabase.DeleteAsset(folder);
                    folder = NarrativePaths.Normalize(Path.GetDirectoryName(folder));
                }
            }
        }

        /// <summary>
        /// Лежит ли папка строго внутри одного из корней загрузки.
        /// </summary>
        private static bool IsInsideRoot(string folder, IReadOnlyList<string> roots)
        {
            for (var index = 0; index < roots.Count; index++)
            {
                var root = NarrativePaths.Normalize(roots[index]) + "/";

                if (folder.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }
    }
}
