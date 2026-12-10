using System;
using UnityEngine;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Язык таблицы нарратива: тег, как его зовёт Naninovel, заголовок столбца текста и пометка исходного.
    /// На исходном языке собираются сцены, для остальных пишутся файлы перевода.
    /// </summary>
    [Serializable]
    public sealed class NarrativeLanguage
    {
        /// <summary>
        /// Тег языка, как его зовёт Naninovel: ru, en.
        /// </summary>
        [SerializeField, Tooltip("Тег языка, как его зовёт Naninovel: ru, en.")]
        private string _tag;

        /// <summary>
        /// Заголовок столбца текста на этом языке.
        /// </summary>
        [SerializeField, Tooltip("Заголовок столбца текста на этом языке: RUSSIAN, ENGLISH.")]
        private string _column;

        /// <summary>
        /// Исходный ли это язык: на нём собираются сцены. Исходный язык ровно один.
        /// </summary>
        [SerializeField, Tooltip("Исходный язык ровно один: на нём собираются сцены, у него нет файлов перевода.")]
        private bool _isSource;

        /// <summary>
        /// Возвращает тег языка.
        /// </summary>
        public string Tag => _tag;

        /// <summary>
        /// Возвращает заголовок столбца языка.
        /// </summary>
        public string Column => _column;

        /// <summary>
        /// Возвращает, исходный ли это язык.
        /// </summary>
        public bool IsSource => _isSource;
    }
}
