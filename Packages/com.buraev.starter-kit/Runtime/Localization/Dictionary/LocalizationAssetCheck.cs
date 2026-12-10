using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace StarterKit.Localization
{
    /// <summary>
    /// Проверка ассета локализации при запуске: список языков не пуст, теги, культуры и шрифты языков годны, исходный язык
    /// и язык первого запуска в списке, у каждой строки есть ключ без повторов и текст исходного языка,
    /// теги текстов — из списка.
    /// Ключ без перевода на другой язык — не поломка, а предупреждение: на экране будет исходный язык.
    /// </summary>
    internal static class LocalizationAssetCheck
    {
        /// <summary>
        /// Складывает поломки ассета в первый список, нехватку переводов — во второй.
        /// </summary>
        public static void Collect(GameLocalizationAsset asset, List<string> problems, List<string> warnings)
        {
            if (asset == null)
                throw new ArgumentNullException(nameof(asset));

            CheckLanguages(asset, problems);
            CheckEntries(asset, problems, warnings);

            if (string.IsNullOrWhiteSpace(asset.LanguageFileName))
                problems.Add("не задано имя файла языка");
        }

        /// <summary>
        /// Собирает поломки в одно сообщение: заголовок и по строке на поломку.
        /// </summary>
        public static string Report(string title, List<string> lines)
        {
            var text = new StringBuilder(title).Append(" — ").Append(lines.Count).Append(':');

            for (var index = 0; index < lines.Count; index++)
                text.AppendLine().Append("  • ").Append(lines[index]);

            return text.ToString();
        }

        /// <summary>
        /// Проверяет список языков и исходный язык.
        /// </summary>
        private static void CheckLanguages(GameLocalizationAsset asset, List<string> problems)
        {
            var languages = asset.Languages;

            if (languages.Count == 0)
                problems.Add("список языков пуст");

            var tags = new HashSet<string>(StringComparer.Ordinal);

            for (var index = 0; index < languages.Count; index++)
            {
                var language = languages[index];
                var where = $"язык №{index + 1}";

                if (language == null)
                {
                    problems.Add($"{where}: пустая строка списка");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(language.Tag))
                    problems.Add($"{where}: не задан тег");
                else if (!tags.Add(language.Tag))
                    problems.Add($"{where}: тег '{language.Tag}' уже есть в списке");

                if (string.IsNullOrWhiteSpace(language.NativeName))
                    problems.Add($"{where} '{language.Tag}': не задано самоназвание");

                CheckCulture(language, where, problems);
                CheckFonts(language, where, problems);
            }

            if (asset.FindLanguage(asset.SourceLanguage) == null)
                problems.Add($"исходного языка '{asset.SourceLanguage}' нет в списке языков");

            if (asset.FindLanguage(asset.FirstLaunchLanguage) == null)
                problems.Add($"языка первого запуска '{asset.FirstLaunchLanguage}' нет в списке языков");
        }

        /// <summary>
        /// Проверяет, что культура языка задана и известна системе.
        /// </summary>
        private static void CheckCulture(LocalizationLanguage language, string where, List<string> problems)
        {
            if (string.IsNullOrWhiteSpace(language.Culture))
            {
                problems.Add($"{where} '{language.Tag}': не задана культура");
                return;
            }

            try
            {
                CultureInfo.GetCultureInfo(language.Culture);
            }
            catch (CultureNotFoundException)
            {
                problems.Add($"{where} '{language.Tag}': культуры '{language.Culture}' нет в системе");
            }
        }

        /// <summary>
        /// Проверяет, что в списке шрифтов языка нет пустых строк.
        /// </summary>
        private static void CheckFonts(LocalizationLanguage language, string where, List<string> problems)
        {
            var fonts = language.Fonts;

            for (var index = 0; index < fonts.Count; index++)
                if (fonts[index] == null)
                    problems.Add($"{where} '{language.Tag}': шрифт №{index + 1} в списке шрифтов не задан");
        }

        /// <summary>
        /// Проверяет строки: ключ задан и не повторяется, есть текст исходного языка, теги текстов — из списка,
        /// подстановки на всех языках собираются и совпадают с исходным (<see cref="LocalizationTemplateCheck"/>).
        /// Ключи без перевода собирает в предупреждения по языку.
        /// </summary>
        private static void CheckEntries(GameLocalizationAsset asset, List<string> problems, List<string> warnings)
        {
            var entries = asset.Entries;
            var keys = new HashSet<string>(StringComparer.Ordinal);
            var untranslated = new Dictionary<string, List<string>>(StringComparer.Ordinal);

            for (var index = 0; index < entries.Count; index++)
            {
                var entry = entries[index];
                var where = $"строка №{index + 1}";

                if (entry == null || string.IsNullOrEmpty(entry.Key))
                {
                    problems.Add($"{where}: пустой ключ");
                    continue;
                }

                if (!keys.Add(entry.Key))
                    problems.Add($"{where}: ключ '{entry.Key}' повторяется");

                if (!entry.TryGetText(asset.SourceLanguage, out _))
                    problems.Add($"ключ '{entry.Key}': нет текста исходного языка '{asset.SourceLanguage}'");

                CheckTextLanguages(asset, entry, problems);
                LocalizationTemplateCheck.Collect(asset, entry, problems);
                CollectUntranslated(asset, entry, untranslated);
            }

            foreach (var pair in untranslated)
                warnings.Add($"нет перевода на '{pair.Key}' у {pair.Value.Count} ключей: {string.Join(", ", pair.Value)}");
        }

        /// <summary>
        /// Проверяет, что каждый текст строки — на языке из списка.
        /// </summary>
        private static void CheckTextLanguages(GameLocalizationAsset asset, LocalizationEntry entry, List<string> problems)
        {
            var texts = entry.Texts;

            for (var index = 0; index < texts.Count; index++)
                if (texts[index] != null && asset.FindLanguage(texts[index].Language) == null)
                    problems.Add($"ключ '{entry.Key}': текст на языке '{texts[index].Language}', которого нет в списке");
        }

        /// <summary>
        /// Записывает ключ в нехватку каждого языка, кроме исходного, на который у строки нет перевода.
        /// </summary>
        private static void CollectUntranslated(
            GameLocalizationAsset asset,
            LocalizationEntry entry,
            Dictionary<string, List<string>> untranslated)
        {
            var languages = asset.Languages;

            for (var index = 0; index < languages.Count; index++)
            {
                var language = languages[index];

                if (language == null || string.IsNullOrEmpty(language.Tag)
                    || string.Equals(language.Tag, asset.SourceLanguage, StringComparison.Ordinal)
                    || entry.TryGetText(language.Tag, out _))
                    continue;

                if (!untranslated.TryGetValue(language.Tag, out var keys))
                {
                    keys = new List<string>();
                    untranslated.Add(language.Tag, keys);
                }

                keys.Add(entry.Key);
            }
        }
    }
}
