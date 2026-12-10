using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Загрузка таблицы нарратива: проверка настройки до сети → скачивание листов по очереди → разбор строк
    /// и сверка ключей между листами → сборка сцен и переводов в памяти → разбор каждой сцены Naninovel →
    /// есть «сломана таблица» — ничего не меняется, все причины в консоли; иначе запись изменившихся файлов,
    /// удаление лишних, память листов и одна сводка итога.
    /// </summary>
    internal static class NarrativeImport
    {
        /// <summary>
        /// Заголовок полосы прогресса редактора.
        /// </summary>
        private const string ProgressTitle = "Таблица нарратива";

        /// <summary>
        /// «Обновить всё»: все листы; удаляется всё в папке сцен и в переводах языков из списка, чего нет в таблице.
        /// </summary>
        internal static async Task RunAll(NarrativeSheetSettings settings)
        {
            var report = new ImportReport();
            SettingsCheck.Collect(settings, report);

            if (Stopped(settings, report))
                return;

            var data = await Download(settings, settings.Sheets, report);

            if (Stopped(settings, report))
                return;

            FinishAll(settings, data, NaninovelCast.FromProject(), report);
        }

        /// <summary>
        /// Доводит «Обновить всё» после скачивания: сборка и проверки, запись и удаление, память листов, итог.
        /// Ложь — загрузка остановлена или прервана, причины в консоли.
        /// </summary>
        internal static bool FinishAll(
            NarrativeSheetSettings settings,
            IReadOnlyList<KeyValuePair<NarrativeSheet, string>> data,
            NaninovelCast cast,
            ImportReport report)
        {
            var scenes = Build(settings, data, cast, null, report);

            if (Stopped(settings, report))
                return false;

            var all = new List<NarrativeScene>();

            for (var index = 0; index < scenes.Count; index++)
                all.AddRange(scenes[index]);

            WarnExtraLanguages(settings, report);
            var plan = FilePlan.ForAll(all, settings.ScenesFolder, settings.TranslationsFolder, TranslationTags(settings));

            if (!Apply(settings, plan, report))
                return false;

            for (var index = 0; index < data.Count; index++)
                Remember(settings, data[index].Key, scenes[index]);

            report.LogMessages(settings);
            report.LogSummary(settings);
            return true;
        }

        /// <summary>
        /// «Обновить лист»: один лист; удаляются только его сцены прошлой загрузки, пропавшие из листа,
        /// повтор ключей сверяется с ключами остальных листов прошлой загрузки.
        /// </summary>
        internal static async Task RunSheet(NarrativeSheetSettings settings, int sheetIndex)
        {
            var report = new ImportReport();

            if (sheetIndex < 0 || sheetIndex >= settings.Sheets.Count)
            {
                report.Broken(string.Empty, 0, $"листа №{sheetIndex + 1} в настройке нет");
                Stopped(settings, report);
                return;
            }

            SettingsCheck.Collect(settings, report);

            if (Stopped(settings, report))
                return;

            var sheet = settings.Sheets[sheetIndex];
            var data = await Download(settings, new[] { sheet }, report);

            if (Stopped(settings, report))
                return;

            FinishSheet(settings, data[0], NaninovelCast.FromProject(), report);
        }

        /// <summary>
        /// Доводит «Обновить лист» после скачивания: сборка и проверки, запись и удаление пропавших сцен листа,
        /// память листа, итог. Ложь — загрузка остановлена или прервана, причины в консоли.
        /// </summary>
        internal static bool FinishSheet(
            NarrativeSheetSettings settings,
            KeyValuePair<NarrativeSheet, string> data,
            NaninovelCast cast,
            ImportReport report)
        {
            var sheet = data.Key;
            var built = Build(settings, new[] { data }, cast, OtherKeys(settings, sheet), report);

            if (Stopped(settings, report))
                return false;

            var scenes = built[0];
            WarnExtraLanguages(settings, report);
            var plan = FilePlan.ForSheet(
                scenes, sheet.LoadedScenes, settings.ScenesFolder, settings.TranslationsFolder, TranslationTags(settings));

            if (!sheet.LoadedOnce)
                report.Add(ImportMessageKind.Warning, sheet.Label, 0,
                    "лист обновлён впервые по одному: его сцены, удалённые раньше, не удалены, а повтор ключей с другими " +
                    "листами проверен только по их прошлой загрузке. Один раз нажмите «Обновить всё»");

            if (!Apply(settings, plan, report))
                return false;

            Remember(settings, sheet, scenes);
            report.LogMessages(settings);
            report.LogSummary(settings);
            return true;
        }

        /// <summary>
        /// Собирает сцены листов в памяти и проверяет их Naninovel: по списку сцен на каждый лист в его порядке.
        /// Прочитанные строки поломаны — сцены не собираются, причины в отчёте.
        /// </summary>
        internal static List<List<NarrativeScene>> Build(
            NarrativeSheetSettings settings,
            IReadOnlyList<KeyValuePair<NarrativeSheet, string>> data,
            NaninovelCast cast,
            IReadOnlyDictionary<string, string> otherKeys,
            ImportReport report)
        {
            var reader = new RowReader(settings, report, otherKeys);
            var rows = new List<List<NarrativeRow>>();

            for (var index = 0; index < data.Count; index++)
            {
                if (SheetTable.TryRead(data[index].Key, data[index].Value, settings, report, out var sheetRows))
                    report.Sheets++;

                rows.Add(reader.Read(sheetRows));
            }

            var scenes = new List<List<NarrativeScene>>();

            if (report.IsBroken)
                return scenes;

            var builder = new SceneBuilder(settings, cast, report);

            for (var index = 0; index < rows.Count; index++)
            {
                var sheetScenes = builder.Build(rows[index]);

                for (var scene = 0; scene < sheetScenes.Count; scene++)
                    SceneCompileCheck.Check(sheetScenes[scene], report);

                scenes.Add(sheetScenes);
            }

            return scenes;
        }

        /// <summary>
        /// Качает листы по очереди с полосой прогресса. Не скачался — «сломана таблица» с листом и причиной.
        /// </summary>
        private static async Task<List<KeyValuePair<NarrativeSheet, string>>> Download(
            NarrativeSheetSettings settings,
            IReadOnlyList<NarrativeSheet> sheets,
            ImportReport report)
        {
            var data = new List<KeyValuePair<NarrativeSheet, string>>();

            try
            {
                for (var index = 0; index < sheets.Count; index++)
                {
                    var sheet = sheets[index];
                    EditorUtility.DisplayProgressBar(
                        ProgressTitle, $"Скачивание: {sheet.Label} ({index + 1} из {sheets.Count})", (float)index / sheets.Count);
                    var url = SheetLink.Download(settings.DocumentId, sheet.SheetNumber);
                    var (ok, text, refusal) = await SheetDownload.TryLoad(url, settings.TimeoutSeconds);

                    if (ok)
                        data.Add(new KeyValuePair<NarrativeSheet, string>(sheet, text));
                    else
                        report.Broken(sheet.Label, 0, refusal);
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            return data;
        }

        /// <summary>
        /// Исполняет план записи. Сбой — причины в консоли, память листов не меняется.
        /// </summary>
        private static bool Apply(NarrativeSheetSettings settings, FilePlan plan, ImportReport report)
        {
            var roots = new List<string> { settings.ScenesFolder };
            var tags = TranslationTags(settings);

            for (var index = 0; index < tags.Count; index++)
                roots.Add(NarrativePaths.TranslationRoot(settings.TranslationsFolder, tags[index]));

            if (FileWriter.TryApply(plan, roots, report))
                return true;

            report.LogMessages(settings);
            Debug.LogError(
                $"{ImportReport.Prefix}Загрузка прервана на записи: записано {report.Written}, удалено {report.Deleted}; " +
                "память листов не обновлена.",
                settings);
            return false;
        }

        /// <summary>
        /// Остановлена ли загрузка «сломанной таблицей»: если да — все причины и итог «ничего не изменено» в консоли.
        /// </summary>
        private static bool Stopped(NarrativeSheetSettings settings, ImportReport report)
        {
            if (!report.IsBroken)
                return false;

            report.LogMessages(settings);
            report.LogStopped(settings);
            return true;
        }

        /// <summary>
        /// Запоминает в листе его сцены и ключи этой загрузки.
        /// </summary>
        private static void Remember(NarrativeSheetSettings settings, NarrativeSheet sheet, IReadOnlyList<NarrativeScene> scenes)
        {
            var scripts = new List<string>();
            var keys = new List<string>();

            for (var index = 0; index < scenes.Count; index++)
            {
                scripts.Add(scenes[index].Script);
                keys.AddRange(scenes[index].Keys);
            }

            settings.Remember(sheet, scripts, keys);
        }

        /// <summary>
        /// Собирает ключи остальных листов прошлой загрузки: ключ → где он был.
        /// </summary>
        private static Dictionary<string, string> OtherKeys(NarrativeSheetSettings settings, NarrativeSheet sheet)
        {
            var keys = new Dictionary<string, string>(StringComparer.Ordinal);

            for (var index = 0; index < settings.Sheets.Count; index++)
            {
                var other = settings.Sheets[index];

                if (other == sheet)
                    continue;

                for (var key = 0; key < other.LoadedKeys.Count; key++)
                    keys[other.LoadedKeys[key]] = $"{other.Label}, прошлая загрузка";
            }

            return keys;
        }

        /// <summary>
        /// Возвращает теги неисходных языков: на них пишутся переводы.
        /// </summary>
        private static List<string> TranslationTags(NarrativeSheetSettings settings)
        {
            var tags = new List<string>();

            for (var index = 0; index < settings.Languages.Count; index++)
                if (!settings.Languages[index].IsSource)
                    tags.Add(settings.Languages[index].Tag);

            return tags;
        }

        /// <summary>
        /// Предупреждает о каждой папке языка в папке переводов, которого нет в списке: её загрузка не трогает.
        /// </summary>
        private static void WarnExtraLanguages(NarrativeSheetSettings settings, ImportReport report)
        {
            var tags = new List<string>();

            for (var index = 0; index < settings.Languages.Count; index++)
                tags.Add(settings.Languages[index].Tag);

            var extra = FilePlan.ExtraLanguages(settings.TranslationsFolder, tags);

            for (var index = 0; index < extra.Count; index++)
                report.Add(ImportMessageKind.Warning, string.Empty, 0,
                    $"лишний язык {extra[index]}: его нет в списке языков, папка переводов не тронута");
        }
    }
}
