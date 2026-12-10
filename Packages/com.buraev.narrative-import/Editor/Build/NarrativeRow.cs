using System.Collections.Generic;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Живая строка таблицы после проверок: реплика или строка-команда с ключом, сценой, текстами по языкам
    /// (пусто — текста на языке нет) и разобранной ячейкой команд. Помнит лист и номер строки таблицы.
    /// </summary>
    internal sealed class NarrativeRow
    {
        /// <summary>
        /// Складывает живую строку.
        /// </summary>
        public NarrativeRow(
            SheetRow source,
            bool isCommand,
            CommandCell commands,
            IReadOnlyList<string> texts)
        {
            Source = source;
            IsCommand = isCommand;
            Commands = commands;
            Texts = texts;
        }

        /// <summary>
        /// Строка листа, из которой пришла живая строка.
        /// </summary>
        public SheetRow Source { get; }

        /// <summary>
        /// Строка-команда (иначе реплика).
        /// </summary>
        public bool IsCommand { get; }

        /// <summary>
        /// Разобранная ячейка команд.
        /// </summary>
        public CommandCell Commands { get; }

        /// <summary>
        /// Тексты по языкам в порядке списка языков настройки, переносы строк уже заменены;
        /// пусто — текста на языке нет.
        /// </summary>
        public IReadOnlyList<string> Texts { get; }

        /// <summary>
        /// Ключ строки.
        /// </summary>
        public string Key => Source.Key;

        /// <summary>
        /// Имя сцены строки.
        /// </summary>
        public string Scene => Source.ScriptName;

        /// <summary>
        /// Номер строки таблицы.
        /// </summary>
        public int Number => Source.Number;

        /// <summary>
        /// Подпись листа строки.
        /// </summary>
        public string Sheet => Source.Sheet.Label;
    }
}
