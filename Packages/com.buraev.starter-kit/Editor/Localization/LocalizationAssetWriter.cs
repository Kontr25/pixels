using System;
using System.Collections.Generic;
using StarterKit.Localization;
using UnityEditor;

namespace StarterKit.Tools
{
    /// <summary>
    /// Запись прочитанных строк таблицы в ассет локализации, одной правкой с отменой: целиком — строки
    /// переписываются; один лист — меняются только строки этого листа. Тексты строки пишутся в порядке языков
    /// ассета. Языки и прочие поля ассета не трогает.
    /// </summary>
    public static class LocalizationAssetWriter
    {
        /// <summary>
        /// Поле списка строк в ассете локализации.
        /// </summary>
        private const string EntriesField = "_entries";

        /// <summary>
        /// Поле ключа в строке.
        /// </summary>
        private const string KeyField = "_key";

        /// <summary>
        /// Поле списка текстов в строке.
        /// </summary>
        private const string TextsField = "_texts";

        /// <summary>
        /// Поле тега языка в тексте.
        /// </summary>
        private const string LanguageField = "_language";

        /// <summary>
        /// Поле самого текста.
        /// </summary>
        private const string TextField = "_text";

        /// <summary>
        /// Переписывает строки ассета строками прочитанной таблицы, если в ней нет ни одной ошибки.
        /// Ложь — ошибки есть, ассет не тронут.
        /// </summary>
        public static bool TryWrite(GameLocalizationAsset asset, LocalizationTable table)
        {
            if (asset == null)
                throw new ArgumentNullException(nameof(asset));

            if (table == null)
                throw new ArgumentNullException(nameof(table));

            if (table.Errors.Count > 0)
                return false;

            Write(asset, table.Rows);
            return true;
        }

        /// <summary>
        /// Меняет в ассете строки одного листа: ключи листа, которые уже есть, переписываются на месте, новые
        /// добавляются в конец, ключи, бывшие в листе при прошлой загрузке и пропавшие из него, убираются.
        /// Если ключи прошлой загрузки известны, ключ листа, который лежит в ассете, но в прошлый раз пришёл
        /// не из этого листа, — повтор с другим листом: ошибка в список, ассет не тронут. Ключи прошлой загрузки
        /// неизвестны (пусто) — уже лежащий в ассете ключ листа просто переписывается. Ложь — в таблице ошибки
        /// или найден повтор, ассет не тронут.
        /// </summary>
        public static bool TryReplaceSheet(
            GameLocalizationAsset asset,
            LocalizationTable table,
            IReadOnlyList<string> loadedKeys,
            List<string> errors,
            out LocalizationSheetChange change)
        {
            if (asset == null)
                throw new ArgumentNullException(nameof(asset));

            if (table == null)
                throw new ArgumentNullException(nameof(table));

            if (errors == null)
                throw new ArgumentNullException(nameof(errors));

            change = default;

            if (table.Errors.Count > 0)
                return false;

            var previous = loadedKeys != null ? new HashSet<string>(loadedKeys, StringComparer.Ordinal) : null;
            var fresh = new HashSet<string>(StringComparer.Ordinal);

            for (var index = 0; index < table.Rows.Count; index++)
                fresh.Add(table.Rows[index].Key);

            if (previous != null && !TryCheckForeign(asset, table.Rows, previous, errors))
                return false;

            var serialized = new SerializedObject(asset);
            var entries = serialized.FindProperty(EntriesField);

            if (entries == null)
                throw new InvalidOperationException(
                    $"Ассет локализации '{asset.name}': нет поля '{EntriesField}' — строки записать некуда.");

            var removed = RemoveDropped(entries, previous, fresh);
            var replaced = 0;
            var added = 0;

            for (var index = 0; index < table.Rows.Count; index++)
            {
                var row = table.Rows[index];
                var position = IndexOf(entries, row.Key);

                if (position >= 0)
                {
                    replaced++;
                }
                else
                {
                    position = entries.arraySize;
                    entries.arraySize++;
                    added++;
                }

                WriteEntry(asset.Languages, entries.GetArrayElementAtIndex(position), row);
            }

            serialized.ApplyModifiedProperties();
            change = new LocalizationSheetChange(replaced, added, removed);
            return true;
        }

        /// <summary>
        /// Ищет ключи листа, которые уже лежат в ассете, но в прошлый раз пришли не из этого листа: это повтор
        /// с другим листом. Нашёл — ошибки в список и ложь.
        /// </summary>
        private static bool TryCheckForeign(
            GameLocalizationAsset asset,
            IReadOnlyList<LocalizationTableRow> rows,
            HashSet<string> previous,
            List<string> errors)
        {
            var inAsset = new HashSet<string>(StringComparer.Ordinal);

            for (var index = 0; index < asset.Entries.Count; index++)
                if (asset.Entries[index] != null)
                    inAsset.Add(asset.Entries[index].Key);

            var found = false;

            for (var index = 0; index < rows.Count; index++)
            {
                var row = rows[index];

                if (!inAsset.Contains(row.Key) || previous.Contains(row.Key))
                    continue;

                errors.Add($"{row.Where}: ключ '{row.Key}' уже есть в другом листе");
                found = true;
            }

            return !found;
        }

        /// <summary>
        /// Убирает из ассета ключи, которые были в листе при прошлой загрузке и пропали из него. Ключи прошлой
        /// загрузки неизвестны — ничего не убирает. Возвращает, сколько убрано.
        /// </summary>
        private static int RemoveDropped(SerializedProperty entries, HashSet<string> previous, HashSet<string> fresh)
        {
            if (previous == null)
                return 0;

            var removed = 0;

            for (var index = entries.arraySize - 1; index >= 0; index--)
            {
                var key = entries.GetArrayElementAtIndex(index).FindPropertyRelative(KeyField).stringValue;

                if (!previous.Contains(key) || fresh.Contains(key))
                    continue;

                entries.DeleteArrayElementAtIndex(index);
                removed++;
            }

            return removed;
        }

        /// <summary>
        /// Возвращает место строки с ключом в списке строк ассета или −1.
        /// </summary>
        private static int IndexOf(SerializedProperty entries, string key)
        {
            for (var index = 0; index < entries.arraySize; index++)
                if (string.Equals(
                        entries.GetArrayElementAtIndex(index).FindPropertyRelative(KeyField).stringValue,
                        key,
                        StringComparison.Ordinal))
                    return index;

            return -1;
        }

        /// <summary>
        /// Переписывает строки ассета прочитанными строками таблицы.
        /// </summary>
        private static void Write(GameLocalizationAsset asset, IReadOnlyList<LocalizationTableRow> rows)
        {
            var serialized = new SerializedObject(asset);
            var entries = serialized.FindProperty(EntriesField);

            if (entries == null)
                throw new InvalidOperationException(
                    $"Ассет локализации '{asset.name}': нет поля '{EntriesField}' — строки записать некуда.");

            entries.arraySize = rows.Count;

            for (var index = 0; index < rows.Count; index++)
                WriteEntry(asset.Languages, entries.GetArrayElementAtIndex(index), rows[index]);

            serialized.ApplyModifiedProperties();
        }

        /// <summary>
        /// Пишет одну строку: ключ и тексты на языках, у которых есть перевод.
        /// </summary>
        private static void WriteEntry(
            IReadOnlyList<LocalizationLanguage> languages,
            SerializedProperty entry,
            LocalizationTableRow row)
        {
            entry.FindPropertyRelative(KeyField).stringValue = row.Key;

            var texts = entry.FindPropertyRelative(TextsField);
            texts.arraySize = 0;

            for (var index = 0; index < languages.Count; index++)
            {
                var tag = languages[index].Tag;

                if (!row.Texts.TryGetValue(tag, out var text))
                    continue;

                texts.arraySize++;
                var pair = texts.GetArrayElementAtIndex(texts.arraySize - 1);
                pair.FindPropertyRelative(LanguageField).stringValue = tag;
                pair.FindPropertyRelative(TextField).stringValue = text;
            }
        }
    }
}
