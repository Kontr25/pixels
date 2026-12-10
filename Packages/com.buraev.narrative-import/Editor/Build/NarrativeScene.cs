using System.Collections.Generic;
using System.Text;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Собранная в памяти сцена: лист, имя, строки сцены (каждая помнит строку таблицы), ключи и переводы
    /// по языкам «ключ → текст» в порядке строк.
    /// </summary>
    internal sealed class NarrativeScene
    {
        /// <summary>
        /// Складывает пустую сцену листа.
        /// </summary>
        public NarrativeScene(NarrativeSheet sheet, string name)
        {
            Sheet = sheet;
            Name = name;
        }

        /// <summary>
        /// Лист сцены.
        /// </summary>
        public NarrativeSheet Sheet { get; }

        /// <summary>
        /// Имя сцены.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Путь сцены в Naninovel: «папка листа/имя».
        /// </summary>
        public string Script => NarrativePaths.Script(Sheet.Folder, Name);

        /// <summary>
        /// Строки сцены по порядку.
        /// </summary>
        public List<SceneLine> Lines { get; } = new List<SceneLine>();

        /// <summary>
        /// Ключи реплик и текстов строк-команд сцены по порядку.
        /// </summary>
        public List<string> Keys { get; } = new List<string>();

        /// <summary>
        /// Переводы по тегу языка: пары «ключ → текст» по порядку строк.
        /// </summary>
        public Dictionary<string, List<KeyValuePair<string, string>>> Translations { get; } =
            new Dictionary<string, List<KeyValuePair<string, string>>>();

        /// <summary>
        /// Текст файла сцены: строки через перенос и перенос в конце.
        /// </summary>
        public string Text
        {
            get
            {
                var text = new StringBuilder();

                for (var index = 0; index < Lines.Count; index++)
                    text.Append(Lines[index].Text).Append('\n');

                return text.ToString();
            }
        }
    }
}
