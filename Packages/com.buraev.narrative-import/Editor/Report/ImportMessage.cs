namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Сообщение загрузки: вид, лист, строка таблицы (как в гугле, шапка = 1; 0 — без строки) и текст.
    /// </summary>
    internal readonly struct ImportMessage
    {
        /// <summary>
        /// Вид сообщения.
        /// </summary>
        public readonly ImportMessageKind Kind;

        /// <summary>
        /// Подпись листа или пусто, если сообщение не о листе.
        /// </summary>
        public readonly string Sheet;

        /// <summary>
        /// Номер строки таблицы или 0, если сообщение не о строке.
        /// </summary>
        public readonly int Row;

        /// <summary>
        /// Текст сообщения.
        /// </summary>
        public readonly string Text;

        /// <summary>
        /// Складывает сообщение.
        /// </summary>
        public ImportMessage(ImportMessageKind kind, string sheet, int row, string text)
        {
            Kind = kind;
            Sheet = sheet ?? string.Empty;
            Row = row;
            Text = text ?? string.Empty;
        }

        /// <summary>
        /// Ломает ли сообщение загрузку.
        /// </summary>
        public bool IsBroken => Kind == ImportMessageKind.BrokenTable;
    }
}
