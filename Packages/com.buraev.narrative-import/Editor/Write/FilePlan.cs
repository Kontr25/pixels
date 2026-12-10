using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Naninovel;
using Naninovel.ManagedText;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// План записи загрузки: какие файлы записать (только те, содержимое которых изменилось) и какие удалить.
    /// «Обновить всё» удаляет каждую сцену в папке сцен и каждый перевод языков из списка, которых нет в таблице;
    /// «Обновить лист» — только сцены листа из прошлой загрузки, пропавшие из него, и их переводы.
    /// Ничего не пишет: только читает диск и считает.
    /// </summary>
    internal sealed class FilePlan
    {
        /// <summary>
        /// Кодировка файлов: UTF-8 без метки порядка байтов.
        /// </summary>
        internal static readonly Encoding FileEncoding = new UTF8Encoding(false);

        /// <summary>
        /// Шапка файла перевода; подставляется папка листа.
        /// </summary>
        private const string HeaderFormat = "Собрано из таблицы нарратива, лист {0}. Руками не править — перезапишется.";

        /// <summary>
        /// Файлы, которые нужно записать: путь → содержимое.
        /// </summary>
        public List<KeyValuePair<string, string>> Writes { get; } = new List<KeyValuePair<string, string>>();

        /// <summary>
        /// Файлы, которые нужно удалить.
        /// </summary>
        public List<string> Deletes { get; } = new List<string>();

        /// <summary>
        /// Сколько файлов загрузки уже на диске такие же и не пишутся.
        /// </summary>
        public int Unchanged { get; private set; }

        /// <summary>
        /// Строит план «Обновить всё»: изменившиеся файлы и всё в папке сцен и в переводах языков, чего нет в таблице.
        /// </summary>
        internal static FilePlan ForAll(
            IReadOnlyList<NarrativeScene> scenes,
            string scenesFolder,
            string translationsFolder,
            IReadOnlyList<string> tags)
        {
            var plan = new FilePlan();
            var desired = Desired(scenes, scenesFolder, translationsFolder, tags);
            plan.AddChanged(desired);
            plan.AddExtra(desired, scenesFolder, NarrativePaths.SceneExtension);

            for (var index = 0; index < tags.Count; index++)
                plan.AddExtra(desired, NarrativePaths.TranslationRoot(translationsFolder, tags[index]), NarrativePaths.TranslationExtension);

            return plan;
        }

        /// <summary>
        /// Строит план «Обновить лист»: изменившиеся файлы листа и сцены листа из прошлой загрузки, пропавшие
        /// из него, с их переводами.
        /// </summary>
        internal static FilePlan ForSheet(
            IReadOnlyList<NarrativeScene> scenes,
            IReadOnlyList<string> loadedScripts,
            string scenesFolder,
            string translationsFolder,
            IReadOnlyList<string> tags)
        {
            var plan = new FilePlan();
            var desired = Desired(scenes, scenesFolder, translationsFolder, tags);
            plan.AddChanged(desired);

            for (var index = 0; index < loadedScripts.Count; index++)
            {
                plan.AddGone(desired, NarrativePaths.SceneFile(scenesFolder, loadedScripts[index]));

                for (var tag = 0; tag < tags.Count; tag++)
                    plan.AddGone(desired, NarrativePaths.TranslationFile(translationsFolder, tags[tag], loadedScripts[index]));
            }

            return plan;
        }

        /// <summary>
        /// Возвращает папки языков в папке переводов, которых нет в списке языков (кроме исходного).
        /// </summary>
        internal static List<string> ExtraLanguages(string translationsFolder, IReadOnlyCollection<string> allTags)
        {
            var extra = new List<string>();
            var root = NarrativePaths.Normalize(translationsFolder);

            if (!Directory.Exists(root))
                return extra;

            var known = new HashSet<string>(allTags, StringComparer.Ordinal);

            foreach (var directory in Directory.GetDirectories(root))
            {
                var name = Path.GetFileName(directory);

                if (!known.Contains(name))
                    extra.Add(name);
            }

            extra.Sort(StringComparer.Ordinal);
            return extra;
        }

        /// <summary>
        /// Возвращает текст файла перевода сцены: документ перевода Naninovel «ключ → текст».
        /// </summary>
        internal static string TranslationText(NarrativeScene scene, string tag)
        {
            var records = new List<ManagedTextRecord>();
            var pairs = scene.Translations[tag];

            for (var index = 0; index < pairs.Count; index++)
                records.Add(new ManagedTextRecord(pairs[index].Key, pairs[index].Value, string.Empty));

            var document = new ManagedTextDocument(records, string.Format(HeaderFormat, scene.Sheet.Folder));
            return ManagedTextUtils.SerializeMultiline(document).Replace("\r\n", "\n");
        }

        /// <summary>
        /// Собирает файлы загрузки: сцены и переводы на каждый язык из списка; путь → содержимое.
        /// </summary>
        private static Dictionary<string, string> Desired(
            IReadOnlyList<NarrativeScene> scenes,
            string scenesFolder,
            string translationsFolder,
            IReadOnlyList<string> tags)
        {
            var desired = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            for (var index = 0; index < scenes.Count; index++)
            {
                var scene = scenes[index];
                desired[NarrativePaths.SceneFile(scenesFolder, scene.Script)] = scene.Text;

                for (var tag = 0; tag < tags.Count; tag++)
                    desired[NarrativePaths.TranslationFile(translationsFolder, tags[tag], scene.Script)] =
                        TranslationText(scene, tags[tag]);
            }

            return desired;
        }

        /// <summary>
        /// Добавляет в запись файлы, которых нет на диске или чьё содержимое побайтно другое.
        /// </summary>
        private void AddChanged(Dictionary<string, string> desired)
        {
            foreach (var pair in desired)
            {
                if (File.Exists(pair.Key) && SameBytes(File.ReadAllBytes(pair.Key), FileEncoding.GetBytes(pair.Value)))
                {
                    Unchanged++;
                    continue;
                }

                Writes.Add(pair);
            }
        }

        /// <summary>
        /// Добавляет в удаление файлы с этим расширением в папке и её подпапках, которых нет среди файлов загрузки.
        /// </summary>
        private void AddExtra(Dictionary<string, string> desired, string folder, string extension)
        {
            var root = NarrativePaths.Normalize(folder);

            if (!Directory.Exists(root))
                return;

            foreach (var file in Directory.GetFiles(root, "*" + extension, SearchOption.AllDirectories))
            {
                var path = NarrativePaths.Normalize(file);

                if (path.EndsWith(extension, StringComparison.OrdinalIgnoreCase) && !desired.ContainsKey(path))
                    Deletes.Add(path);
            }
        }

        /// <summary>
        /// Добавляет в удаление файл, если он есть на диске и его нет среди файлов загрузки.
        /// </summary>
        private void AddGone(Dictionary<string, string> desired, string path)
        {
            if (File.Exists(path) && !desired.ContainsKey(path) && !Deletes.Contains(path))
                Deletes.Add(path);
        }

        /// <summary>
        /// Совпадают ли два набора байтов.
        /// </summary>
        private static bool SameBytes(byte[] first, byte[] second)
        {
            if (first.Length != second.Length)
                return false;

            for (var index = 0; index < first.Length; index++)
                if (first[index] != second[index])
                    return false;

            return true;
        }
    }
}
