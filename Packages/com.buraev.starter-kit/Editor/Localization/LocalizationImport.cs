using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using StarterKit.Localization;
using UnityEditor;
using UnityEngine;

namespace StarterKit.Tools
{
    /// <summary>
    /// Загрузка таблицы игры в ассет локализации: проверяет настройку до сети, качает листы, читает и проверяет
    /// их и только если всё скачалось и ошибок нет — пишет строки в ассет одной правкой и сохраняет. Целиком —
    /// все листы, строки ассета переписываются; один лист — меняются только его строки, удалённые из листа
    /// ключи убираются, повтор ключа с другим листом — ошибка. Иначе ассет не меняется вовсе, каждая причина —
    /// в консоли. После удачной загрузки настройка запоминает ключи каждого прочитанного листа.
    /// Только для редактора.
    /// </summary>
    internal static class LocalizationImport
    {
        /// <summary>
        /// Префикс сообщений загрузки: по нему записи находятся в консоли.
        /// </summary>
        private const string Prefix = "[Таблица игры] ";

        /// <summary>
        /// Название правки для отмены: всё нажатие кнопки отменяется одним Ctrl+Z.
        /// </summary>
        private const string UndoName = "Таблица игры";

        /// <summary>
        /// Проводит загрузку всех листов: настройка, скачивание, чтение, запись и итог в консоли.
        /// </summary>
        internal static async Task Run(LocalizationSheetSettings settings)
        {
            if (settings == null)
                throw new ArgumentNullException(nameof(settings));

            var sheets = settings.Sheets;
            var all = new List<int>();

            for (var index = 0; index < sheets.Count; index++)
                all.Add(index);

            if (sheets.Count == 0)
            {
                Debug.LogError($"{Prefix}в настройке нет ни одного листа — ассет не изменён.", settings);
                return;
            }

            if (!TryCheckSettings(settings, all, out var urls))
                return;

            var asset = settings.Asset;
            var table = new LocalizationTable(asset.Languages, asset.SourceLanguage);

            for (var index = 0; index < sheets.Count; index++)
                await ReadSheet(settings, table, sheets[index], urls[index]);

            LogWarnings(settings, table);

            if (!TryWrite(asset, table))
            {
                LogErrors(settings, asset, table.Errors);
                return;
            }

            for (var index = 0; index < sheets.Count; index++)
                settings.RememberKeys(sheets[index].SheetNumber, KeysOf(table, sheets[index].Label));

            Debug.Log(
                $"{Prefix}ассет '{asset.name}' обновлён: ключей {table.Rows.Count}, без перевода {table.UntranslatedKeys}, "
                + $"листов прочитано {table.SheetsRead}, строк без ключа пропущено {table.SkippedRows}.",
                asset);
        }

        /// <summary>
        /// Проводит загрузку одного листа: настройка, скачивание, чтение, замена строк листа в ассете и итог
        /// в консоли. Лист ещё ни разу не загружался — ключи, удалённые из него раньше, в ассете остаются,
        /// и о повторе с другими листами загрузка не узнает: об этом предупреждение.
        /// </summary>
        internal static async Task RunSheet(LocalizationSheetSettings settings, int sheetIndex)
        {
            if (settings == null)
                throw new ArgumentNullException(nameof(settings));

            if (sheetIndex < 0 || sheetIndex >= settings.Sheets.Count)
            {
                Debug.LogError($"{Prefix}листа №{sheetIndex + 1} в настройке нет — ассет не изменён.", settings);
                return;
            }

            if (!TryCheckSettings(settings, new[] { sheetIndex }, out var urls))
                return;

            var asset = settings.Asset;
            var sheet = settings.Sheets[sheetIndex];
            var table = new LocalizationTable(asset.Languages, asset.SourceLanguage);
            await ReadSheet(settings, table, sheet, urls[0]);
            LogWarnings(settings, table);

            var loadedKeys = settings.LoadedKeysOf(sheet.SheetNumber);
            var errors = new List<string>(table.Errors);
            LocalizationSheetChange change = default;
            var group = Undo.GetCurrentGroup();

            if (errors.Count == 0 && !LocalizationAssetWriter.TryReplaceSheet(asset, table, loadedKeys, errors, out change))
                errors.Add($"{sheet.Label}: строки листа не записаны");

            if (errors.Count > 0)
            {
                LogErrors(settings, asset, errors);
                return;
            }

            Undo.SetCurrentGroupName(UndoName);
            Undo.CollapseUndoOperations(group);
            AssetDatabase.SaveAssetIfDirty(asset);
            settings.RememberKeys(sheet.SheetNumber, KeysOf(table, sheet.Label));

            if (loadedKeys == null)
                Debug.LogWarning(
                    $"{Prefix}{sheet.Label} обновлён впервые по одному: ключи, удалённые из него раньше, остались в ассете, "
                    + "а повтор ключа с другими листами не проверен. Один раз нажми общее «Обновить».",
                    settings);

            Debug.Log(
                $"{Prefix}{sheet.Label}: ассет '{asset.name}' обновлён — заменено {change.Replaced}, добавлено {change.Added}, "
                + $"убрано {change.Removed}, без перевода {table.UntranslatedKeys}.",
                asset);
        }

        /// <summary>
        /// Пишет предупреждения чтения в консоль.
        /// </summary>
        private static void LogWarnings(LocalizationSheetSettings settings, LocalizationTable table)
        {
            for (var index = 0; index < table.Warnings.Count; index++)
                Debug.LogWarning(Prefix + table.Warnings[index], settings);
        }

        /// <summary>
        /// Пишет ошибки в консоль и итог: ассет не изменён.
        /// </summary>
        private static void LogErrors(LocalizationSheetSettings settings, GameLocalizationAsset asset, IReadOnlyList<string> errors)
        {
            for (var index = 0; index < errors.Count; index++)
                Debug.LogError(Prefix + errors[index], settings);

            Debug.LogError($"{Prefix}ошибок: {errors.Count} — ассет локализации '{asset.name}' не изменён.", settings);
        }

        /// <summary>
        /// Собирает ключи строк, прочитанных из листа с этой подписью.
        /// </summary>
        private static List<string> KeysOf(LocalizationTable table, string label)
        {
            var keys = new List<string>();

            for (var index = 0; index < table.Rows.Count; index++)
                if (string.Equals(table.Rows[index].Sheet, label, StringComparison.Ordinal))
                    keys.Add(table.Rows[index].Key);

            return keys;
        }

        /// <summary>
        /// Проверяет настройку до любой сети: ассет задан, языки годны и для каждого названного листа складывается
        /// ссылка. Ложь — поломки в консоли, ничего не меняется. Ссылки — в порядке названных листов.
        /// </summary>
        private static bool TryCheckSettings(
            LocalizationSheetSettings settings,
            IReadOnlyList<int> sheetIndices,
            out List<string> urls)
        {
            var problems = new List<string>();
            urls = new List<string>();

            CheckAsset(settings.Asset, problems);

            for (var position = 0; position < sheetIndices.Count; position++)
            {
                var index = sheetIndices[position];
                var sheet = settings.Sheets[index];

                if (sheet == null)
                {
                    problems.Add($"лист №{index + 1}: пустая строка списка");
                    continue;
                }

                if (SheetUrl.TryBuild(sheet.DocumentIdOr(settings.SheetId), sheet.SheetNumber, out var url, out var refusal))
                    urls.Add(url);
                else
                    problems.Add($"{sheet.Label}: {refusal}");
            }

            for (var index = 0; index < problems.Count; index++)
                Debug.LogError($"{Prefix}{problems[index]} — ассет не изменён.", settings);

            return problems.Count == 0;
        }

        /// <summary>
        /// Проверяет ассет: задан, языки есть, у каждого тег и заголовок столбца, исходный язык в списке.
        /// </summary>
        private static void CheckAsset(GameLocalizationAsset asset, List<string> problems)
        {
            if (asset == null)
            {
                problems.Add("не задан ассет локализации");
                return;
            }

            var languages = asset.Languages;

            if (languages.Count == 0)
                problems.Add($"в ассете '{asset.name}' нет ни одного языка");

            for (var index = 0; index < languages.Count; index++)
            {
                var language = languages[index];

                if (language == null || string.IsNullOrWhiteSpace(language.Tag) || string.IsNullOrWhiteSpace(language.Column))
                    problems.Add($"в ассете '{asset.name}' у языка №{index + 1} не задан тег или заголовок столбца");
            }

            if (asset.FindLanguage(asset.SourceLanguage) == null)
                problems.Add($"исходного языка '{asset.SourceLanguage}' нет в списке языков ассета '{asset.name}'");
        }

        /// <summary>
        /// Качает и читает один лист по его устройству (столбец ключа, приставка, пропуск строк без текста).
        /// Не скачался — ошибка в таблице: ассет не изменится.
        /// </summary>
        private static async Task ReadSheet(
            LocalizationSheetSettings settings,
            LocalizationTable table,
            LocalizationSheet sheet,
            string url)
        {
            var label = sheet.Label;
            string text;

            try
            {
                text = await Download(url, settings.TimeoutSeconds);
            }
            catch (OperationCanceledException)
            {
                table.AddFailure(label, $"лист не ответил за {settings.TimeoutSeconds} секунд");
                return;
            }
            catch (Exception exception)
            {
                table.AddFailure(
                    label,
                    $"лист не удалось скачать: {exception.Message}. Проверь номер листа и что таблица открыта "
                    + "на чтение по ссылке");
                return;
            }

            table.ReadSheet(sheet, text);
        }

        /// <summary>
        /// Скачивает лист таблицы как текст. Не ответили за отведённый срок — отмена запроса.
        /// </summary>
        private static async Task<string> Download(string url, int seconds)
        {
            using (var client = new HttpClient())
            {
                client.Timeout = TimeSpan.FromSeconds(seconds);
                var response = await client.GetAsync(url);
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsStringAsync();
            }
        }

        /// <summary>
        /// Переписывает строки ассета одной правкой для отмены и сохраняет ассет. Ложь — в таблице ошибки,
        /// ассет не тронут.
        /// </summary>
        private static bool TryWrite(GameLocalizationAsset asset, LocalizationTable table)
        {
            var group = Undo.GetCurrentGroup();

            if (!LocalizationAssetWriter.TryWrite(asset, table))
                return false;

            Undo.SetCurrentGroupName(UndoName);
            Undo.CollapseUndoOperations(group);
            AssetDatabase.SaveAssetIfDirty(asset);
            return true;
        }
    }
}
