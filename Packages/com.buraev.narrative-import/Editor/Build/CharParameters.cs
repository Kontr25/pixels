using System;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Чтение параметров команды «@char» после её цели: имя до двоеточия, значение после него и место параметра
    /// в строке. Общие имена параметров позиции и поворота.
    /// </summary>
    internal static class CharParameters
    {
        /// <summary>
        /// Имена параметра позиции на сцене: короткое и полное.
        /// </summary>
        public static readonly string[] PositionNames = { "pos", "ScenePosition" };

        /// <summary>
        /// Имена параметра поворота: короткое и полное.
        /// </summary>
        public static readonly string[] LookNames = { "look", "LookDirection" };

        /// <summary>
        /// Читает следующий параметр с места <paramref name="index"/>: начало параметра в строке, имя до двоеточия
        /// и значение после него; <paramref name="index"/> встаёт на конец параметра. Пробел внутри кавычек параметр
        /// не разрывает; у параметра без двоеточия имя пустое. Ложь — параметров больше нет.
        /// </summary>
        public static bool TryRead(string line, ref int index, out int start, out string name, out string value)
        {
            name = string.Empty;
            value = string.Empty;

            while (index < line.Length && char.IsWhiteSpace(line[index]))
                index++;

            start = index;

            if (index >= line.Length)
                return false;

            var quoted = false;

            for (; index < line.Length; index++)
            {
                var symbol = line[index];

                if (symbol == '\\' && quoted && index + 1 < line.Length)
                {
                    index++;
                    continue;
                }

                if (symbol == '"')
                    quoted = !quoted;
                else if (!quoted && char.IsWhiteSpace(symbol))
                    break;
            }

            var token = line.Substring(start, index - start);
            var colon = token.IndexOf(':');

            if (colon >= 0)
            {
                name = token.Substring(0, colon);
                value = token.Substring(colon + 1);
            }
            else
                value = token;

            return true;
        }

        /// <summary>
        /// Совпадает ли имя параметра с одним из имён без учёта регистра, как сравнивает Naninovel.
        /// </summary>
        public static bool IsOneOf(string name, string[] names)
        {
            for (var index = 0; index < names.Length; index++)
            {
                if (string.Equals(name, names[index], StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }
    }
}
