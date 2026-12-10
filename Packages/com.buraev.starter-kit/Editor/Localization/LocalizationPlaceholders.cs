using System.Collections.Generic;

namespace StarterKit.Tools
{
    /// <summary>
    /// Подстановки шаблона: номера в фигурных скобках — «{0}», «{1:N0}», «{2,5}». Удвоенная скобка «{{» —
    /// просто скобка, не подстановка.
    /// </summary>
    public static class LocalizationPlaceholders
    {
        /// <summary>
        /// Собирает номера подстановок текста.
        /// </summary>
        public static HashSet<int> Of(string text)
        {
            var found = new HashSet<int>();

            if (string.IsNullOrEmpty(text))
                return found;

            for (var index = 0; index < text.Length; index++)
            {
                if (text[index] != '{')
                    continue;

                if (index + 1 < text.Length && text[index + 1] == '{')
                {
                    index++;
                    continue;
                }

                var end = index + 1;
                var number = 0;

                while (end < text.Length && char.IsDigit(text[end]))
                {
                    number = number * 10 + (text[end] - '0');
                    end++;
                }

                if (end > index + 1 && end < text.Length && IsPlaceholderEnd(text[end]))
                    found.Add(number);
            }

            return found;
        }

        /// <summary>
        /// Описывает набор номеров словами для сообщения: «{0}, {1}» или «нет».
        /// </summary>
        public static string Describe(HashSet<int> numbers)
        {
            if (numbers.Count == 0)
                return "нет";

            var sorted = new List<int>(numbers);
            sorted.Sort();
            var parts = new string[sorted.Count];

            for (var index = 0; index < sorted.Count; index++)
                parts[index] = "{" + sorted[index] + "}";

            return string.Join(", ", parts);
        }

        /// <summary>
        /// Заканчивает ли знак номер подстановки: закрывающая скобка, ширина или формат.
        /// </summary>
        private static bool IsPlaceholderEnd(char symbol)
        {
            return symbol == '}' || symbol == ',' || symbol == ':';
        }
    }
}
