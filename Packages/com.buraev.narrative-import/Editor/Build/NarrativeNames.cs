namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Правило имён таблицы нарратива: ключ реплики, имя сцены и папка листа — только латиница, цифры, «_» и «-».
    /// Такие имена одинаково читаются Naninovel, файловой системой и путями голосов озвучки.
    /// </summary>
    internal static class NarrativeNames
    {
        /// <summary>
        /// Подсказка к правилу для сообщений.
        /// </summary>
        internal const string Rule = "допустимы только латиница, цифры, _ и -";

        /// <summary>
        /// Годится ли имя: не пусто и только из латиницы, цифр, «_» и «-».
        /// </summary>
        internal static bool IsValid(string name)
        {
            if (string.IsNullOrEmpty(name))
                return false;

            for (var index = 0; index < name.Length; index++)
            {
                var symbol = name[index];

                if (symbol >= 'a' && symbol <= 'z' || symbol >= 'A' && symbol <= 'Z' || symbol >= '0' && symbol <= '9'
                    || symbol == '_' || symbol == '-')
                    continue;

                return false;
            }

            return true;
        }
    }
}
