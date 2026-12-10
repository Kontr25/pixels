using System.Collections.Generic;
using System.Text;

namespace StarterKit.Tools
{
    /// <summary>
    /// Разбор таблицы в виде текста CSV на строки и ячейки. Ячейка, взятая в кавычки, может содержать
    /// запятые и переводы строк — они остаются частью текста; удвоенная кавычка внутри становится одной.
    /// Пустые строки в конце отбрасываются.
    /// </summary>
    internal static class CsvTable
    {
        /// <summary>
        /// Разделитель ячеек.
        /// </summary>
        private const char Separator = ',';

        /// <summary>
        /// Кавычка, в которую берётся ячейка с запятой, переводом строки или кавычкой.
        /// </summary>
        private const char Quote = '"';

        /// <summary>
        /// Конец строки.
        /// </summary>
        private const char LineEnd = '\n';

        /// <summary>
        /// Возврат каретки: за частью текста не считается.
        /// </summary>
        private const char Carriage = '\r';

        /// <summary>
        /// Метка порядка байтов в начале файла.
        /// </summary>
        private const char ByteOrderMark = '﻿';

        /// <summary>
        /// Разбирает текст таблицы на строки ячеек. Пустой текст — пустой список.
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
        /// Пуста ли строка целиком: ни одной ячейки с текстом.
        /// </summary>
        internal static bool IsEmpty(string[] row)
        {
            if (row == null)
                return true;

            for (var index = 0; index < row.Length; index++)
                if (!string.IsNullOrWhiteSpace(row[index]))
                    return false;

            return true;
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
        /// Убирает пустые строки с конца таблицы: гугл дописывает их за последними данными.
        /// </summary>
        private static void DropEmptyTail(List<string[]> rows)
        {
            while (rows.Count > 0 && IsEmpty(rows[rows.Count - 1]))
                rows.RemoveAt(rows.Count - 1);
        }
    }
}
