using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Описание одного визуального варианта (скина) базового товара: уникальный идентификатор варианта,
    /// режим вычисления рецепта и опциональный список ингредиентов варианта.
    /// </summary>
    [Serializable]
    public sealed class ProductVariantDefinition
    {
        /// <summary>
        /// Уникальный идентификатор варианта товара из каталога ключей.
        /// </summary>
        [SerializeField, Tooltip("Уникальный идентификатор варианта товара из каталога ключей.")]
        private string _variantId;

        /// <summary>
        /// Режим расчёта рецепта варианта относительно базового рецепта товара.
        /// </summary>
        [SerializeField, Tooltip("Как формируется рецепт варианта: как у базового, добавить к базовому или заменить.")]
        private ProductVariantRecipeMode _recipeMode;

        /// <summary>
        /// Ингредиенты варианта для режимов <see cref="ProductVariantRecipeMode.AddToBase"/> и <see cref="ProductVariantRecipeMode.ReplaceBase"/>.
        /// </summary>
        [SerializeField, Tooltip("Ингредиенты варианта (для режимов AddToBase и ReplaceBase; для UseBase оставить пустым).")]
        private List<RecipeIngredient> _recipeIngredients = new List<RecipeIngredient>();

        /// <summary>
        /// Создаёт пустой вариант товара для сериализации Unity.
        /// </summary>
        public ProductVariantDefinition()
        {
        }

        /// <summary>
        /// Создаёт описание варианта товара с указанным ключом, режимом рецепта и списком ингредиентов.
        /// </summary>
        public ProductVariantDefinition(
            string variantId,
            ProductVariantRecipeMode recipeMode = ProductVariantRecipeMode.UseBase,
            IEnumerable<RecipeIngredient> recipeIngredients = null)
        {
            _variantId = variantId ?? string.Empty;
            _recipeMode = recipeMode;
            _recipeIngredients = recipeIngredients != null
                ? new List<RecipeIngredient>(recipeIngredients)
                : new List<RecipeIngredient>();
        }

        /// <summary>
        /// Уникальный идентификатор варианта товара.
        /// </summary>
        public string VariantId => _variantId ?? string.Empty;

        /// <summary>
        /// Режим расчёта рецепта варианта.
        /// </summary>
        public ProductVariantRecipeMode RecipeMode => _recipeMode;

        /// <summary>Доступ к коллекции RecipeIngredients без команд изменения.</summary>
        private ReadOnlyListCache<RecipeIngredient> _recipeIngredientsView;

        /// <summary>
        /// Список ингредиентов варианта (только чтение).
        /// </summary>
        public IReadOnlyList<RecipeIngredient> RecipeIngredients => _recipeIngredientsView.Read(_recipeIngredients);
    }
}
