using System;
using System.Collections.Generic;
using StarterKit.Localization;
using StarterKit.Tooltips;
using UnityEngine;

namespace Game.ShopView
{
    /// <summary>
    /// Запись внешнего вида и подсказки одного ингредиента: иконка, ключ названия и ключ описания.
    /// Идентификатор наследуется от <see cref="TooltipEntry"/> и одновременно служит ключом подсказки.
    /// </summary>
    [Serializable]
    public sealed class IngredientLookEntry : TooltipEntry
    {
        /// <summary>
        /// Иконка ингредиента для панели магазина и окна подсказки.
        /// </summary>
        [SerializeField, Tooltip("Иконка ингредиента для списка магазина и окна подсказки.")]
        private Sprite _icon;

        /// <summary>
        /// Ключ названия ингредиента в таблице локализации.
        /// </summary>
        [SerializeField, LocalizationKey, Tooltip("Ключ названия ингредиента в таблице локализации.")]
        private string _nameKey;

        /// <summary>
        /// Ключ описания ингредиента в таблице локализации.
        /// </summary>
        [SerializeField, LocalizationKey, Tooltip("Ключ описания ингредиента в таблице локализации.")]
        private string _descriptionKey;

        /// <summary>
        /// Иконка ингредиента.
        /// </summary>
        public Sprite Icon => _icon;

        /// <summary>
        /// Ключ названия ингредиента в локализации.
        /// </summary>
        public string NameKey => _nameKey;

        /// <summary>
        /// Ключ описания ингредиента в локализации.
        /// </summary>
        public string DescriptionKey => _descriptionKey;

        /// <summary>
        /// Проверяет заполненность идентификатора, иконки, ключа названия и ключа описания ингредиента.
        /// </summary>
        public override void Validate(List<string> problems, string context)
        {
            base.Validate(problems, context);

            if (_icon == null)
                problems.Add($"{context}: не задана иконка ингредиента");

            if (string.IsNullOrWhiteSpace(_nameKey))
                problems.Add($"{context}: пустой ключ названия ингредиента");

            if (string.IsNullOrWhiteSpace(_descriptionKey))
                problems.Add($"{context}: пустой ключ описания ингредиента");
        }
    }
}
