using System;
using System.Collections.Generic;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Чтение листа CSV в строки по заголовкам первой строки: обязательные столбцы и столбцы языков из
    /// настройки, без учёта регистра и порядка; лишние столбцы не читаются. Нет столбца или он дважды —
    /// «сломана таблица», строки листа не читаются.
    /// </summary>
    internal static class SheetTable
    {
        /// <summary>
        /// Номер строки шапки в гугле.
        /// </summary>
        private const int HeaderRow = 1;

        /// <summary>
        /// Читает лист. Ложь — шапка поломана, причины в отчёте, строк нет.
        /// </summary>
        internal static bool TryRead(
            NarrativeSheet sheet,
            string csv,
            NarrativeSheetSettings settings,
            ImportReport report,
            out List<SheetRow> rows)
        {
            rows = new List<SheetRow>();
            var table = NarrativeCsv.Parse(csv);

            if (table.Count == 0)
            {
                report.Broken(sheet.Label, HeaderRow, "лист пуст — нет строки заголовков");
                return false;
            }

            var header = table[0];
            var found = true;
            var columns = settings.Columns;
            var key = Find(sheet, header, columns.Key, report, ref found);
            var scriptName = Find(sheet, header, columns.ScriptName, report, ref found);
            var description = Find(sheet, header, columns.Description, report, ref found);
            var commands = Find(sheet, header, columns.Commands, report, ref found);
            var person = Find(sheet, header, columns.Person, report, ref found);
            var emotion = Find(sheet, header, columns.Emotion, report, ref found);
            var languages = new int[settings.Languages.Count];

            for (var index = 0; index < languages.Length; index++)
                languages[index] = Find(sheet, header, settings.Languages[index].Column, report, ref found);

            if (!found)
                return false;

            for (var index = 1; index < table.Count; index++)
            {
                var cells = table[index];
                var texts = new string[languages.Length];

                for (var language = 0; language < languages.Length; language++)
                    texts[language] = NarrativeCsv.Cell(cells, languages[language]);

                rows.Add(new SheetRow(
                    sheet,
                    index + HeaderRow,
                    NarrativeCsv.Cell(cells, key),
                    NarrativeCsv.Cell(cells, scriptName),
                    NarrativeCsv.Cell(cells, description),
                    NarrativeCsv.Cell(cells, commands),
                    NarrativeCsv.Cell(cells, person),
                    NarrativeCsv.Cell(cells, emotion),
                    texts));
            }

            return true;
        }

        /// <summary>
        /// Ищет столбец по заголовку без учёта регистра и пробелов по краям. Нет или их два — ошибка и −1.
        /// </summary>
        private static int Find(NarrativeSheet sheet, string[] header, string title, ImportReport report, ref bool found)
        {
            var column = -1;
            var wanted = (title ?? string.Empty).Trim();

            for (var index = 0; index < header.Length; index++)
            {
                if (!string.Equals(NarrativeCsv.Cell(header, index).Trim(), wanted, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (column >= 0)
                {
                    report.Broken(sheet.Label, HeaderRow, $"столбец '{wanted}' в заголовке дважды");
                    found = false;
                    return -1;
                }

                column = index;
            }

            if (column >= 0)
                return column;

            report.Broken(sheet.Label, HeaderRow, $"нет столбца '{wanted}'");
            found = false;
            return -1;
        }
    }
}
