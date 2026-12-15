using System;
using System.Collections.Generic;
using StarterKit.Localization;
using StarterKit.Tooltips;
using UnityEngine;

namespace Game.ShopView
{
    /// <summary>
    /// Запись внешнего вида и подсказки одного визуального варианта товара: иконка, ключ названия и ключ описания.
    /// Идентификатор наследуется от <see cref="TooltipEntry"/> и одновременно служит ключом подсказки.
    /// </summary>
    [Serializable]
    public sealed class ProductVariantLookEntry : TooltipEntry
    {
        /// <summary>
        /// Иконка варианта товара для слота выбора и окна подсказки.
        /// </summary>
        [SerializeField, Tooltip("Иконка варианта товара для слота и окна подсказки.")]
        private Sprite _icon;

        /// <summary>
        /// Ключ названия варианта товара в таблице локализации.
        /// </summary>
        [SerializeField, LocalizationKey, Tooltip("Ключ названия варианта товара в таблице локализации.")]
        private string _nameKey;

        /// <summary>
        /// Ключ описания варианта товара в таблице локализации.
        /// </summary>
        [SerializeField, LocalizationKey, Tooltip("Ключ описания варианта товара в таблице локализации.")]
        private string _descriptionKey;

        /// <summary>
        /// Иконка варианта товара.
        /// </summary>
        public Sprite Icon => _icon;

        /// <summary>
        /// Ключ названия варианта товара в локализации.
        /// </summary>
        public string NameKey => _nameKey;

        /// <summary>
        /// Ключ описания варианта товара в локализации.
        /// </summary>
        public string DescriptionKey => _descriptionKey;

        /// <summary>
        /// Проверяет заполненность идентификатора, иконки, ключа названия и ключа описания варианта товара.
        /// </summary>
        public override void Validate(List<string> problems, string context)
        {
            base.Validate(problems, context);

            if (_icon == null)
                problems.Add($"{context}: не задана иконка варианта товара");

            if (string.IsNullOrWhiteSpace(_nameKey))
                problems.Add($"{context}: пустой ключ названия варианта товара");

            if (string.IsNullOrWhiteSpace(_descriptionKey))
                problems.Add($"{context}: пустой ключ описания варианта товара");
        }
    }
}
