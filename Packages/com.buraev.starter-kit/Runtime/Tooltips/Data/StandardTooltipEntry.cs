using System;
using System.Collections.Generic;
using StarterKit.Localization;
using UnityEngine;

namespace StarterKit.Tooltips
{
    /// <summary>
    /// Стандартная запись подсказки: основной текст и необязательные заголовок с иконкой.
    /// Если заголовок или иконка не заданы, окно скрывает пустой блок и показывает только текст.
    /// </summary>
    [Serializable]
    public sealed class StandardTooltipEntry : TooltipEntry
    {
        /// <summary>
        /// Ключ локализации заголовка. Пусто — используется запасной текст или заголовок скрывается.
        /// </summary>
        [SerializeField, LocalizationKey, Tooltip("Ключ заголовка из таблицы локализации. Необязательно.")]
        private string _titleKey;

        /// <summary>
        /// Запасной текст заголовка, пока ключ не добавлен в таблицу локализации.
        /// </summary>
        [SerializeField, Tooltip("Запасной текст заголовка без перевода. Пусто — заголовка нет.")]
        private string _titleFallback;

        /// <summary>
        /// Ключ локализации основного текста.
        /// </summary>
        [SerializeField, LocalizationKey, Tooltip("Ключ основного текста из таблицы локализации.")]
        private string _textKey;

        /// <summary>
        /// Запасной основной текст, пока ключ не добавлен в таблицу локализации.
        /// </summary>
        [SerializeField, TextArea, Tooltip("Запасной основной текст без перевода.")]
        private string _textFallback;

        /// <summary>
        /// Необязательная иконка подсказки.
        /// </summary>
        [SerializeField, Tooltip("Иконка подсказки. Пусто — блок иконки скрывается.")]
        private Sprite _icon;

        /// <summary>
        /// Ключ локализации заголовка.
        /// </summary>
        public string TitleKey => _titleKey;

        /// <summary>
        /// Запасной текст заголовка.
        /// </summary>
        public string TitleFallback => _titleFallback;

        /// <summary>
        /// Ключ локализации основного текста.
        /// </summary>
        public string TextKey => _textKey;

        /// <summary>
        /// Запасной основной текст.
        /// </summary>
        public string TextFallback => _textFallback;

        /// <summary>
        /// Иконка подсказки или пусто.
        /// </summary>
        public Sprite Icon => _icon;

        /// <summary>
        /// Проверяет идентификатор и наличие хотя бы ключа или запасного текста для основного содержания.
        /// </summary>
        public override void Validate(List<string> problems, string context)
        {
            base.Validate(problems, context);

            if (string.IsNullOrWhiteSpace(_textKey) && string.IsNullOrWhiteSpace(_textFallback))
                problems.Add($"{context}: не заданы ни ключ текста, ни запасной текст");
        }
    }
}
