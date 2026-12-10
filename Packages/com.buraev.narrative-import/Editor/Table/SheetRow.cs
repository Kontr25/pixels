using System.Collections.Generic;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Строка листа как есть: лист, номер строки как в гугле (шапка = 1) и ячейки обязательных столбцов
    /// и столбцов языков. Ничего не проверяет.
    /// </summary>
    internal sealed class SheetRow
    {
        /// <summary>
        /// Складывает строку листа.
        /// </summary>
        public SheetRow(
            NarrativeSheet sheet,
            int number,
            string key,
            string scriptName,
            string description,
            string commands,
            string person,
            string emotion,
            IReadOnlyList<string> texts)
        {
            Sheet = sheet;
            Number = number;
            Key = key;
            ScriptName = scriptName;
            Description = description;
            Commands = commands;
            Person = person;
            Emotion = emotion;
            Texts = texts;
        }

        /// <summary>
        /// Лист строки.
        /// </summary>
        public NarrativeSheet Sheet { get; }

        /// <summary>
        /// Номер строки как в гугле: шапка = 1.
        /// </summary>
        public int Number { get; }

        /// <summary>
        /// Ячейка ключа.
        /// </summary>
        public string Key { get; }

        /// <summary>
        /// Ячейка имени сцены.
        /// </summary>
        public string ScriptName { get; }

        /// <summary>
        /// Ячейка описания.
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// Ячейка команд.
        /// </summary>
        public string Commands { get; }

        /// <summary>
        /// Ячейка того, кто говорит.
        /// </summary>
        public string Person { get; }

        /// <summary>
        /// Ячейка эмоции.
        /// </summary>
        public string Emotion { get; }

        /// <summary>
        /// Тексты по языкам в порядке списка языков настройки.
        /// </summary>
        public IReadOnlyList<string> Texts { get; }
    }
}
