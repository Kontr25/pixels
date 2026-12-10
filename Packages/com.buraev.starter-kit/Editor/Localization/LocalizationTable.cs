using System;
using System.Collections.Generic;
using StarterKit.Localization;

namespace StarterKit.Tools
{
    /// <summary>
    /// Чтение листов таблицы игры в строки ассета локализации с проверками. Столбцы находятся по заголовкам
    /// первой строки: столбец ключа листа (по умолчанию «KEY») и заголовки языков; их порядок и лишние столбцы
    /// значения не имеют. Ключ — приставка листа и значение ячейки. Строка с пустым ключом — заголовок раздела,
    /// она пропускается молча; так же пропускается строка без текста на листе, где это включено. Ошибки — ключ
    /// с пробелом по краям или переводом строки, повтор ключа (с местом обоих), нет текста исходного языка,
    /// подстановки перевода не те, что у исходного текста, лист без нужного столбца или не скачанный.
    /// Нет перевода — предупреждение. Про сеть и про ассет ничего не знает: только разбирает и проверяет.
    /// </summary>
    public sealed class LocalizationTable
    {
        /// <summary>
        /// Языки ассета: их столбцы ищутся в каждом листе.
        /// </summary>
        private readonly IReadOnlyList<LocalizationLanguage> _languages;

        /// <summary>
        /// Тег исходного языка.
        /// </summary>
        private readonly string _sourceLanguage;

        /// <summary>
        /// Прочитанные строки в порядке листов и строк.
        /// </summary>
        private readonly List<LocalizationTableRow> _rows = new List<LocalizationTableRow>();

        /// <summary>
        /// Прочитанные строки по ключу: для поиска повторов между листами.
        /// </summary>
        private readonly Dictionary<string, LocalizationTableRow> _byKey =
            new Dictionary<string, LocalizationTableRow>(StringComparer.Ordinal);

        /// <summary>
        /// Ошибки: хоть одна — ассет не меняется.
        /// </summary>
        private readonly List<string> _errors = new List<string>();

        /// <summary>
        /// Предупреждения: ассет меняется, нехватка названа.
        /// </summary>
        private readonly List<string> _warnings = new List<string>();

        /// <summary>
        /// Создаёт чтение под языки ассета и его исходный язык.
        /// </summary>
        public LocalizationTable(IReadOnlyList<LocalizationLanguage> languages, string sourceLanguage)
        {
            _languages = languages ?? throw new ArgumentNullException(nameof(languages));
            _sourceLanguage = sourceLanguage;
        }

        /// <summary>
        /// Прочитанные строки в порядке листов.
        /// </summary>
        public IReadOnlyList<LocalizationTableRow> Rows => _rows;

        /// <summary>
        /// Ошибки чтения.
        /// </summary>
        public IReadOnlyList<string> Errors => _errors;

        /// <summary>
        /// Предупреждения чтения.
        /// </summary>
        public IReadOnlyList<string> Warnings => _warnings;

        /// <summary>
        /// Сколько листов прочитано целиком.
        /// </summary>
        public int SheetsRead { get; private set; }

        /// <summary>
        /// Сколько строк с пустым ключом пропущено.
        /// </summary>
        public int SkippedRows { get; private set; }

        /// <summary>
        /// Сколько ключей без перевода хотя бы на один язык.
        /// </summary>
        public int UntranslatedKeys { get; private set; }

        /// <summary>
        /// Записывает, что лист не скачан: это ошибка, ассет не изменится.
        /// </summary>
        public void AddFailure(string sheet, string reason)
        {
            _errors.Add($"{sheet}: {reason}");
        }

        /// <summary>
        /// Читает один лист в виде текста CSV по его устройству: находит столбцы по заголовкам (ключ — из столбца
        /// листа, по умолчанию «KEY») и проходит строки. Нет нужного столбца — ошибка, строки листа не читаются.
        /// </summary>
        public void ReadSheet(LocalizationSheet sheet, string csv)
        {
            var label = sheet.Label;
            var rows = CsvTable.Parse(csv);

            if (rows.Count == 0)
            {
                _errors.Add($"{label}: лист пуст — нет строки заголовков");
                return;
            }

            if (!TryFindColumns(label, sheet.KeyColumn, rows[0], out var keyColumn, out var languageColumns))
                return;

            for (var index = 1; index < rows.Count; index++)
                ReadRow(sheet, index + 1, rows[index], keyColumn, languageColumns);

            SheetsRead++;
        }

        /// <summary>
        /// Находит по заголовкам столбец ключа и столбец каждого языка. Нет столбца или он повторяется — ошибка.
        /// </summary>
        private bool TryFindColumns(
            string sheet,
            string keyHeader,
            string[] header,
            out int keyColumn,
            out int[] languageColumns)
        {
            var found = true;
            keyColumn = FindColumn(sheet, header, keyHeader, ref found);
            languageColumns = new int[_languages.Count];

            for (var index = 0; index < _languages.Count; index++)
                languageColumns[index] = FindColumn(sheet, header, _languages[index].Column, ref found);

            return found;
        }

        /// <summary>
        /// Ищет столбец по заголовку без учёта регистра и пробелов по краям. Нет или их два — ошибка и −1.
        /// </summary>
        private int FindColumn(string sheet, string[] header, string title, ref bool found)
        {
            var column = -1;

            for (var index = 0; index < header.Length; index++)
            {
                if (!string.Equals(CsvTable.Cell(header, index).Trim(), title, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (column >= 0)
                {
                    _errors.Add($"{sheet}: столбец '{title}' в заголовке дважды");
                    found = false;
                    return -1;
                }

                column = index;
            }

            if (column >= 0)
                return column;

            _errors.Add($"{sheet}: нет столбца '{title}'");
            found = false;
            return -1;
        }

        /// <summary>
        /// Читает строку листа: пустой ключ — пропуск; строка без текста на листе, где такие пропускаются, —
        /// пропуск; иначе проверки ключа, текстов и подстановок. Ключ — приставка листа и значение ячейки.
        /// Перенос строки в тексте приводится к одному знаку «\n», как бы его ни записала таблица.
        /// </summary>
        private void ReadRow(LocalizationSheet sheet, int number, string[] cells, int keyColumn, int[] languageColumns)
        {
            var cell = CsvTable.Cell(cells, keyColumn);

            if (string.IsNullOrWhiteSpace(cell))
            {
                SkippedRows++;
                return;
            }

            var row = new LocalizationTableRow(sheet.KeyPrefix + cell, sheet.Label, number);

            if (!IsGoodKey(row))
                return;

            for (var index = 0; index < _languages.Count; index++)
            {
                var text = CsvTable.Cell(cells, languageColumns[index]);

                if (!string.IsNullOrWhiteSpace(text))
                    row.Texts[_languages[index].Tag] = text.Replace("\r\n", "\n").Replace('\r', '\n');
            }

            if (row.Texts.Count == 0 && sheet.SkipRowsWithoutText)
            {
                SkippedRows++;
                return;
            }

            CheckTexts(row);
            Remember(row);
        }

        /// <summary>
        /// Годится ли ключ: без пробелов по краям и без переводов строки и других служебных знаков.
        /// Не годится — ошибка строки.
        /// </summary>
        private bool IsGoodKey(LocalizationTableRow row)
        {
            if (!string.Equals(row.Key, row.Key.Trim(), StringComparison.Ordinal))
            {
                _errors.Add($"{row.Where}: ключ '{row.Key}' с пробелом в начале или в конце");
                return false;
            }

            for (var index = 0; index < row.Key.Length; index++)
            {
                if (!char.IsControl(row.Key[index]))
                    continue;

                _errors.Add($"{row.Where}: ключ '{row.Key}' с переводом строки или служебным знаком");
                return false;
            }

            return true;
        }

        /// <summary>
        /// Проверяет тексты строки: исходный есть, подстановки переводов те же, что у исходного;
        /// нехватка перевода — предупреждение.
        /// </summary>
        private void CheckTexts(LocalizationTableRow row)
        {
            if (!row.Texts.TryGetValue(_sourceLanguage, out var source))
            {
                _errors.Add($"{row.Where}: у ключа '{row.Key}' нет текста исходного языка '{_sourceLanguage}'");
                return;
            }

            var expected = LocalizationPlaceholders.Of(source);
            var untranslated = false;

            for (var index = 0; index < _languages.Count; index++)
            {
                var tag = _languages[index].Tag;

                if (string.Equals(tag, _sourceLanguage, StringComparison.Ordinal))
                    continue;

                if (!row.Texts.TryGetValue(tag, out var text))
                {
                    untranslated = true;
                    _warnings.Add($"{row.Where}: у ключа '{row.Key}' нет перевода на '{tag}' — на экране будет '{_sourceLanguage}'");
                    continue;
                }

                var actual = LocalizationPlaceholders.Of(text);

                if (!actual.SetEquals(expected))
                    _errors.Add(
                        $"{row.Where}: у ключа '{row.Key}' в переводе на '{tag}' подстановки "
                        + $"{LocalizationPlaceholders.Describe(actual)}, а в '{_sourceLanguage}' — "
                        + LocalizationPlaceholders.Describe(expected));
            }

            if (untranslated)
                UntranslatedKeys++;
        }

        /// <summary>
        /// Запоминает строку. Ключ уже был — ошибка с местом обеих строк, вторая не запоминается.
        /// </summary>
        private void Remember(LocalizationTableRow row)
        {
            if (_byKey.TryGetValue(row.Key, out var earlier))
            {
                _errors.Add($"{row.Where}: ключ '{row.Key}' уже есть — {earlier.Where}");
                return;
            }

            _byKey.Add(row.Key, row);
            _rows.Add(row);
        }
    }
}
