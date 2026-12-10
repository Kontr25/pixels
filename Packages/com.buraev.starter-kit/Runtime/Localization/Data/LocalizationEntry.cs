using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarterKit.Localization
{
    /// <summary>
    /// Строка ассета локализации: ключ и тексты на языках. Связь с языком — по тегу.
    /// Пишет её только загрузка таблицы игры.
    /// </summary>
    [Serializable]
    public sealed class LocalizationEntry
    {
        /// <summary>
        /// Ключ строки: по нему код и компоненты на текстах находят текст.
        /// </summary>
        [SerializeField] private string _key;

        /// <summary>
        /// Тексты строки на языках, по паре на язык с переводом.
        /// </summary>
        [SerializeField] private List<LocalizationText> _texts = new List<LocalizationText>();

        /// <summary>
        /// Возвращает ключ строки.
        /// </summary>
        public string Key => _key;

        /// <summary>
        /// Возвращает тексты строки на языках.
        /// </summary>
        public IReadOnlyList<LocalizationText> Texts => _texts;

        /// <summary>
        /// Ищет текст на языке с этим тегом. Ложь — перевода на этот язык нет или он пустой.
        /// </summary>
        public bool TryGetText(string language, out string text)
        {
            for (var index = 0; index < _texts.Count; index++)
            {
                var pair = _texts[index];

                if (pair == null || !string.Equals(pair.Language, language, StringComparison.Ordinal))
                    continue;

                text = pair.Text;
                return !string.IsNullOrEmpty(text);
            }

            text = null;
            return false;
        }
    }
}
