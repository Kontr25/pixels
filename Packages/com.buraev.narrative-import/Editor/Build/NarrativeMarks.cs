namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Метки и слова формата листа нарратива (правила листа «Rules»): места реплики, текста и ключа в командах,
    /// «без эмоции», перенос строки и курсив в тексте реплики.
    /// </summary>
    internal static class NarrativeMarks
    {
        /// <summary>
        /// Место реплики среди команд строки.
        /// </summary>
        internal const string DialogueMark = "<<dialogue>>";

        /// <summary>
        /// Место текста строки-команды.
        /// </summary>
        internal const string TextMark = "<<text>>";

        /// <summary>
        /// Место ключа строки-команды.
        /// </summary>
        internal const string KeyMark = "<<key>>";

        /// <summary>
        /// Эмоция «без эмоции» (любой регистр): облик не меняется.
        /// </summary>
        internal const string NoEmotion = "None";

        /// <summary>
        /// Перенос строки в тексте реплики Naninovel.
        /// </summary>
        internal const string LineBreak = "<br>";

        /// <summary>
        /// Начало курсива в тексте реплики.
        /// </summary>
        internal const string ItalicOpen = "<i>";

        /// <summary>
        /// Конец курсива в тексте реплики.
        /// </summary>
        internal const string ItalicClose = "</i>";

        /// <summary>
        /// Оборачивает текст реплики в курсив. Пустой текст остаётся пустым.
        /// </summary>
        internal static string ToItalic(string text)
        {
            return string.IsNullOrEmpty(text) ? text : ItalicOpen + text + ItalicClose;
        }

        /// <summary>
        /// Приводит текст ячейки к тексту реплики: без пробелов по краям, перенос строки — «&lt;br&gt;».
        /// Пустой текст — пустая строка.
        /// </summary>
        internal static string ToReplyText(string cell)
        {
            if (string.IsNullOrWhiteSpace(cell))
                return string.Empty;

            return cell.Trim().Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", LineBreak);
        }
    }
}
