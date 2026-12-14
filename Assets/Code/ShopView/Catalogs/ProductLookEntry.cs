using System;
using System.Collections.Generic;
using StarterKit.Localization;
using StarterKit.Tooltips;
using UnityEngine;

namespace Game.ShopView
{
    /// <summary>
    /// Запись внешнего вида и подсказки одного товара: иконка, ключ названия и ключ описания.
    /// Идентификатор наследуется от <see cref="TooltipEntry"/> и одновременно служит ключом подсказки.
    /// </summary>
    [Serializable]
    public sealed class ProductLookEntry : TooltipEntry
    {
        /// <summary>
        /// Иконка товара для кнопки выбора и окна подсказки.
        /// </summary>
        [SerializeField, Tooltip("Иконка товара для слота и окна подсказки.")]
        private Sprite _icon;

        /// <summary>
        /// Ключ названия товара в словаре локализации.
        /// </summary>
        [SerializeField, LocalizationKey, Tooltip("Ключ названия товара в таблице локализации.")]
        private string _nameKey;

        /// <summary>
        /// Ключ краткого описания товара в словаре локализации.
        /// </summary>
        [SerializeField, LocalizationKey, Tooltip("Ключ описания товара в таблице локализации.")]
        private string _descriptionKey;

        /// <summary>
        /// Иконка товара.
        /// </summary>
        public Sprite Icon => _icon;

        /// <summary>
        /// Ключ названия товара в локализации.
        /// </summary>
        public string NameKey => _nameKey;

        /// <summary>
        /// Ключ описания товара в локализации.
        /// </summary>
        public string DescriptionKey => _descriptionKey;

        /// <summary>
        /// Проверяет заполненность идентификатора, иконки, ключа названия и ключа описания товара.
        /// </summary>
        public override void Validate(List<string> problems, string context)
        {
            base.Validate(problems, context);

            if (_icon == null)
                problems.Add($"{context}: не задана иконка товара");

            if (string.IsNullOrWhiteSpace(_nameKey))
                problems.Add($"{context}: пустой ключ названия товара");

            if (string.IsNullOrWhiteSpace(_descriptionKey))
                problems.Add($"{context}: пустой ключ описания товара");
        }
    }
}
