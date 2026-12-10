namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Строка собранной сцены и номер строки таблицы, из которой она пришла: по нему ошибка Naninovel
    /// переводится в строку таблицы.
    /// </summary>
    internal readonly struct SceneLine
    {
        /// <summary>
        /// Текст строки сцены.
        /// </summary>
        public readonly string Text;

        /// <summary>
        /// Номер строки таблицы.
        /// </summary>
        public readonly int Row;

        /// <summary>
        /// Складывает строку сцены.
        /// </summary>
        public SceneLine(string text, int row)
        {
            Text = text;
            Row = row;
        }
    }
}
