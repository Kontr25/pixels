using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace StarterKit.Localization
{
    /// <summary>
    /// Язык в списке ассета локализации: тег, самоназвание, язык системы для первого запуска,
    /// заголовок столбца в таблице игры, культура для дат и чисел и шрифты, которые на этом языке встают
    /// первыми в список запасных шрифтов. Задаётся владельцем руками.
    /// </summary>
    [Serializable]
    public sealed class LocalizationLanguage
    {
        /// <summary>
        /// Короткий тег языка: по нему строки ассета знают свои тексты, файл языка — выбор игрока.
        /// </summary>
        [SerializeField, Tooltip("Короткий тег языка, как у Naninovel: en, ru.")]
        private string _tag;

        /// <summary>
        /// Самоназвание языка: в настройках показывается так на любом языке интерфейса.
        /// </summary>
        [SerializeField, Tooltip("Название языка на нём самом: English, Русский. Так он показан в настройках.")]
        private string _nativeName;

        /// <summary>
        /// Язык системы, при котором этот язык выбирается на первом запуске.
        /// </summary>
        [SerializeField, Tooltip("Язык системы, при котором этот язык выбирается на первом запуске.")]
        private SystemLanguage _systemLanguage = SystemLanguage.English;

        /// <summary>
        /// Заголовок столбца этого языка в листах таблицы игры.
        /// </summary>
        [SerializeField, Tooltip("Заголовок столбца языка в листах таблицы игры: ENGLISH, RUSSIAN.")]
        private string _column;

        /// <summary>
        /// Культура, по которой на экране пишутся даты и числа.
        /// </summary>
        [SerializeField, Tooltip("Культура для дат и чисел: en-US, ru-RU.")]
        private string _culture;

        /// <summary>
        /// Шрифты, которые на этом языке встают первыми в список запасных шрифтов TextMeshPro, в этом порядке.
        /// </summary>
        [SerializeField, Tooltip("Шрифты, которые на этом языке ищутся первыми, если буквы нет в шрифте текста. " +
                                 "Пусто — порядок запасных шрифтов как в настройках TextMeshPro.")]
        private List<TMP_FontAsset> _fonts = new List<TMP_FontAsset>();

        /// <summary>
        /// Возвращает тег языка.
        /// </summary>
        public string Tag => _tag;

        /// <summary>
        /// Возвращает самоназвание языка.
        /// </summary>
        public string NativeName => _nativeName;

        /// <summary>
        /// Возвращает язык системы, при котором этот язык выбирается на первом запуске.
        /// </summary>
        public SystemLanguage SystemLanguage => _systemLanguage;

        /// <summary>
        /// Возвращает заголовок столбца языка в таблице игры.
        /// </summary>
        public string Column => _column;

        /// <summary>
        /// Возвращает имя культуры для дат и чисел.
        /// </summary>
        public string Culture => _culture;

        /// <summary>
        /// Возвращает шрифты, которые на этом языке ищутся первыми.
        /// </summary>
        public IReadOnlyList<TMP_FontAsset> Fonts => _fonts;
    }
}
