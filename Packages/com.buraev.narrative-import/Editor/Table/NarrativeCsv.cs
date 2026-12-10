using System.Collections.Generic;
using System.Text;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Разбор листа в виде текста CSV на строки ячеек. Ячейка в кавычках хранит запятые и переносы строк как
    /// часть текста; удвоенная кавычка внутри — одна кавычка. Перенос строки внутри ячейки становится «\n»,
    /// как бы его ни записал гугл. Пустые строки в конце отбрасываются, номер строки сохраняется по порядку.
    /// </summary>
    internal static class NarrativeCsv
    {
        /// <summary>
        /// Разделитель ячеек.
        /// </summary>
        private const char Separator = ',';

        /// <summary>
        /// Кавычка, в которую берётся ячейка с запятой, переносом строки или кавычкой.
        /// </summary>
        private const char Quote = '"';

        /// <summary>
        /// Конец строки.
        /// </summary>
        private const char LineEnd = '\n';

        /// <summary>
        /// Возврат каретки: частью текста не считается.
        /// </summary>
        private const char Carriage = '\r';

        /// <summary>
        /// Метка порядка байтов в начале файла.
        /// </summary>
        private const char ByteOrderMark = '﻿';

        /// <summary>
        /// Разбирает текст листа на строки ячеек. Пустой текст — пустой список.
        /// </summary>
        internal static List<string[]> Parse(string text)
        {
            var rows = new List<string[]>();

            if (string.IsNullOrEmpty(text))
                return rows;

            var cells = new List<string>();
            var cell = new StringBuilder();
            var quoted = false;

            for (var index = text[0] == ByteOrderMark ? 1 : 0; index < text.Length; index++)
            {
                var symbol = text[index];

                if (quoted)
                {
                    if (symbol == Carriage)
                        continue;

                    if (symbol != Quote)
                    {
                        cell.Append(symbol);
                        continue;
                    }

                    if (index + 1 < text.Length && text[index + 1] == Quote)
                    {
                        cell.Append(Quote);
                        index++;
                        continue;
                    }

                    quoted = false;
                    continue;
                }

                switch (symbol)
                {
                    case Quote:
                        quoted = true;
                        continue;
                    case Separator:
                        TakeCell(cells, cell);
                        continue;
                    case LineEnd:
                        TakeCell(cells, cell);
                        TakeRow(rows, cells);
                        continue;
                    case Carriage:
                        continue;
                    default:
                        cell.Append(symbol);
                        continue;
                }
            }

            if (cell.Length > 0 || cells.Count > 0)
            {
                TakeCell(cells, cell);
                TakeRow(rows, cells);
            }

            DropEmptyTail(rows);
            return rows;
        }

        /// <summary>
        /// Возвращает ячейку строки или пустую строку, если такого столбца в ней нет.
        /// </summary>
        internal static string Cell(string[] row, int index)
        {
            return row != null && index >= 0 && index < row.Length ? row[index] ?? string.Empty : string.Empty;
        }

        /// <summary>
        /// Закрывает набранную ячейку и начинает следующую.
        /// </summary>
        private static void TakeCell(List<string> cells, StringBuilder cell)
        {
            cells.Add(cell.ToString());
            cell.Length = 0;
        }

        /// <summary>
        /// Закрывает набранную строку и начинает следующую.
        /// </summary>
        private static void TakeRow(List<string[]> rows, List<string> cells)
        {
            rows.Add(cells.ToArray());
            cells.Clear();
        }

        /// <summary>
        /// Убирает пустые строки с конца листа: гугл дописывает их за последними данными.
        /// </summary>
        private static void DropEmptyTail(List<string[]> rows)
        {
            while (rows.Count > 0 && IsEmpty(rows[rows.Count - 1]))
                rows.RemoveAt(rows.Count - 1);
        }

        /// <summary>
        /// Пуста ли строка целиком: ни одной ячейки с текстом.
        /// </summary>
        private static bool IsEmpty(string[] row)
        {
            for (var index = 0; index < row.Length; index++)
                if (!string.IsNullOrWhiteSpace(row[index]))
                    return false;

            return true;
        }
    }
}
