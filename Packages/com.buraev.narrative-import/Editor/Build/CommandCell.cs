using System;
using System.Collections.Generic;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Ячейка команд строки: строки команд как есть, с отступами (пустые строки и пробелы в конце отброшены),
    /// и место метки реплики «&lt;&lt;dialogue&gt;&gt;» с её отступом. Метка в ячейке не больше одной и стоит
    /// в строке одна.
    /// </summary>
    internal sealed class CommandCell
    {
        /// <summary>
        /// Метка места реплики.
        /// </summary>
        private const string DialogueMark = NarrativeMarks.DialogueMark;

        /// <summary>
        /// Складывает разобранную ячейку.
        /// </summary>
        private CommandCell(List<string> lines, int dialogueAt, string dialogueIndent)
        {
            Lines = lines;
            DialogueAt = dialogueAt;
            DialogueIndent = dialogueIndent;
        }

        /// <summary>
        /// Строки команд без метки реплики.
        /// </summary>
        public List<string> Lines { get; }

        /// <summary>
        /// Сколько строк команд стоит до метки реплики; −1 — метки нет.
        /// </summary>
        public int DialogueAt { get; }

        /// <summary>
        /// Отступ метки реплики; пусто, если метки нет.
        /// </summary>
        public string DialogueIndent { get; }

        /// <summary>
        /// Есть ли в ячейке метка реплики.
        /// </summary>
        public bool HasDialogue => DialogueAt >= 0;

        /// <summary>
        /// Пуста ли ячейка: ни команд, ни метки.
        /// </summary>
        public bool IsEmpty => Lines.Count == 0 && !HasDialogue;

        /// <summary>
        /// Разбирает ячейку команд. Ложь — отступ табуляцией, метка реплики дважды или не одна в строке;
        /// причина — в отказе.
        /// </summary>
        internal static bool TryParse(string cell, out CommandCell parsed, out string refusal)
        {
            parsed = null;
            refusal = null;
            var lines = new List<string>();
            var dialogueAt = -1;
            var dialogueIndent = string.Empty;
            var source = (cell ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

            for (var index = 0; index < source.Length; index++)
            {
                var line = source[index].TrimEnd();

                if (line.Length == 0)
                    continue;

                var indent = IndentOf(line);

                if (indent.IndexOf('\t') >= 0)
                {
                    refusal = $"отступ табуляцией в строке команд «{line.Trim()}» — Naninovel считает только пробелы";
                    return false;
                }

                if (line.IndexOf(DialogueMark, StringComparison.Ordinal) < 0)
                {
                    lines.Add(line);
                    continue;
                }

                if (dialogueAt >= 0)
                {
                    refusal = $"{DialogueMark} в ячейке команд дважды";
                    return false;
                }

                if (!string.Equals(line.Trim(), DialogueMark, StringComparison.Ordinal))
                {
                    refusal = $"{DialogueMark} должна стоять в строке одна: «{line.Trim()}»";
                    return false;
                }

                dialogueAt = lines.Count;
                dialogueIndent = indent;
            }

            parsed = new CommandCell(lines, dialogueAt, dialogueIndent);
            return true;
        }

        /// <summary>
        /// Возвращает отступ строки: пробельные знаки в её начале.
        /// </summary>
        internal static string IndentOf(string line)
        {
            var length = 0;

            while (length < line.Length && char.IsWhiteSpace(line[length]))
                length++;

            return line.Substring(0, length);
        }
    }
}
