using System.Collections.Generic;

namespace StarterKit.Tools
{
    /// <summary>
    /// Прочитанная строка таблицы игры: ключ, тексты по тегу языка и где строка лежит — лист и номер строки.
    /// Языков без перевода среди текстов нет.
    /// </summary>
    public sealed class LocalizationTableRow
    {
        /// <summary>
        /// Создаёт строку с ключом и местом в таблице.
        /// </summary>
        public LocalizationTableRow(string key, string sheet, int number)
        {
            Key = key;
            Sheet = sheet;
            Number = number;
        }

        /// <summary>
        /// Ключ строки.
        /// </summary>
        public string Key { get; }

        /// <summary>
        /// Подпись листа, где лежит строка.
        /// </summary>
        public string Sheet { get; }

        /// <summary>
        /// Номер строки в листе, как его видно в таблице: счёт с единицы.
        /// </summary>
        public int Number { get; }

        /// <summary>
        /// Тексты строки по тегу языка.
        /// </summary>
        public Dictionary<string, string> Texts { get; } = new Dictionary<string, string>();

        /// <summary>
        /// Место строки словами для сообщений.
        /// </summary>
        public string Where => $"{Sheet}, строка {Number}";
    }
}
