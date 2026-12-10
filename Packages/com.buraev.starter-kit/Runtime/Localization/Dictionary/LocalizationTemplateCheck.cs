using System;
using System.Collections.Generic;
using System.Globalization;

namespace StarterKit.Localization
{
    /// <summary>
    /// Проверка подстановок строки на всех языках: каждый текст собирается с числами (фигурные скобки целы),
    /// и номера подстановок {0}, {1} у перевода те же, что у исходного языка. Так кривая скобка или потерянный
    /// переводчиком {0} называются при запуске игры, а не посреди сцены после смены языка.
    /// Текст без фигурных скобок — обычные слова, ему проверять нечего.
    /// </summary>
    internal static class LocalizationTemplateCheck
    {
        /// <summary>
        /// Дописывает поломки подстановок строки: текст, который не собирается, и перевод, у которого номера
        /// подстановок не совпадают с исходным языком.
        /// </summary>
        public static void Collect(GameLocalizationAsset asset, LocalizationEntry entry, List<string> problems)
        {
            var source = new SortedSet<int>();
            var sourceKnown = entry.TryGetText(asset.SourceLanguage, out var sourceText)
                              && TryCollect(sourceText, source);

            if (!sourceKnown && sourceText != null)
                problems.Add($"ключ '{entry.Key}', язык '{asset.SourceLanguage}': текст не собирается с подстановками — проверьте фигурные скобки");

            var texts = entry.Texts;
            var found = new SortedSet<int>();

            for (var index = 0; index < texts.Count; index++)
            {
                var text = texts[index];

                if (text == null || string.Equals(text.Language, asset.SourceLanguage, StringComparison.Ordinal))
                    continue;

                if (!TryCollect(text.Text, found))
                {
                    problems.Add($"ключ '{entry.Key}', язык '{text.Language}': текст не собирается с подстановками — проверьте фигурные скобки");
                    continue;
                }

                if (sourceKnown && !found.SetEquals(source))
                    problems.Add($"ключ '{entry.Key}', язык '{text.Language}': подстановки {Write(found)}, " +
                                 $"а у исходного языка '{asset.SourceLanguage}' — {Write(source)}");
            }
        }

        /// <summary>
        /// Собирает номера подстановок текста и пробует подставить в него числа. Ложь — скобки кривые
        /// или текст не собирается. Пустой текст подстановок не несёт.
        /// </summary>
        private static bool TryCollect(string text, SortedSet<int> numbers)
        {
            numbers.Clear();

            if (string.IsNullOrEmpty(text))
                return true;

            for (var index = 0; index < text.Length; index++)
            {
                var symbol = text[index];

                if (symbol == '}')
                {
                    if (index + 1 < text.Length && text[index + 1] == '}')
                    {
                        index++;
                        continue;
                    }

                    return false;
                }

                if (symbol != '{')
                    continue;

                if (index + 1 < text.Length && text[index + 1] == '{')
                {
                    index++;
                    continue;
                }

                var close = text.IndexOf('}', index + 1);

                if (close < 0 || !TryReadNumber(text, index + 1, close, out var number))
                    return false;

                numbers.Add(number);
                index = close;
            }

            return numbers.Count == 0 || CanFormat(text, numbers.Max + 1);
        }

        /// <summary>
        /// Читает номер подстановки между скобками: цифры, а за ними — ничего, запятая ширины или двоеточие формата.
        /// </summary>
        private static bool TryReadNumber(string text, int start, int end, out int number)
        {
            var digitsEnd = start;

            while (digitsEnd < end && char.IsDigit(text[digitsEnd]))
                digitsEnd++;

            number = 0;

            if (digitsEnd == start || digitsEnd < end && text[digitsEnd] != ',' && text[digitsEnd] != ':')
                return false;

            return int.TryParse(text.Substring(start, digitsEnd - start), NumberStyles.None, CultureInfo.InvariantCulture, out number);
        }

        /// <summary>
        /// Пробует подставить в текст пробные числа по числу подстановок.
        /// </summary>
        private static bool CanFormat(string text, int count)
        {
            var values = new object[count];

            for (var index = 0; index < count; index++)
                values[index] = 1;

            try
            {
                string.Format(CultureInfo.InvariantCulture, text, values);
                return true;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        /// <summary>
        /// Записывает набор номеров подстановок для сообщения: «{0}, {1}» или «нет».
        /// </summary>
        private static string Write(SortedSet<int> numbers)
        {
            if (numbers.Count == 0)
                return "нет";

            var parts = new List<string>(numbers.Count);

            foreach (var number in numbers)
                parts.Add("{" + number + "}");

            return string.Join(", ", parts);
        }
    }
}
