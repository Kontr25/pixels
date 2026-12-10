using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarterKit.Localization
{
    /// <summary>
    /// Ассет локализации: список языков, исходный язык, язык первого запуска и все ключи интерфейса с текстами
    /// на всех языках.
    /// Языки задаёт владелец руками, строки целиком переписывает загрузка таблицы игры в редакторе.
    /// Во время игры в ассет никто не пишет: из него собирается словарь выбранного языка.
    /// </summary>
    [CreateAssetMenu(menuName = "Starter Kit/Локализация", fileName = "Localization")]
    public sealed class GameLocalizationAsset : ScriptableObject
    {
        /// <summary>
        /// Языки игры в порядке перебора стрелками в настройках.
        /// </summary>
        [SerializeField, Tooltip("Языки игры. В этом порядке их перебирают стрелки в настройках.")]
        private List<LocalizationLanguage> _languages = new List<LocalizationLanguage>();

        /// <summary>
        /// Тег исходного языка: на нём обязан быть каждый ключ, на него падает ключ без перевода.
        /// </summary>
        [SerializeField, Tooltip("Тег исходного языка: на нём обязан быть каждый ключ.")]
        private string _sourceLanguage = "en";

        /// <summary>
        /// Тег языка первого запуска: его получает игрок, если файла языка нет, а языка системы нет в списке.
        /// </summary>
        [SerializeField, Tooltip("Язык первого запуска: если файла языка нет, а языка системы нет в списке.")]
        private string _firstLaunchLanguage = "en";

        /// <summary>
        /// Имя файла языка в папке данных приложения, рядом с файлом громкостей.
        /// </summary>
        [SerializeField, Tooltip("Имя файла, где между запусками хранится выбранный язык. Лежит рядом с файлом громкостей.")]
        private string _languageFileName = "language.json";

        /// <summary>
        /// Строки: ключ и тексты на языках. Пишет только загрузка таблицы игры.
        /// </summary>
        [SerializeField, Tooltip("Строки пишет только кнопка «Обновить» в настройке таблицы игры.")]
        private List<LocalizationEntry> _entries = new List<LocalizationEntry>();

        /// <summary>
        /// Возвращает языки игры в порядке перебора.
        /// </summary>
        public IReadOnlyList<LocalizationLanguage> Languages => _languages;

        /// <summary>
        /// Возвращает тег исходного языка.
        /// </summary>
        public string SourceLanguage => _sourceLanguage;

        /// <summary>
        /// Возвращает тег языка первого запуска.
        /// </summary>
        public string FirstLaunchLanguage => _firstLaunchLanguage;

        /// <summary>
        /// Возвращает имя файла языка.
        /// </summary>
        public string LanguageFileName => _languageFileName;

        /// <summary>
        /// Возвращает строки ассета.
        /// </summary>
        public IReadOnlyList<LocalizationEntry> Entries => _entries;

        /// <summary>
        /// Возвращает язык с этим тегом или пусто, если его нет в списке.
        /// </summary>
        public LocalizationLanguage FindLanguage(string tag)
        {
            if (string.IsNullOrEmpty(tag))
                return null;

            for (var index = 0; index < _languages.Count; index++)
            {
                var language = _languages[index];

                if (language != null && string.Equals(language.Tag, tag, StringComparison.Ordinal))
                    return language;
            }

            return null;
        }
    }
}
