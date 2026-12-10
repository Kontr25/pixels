using System;
using System.Collections.Generic;
using System.Text;
using StarterKit.Localization;
using Naninovel;

namespace StarterKit.Novel
{
    /// <summary>
    /// Переходник языка: единственный владелец языка — словарь игры, движок новеллы язык сам не выбирает.
    /// Сразу после подъёма движка ставит ему язык словаря и при каждой смене языка в словаре — новый язык.
    /// Проверяет, что языки сходятся: исходный язык движка тот же, что у словаря, и каждый язык словаря движку
    /// доступен (у него есть переводы сцен). Язык озвучки не ставит: он добавится отдельным языком рядом.
    /// </summary>
    public sealed class NovelLanguage : IDisposable
    {
        /// <summary>
        /// Хозяин языков движка.
        /// </summary>
        private readonly ILocalizationManager _localization;

        /// <summary>
        /// Перестал ли переходник слушать словарь.
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// Подключает переходник к хозяину языков движка: ставит язык словаря и слушает его смену.
        /// Словарь уже должен быть собран.
        /// </summary>
        public NovelLanguage(ILocalizationManager localization)
        {
            _localization = localization ?? throw new ArgumentNullException(nameof(localization));
            TextDictionary.LanguageChanged += ApplyText;
            ApplyText();
        }

        /// <summary>
        /// Подключает переходник к поднятому движку.
        /// </summary>
        public static NovelLanguage FromEngine()
        {
            return new NovelLanguage(Engine.GetServiceOrErr<ILocalizationManager>());
        }

        /// <summary>
        /// Проверяет, что языки движка и словаря сходятся. Ложь — все расхождения одним сообщением.
        /// </summary>
        public bool TryCheck(out string problems)
        {
            var found = new List<string>();
            var source = _localization.Configuration.SourceLocale;

            if (!string.Equals(source, TextDictionary.SourceLanguage, StringComparison.Ordinal))
                found.Add($"исходный язык новеллы '{source}' не совпадает с исходным языком словаря " +
                          $"'{TextDictionary.SourceLanguage}' (настройка локализации Naninovel и ассет локализации)");

            var languages = TextDictionary.Languages;

            for (var index = 0; index < languages.Count; index++)
            {
                var tag = languages[index]?.Tag;

                if (!string.IsNullOrEmpty(tag) && !_localization.LocaleAvailable(tag))
                    found.Add($"язык '{tag}' новелле недоступен: нет переводов сцен — нажмите «Обновить всё» " +
                              "в настройке таблицы нарратива");
            }

            problems = Describe(found);
            return found.Count == 0;
        }

        /// <summary>
        /// Перестаёт слушать смену языка в словаре.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            TextDictionary.LanguageChanged -= ApplyText;
        }

        /// <summary>
        /// Ставит движку язык словаря, если движку он доступен; недоступный язык называет проверка.
        /// </summary>
        private void ApplyText()
        {
            var current = TextDictionary.Current;

            if (current == null || !_localization.LocaleAvailable(current.Tag))
                return;

            _localization.SelectLocale(current.Tag).Forget();
        }

        /// <summary>
        /// Собирает расхождения в одно сообщение.
        /// </summary>
        private static string Describe(List<string> found)
        {
            if (found.Count == 0)
                return string.Empty;

            var text = new StringBuilder("Языки новеллы и словаря не сходятся — ").Append(found.Count).Append(':');

            for (var index = 0; index < found.Count; index++)
                text.AppendLine().Append("  • ").Append(found[index]);

            return text.ToString();
        }
    }
}
