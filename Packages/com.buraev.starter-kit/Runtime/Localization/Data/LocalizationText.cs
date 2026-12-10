using System;
using UnityEngine;

namespace StarterKit.Localization
{
    /// <summary>
    /// Текст строки ассета на одном языке: тег языка и сам текст. Пустого текста нет: нет перевода —
    /// нет и пары.
    /// </summary>
    [Serializable]
    public sealed class LocalizationText
    {
        /// <summary>
        /// Тег языка текста.
        /// </summary>
        [SerializeField] private string _language;

        /// <summary>
        /// Текст на этом языке; перенос строки в нём — новая строка на экране.
        /// </summary>
        [SerializeField, TextArea] private string _text;

        /// <summary>
        /// Возвращает тег языка текста.
        /// </summary>
        public string Language => _language;

        /// <summary>
        /// Возвращает текст.
        /// </summary>
        public string Text => _text;
    }
}
