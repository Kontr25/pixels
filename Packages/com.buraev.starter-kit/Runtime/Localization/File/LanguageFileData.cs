using System;

namespace StarterKit.Localization
{
    /// <summary>
    /// Содержимое файла языка: тег выбранного языка текста. Поле, которого в файле нет, остаётся пустым:
    /// так старый файл читается без версий и миграций.
    /// </summary>
    [Serializable]
    internal sealed class LanguageFileData
    {
        /// <summary>
        /// Тег выбранного языка текста.
        /// </summary>
        public string TextLanguage;
    }
}
