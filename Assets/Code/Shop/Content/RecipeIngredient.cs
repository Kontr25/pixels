using System;
using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Одна строка рецепта товара: строковый идентификатор ингредиента из <see cref="Game.Ids.IdCatalog"/>
    /// и требуемое количество штук (не меньше единицы).
    /// </summary>
    [Serializable]
    public sealed class RecipeIngredient
    {
        /// <summary>
        /// Идентификатор ингредиента из каталога ключей.
        /// </summary>
        [SerializeField, Tooltip("Идентификатор ингредиента из каталога ключей.")]
        private string _ingredientId;

        /// <summary>
        /// Требуемое количество штук ингредиента.
        /// </summary>
        [SerializeField, Min(1), Tooltip("Требуемое количество штук ингредиента (не меньше 1).")]
        private int _amount = 1;

        /// <summary>
        /// Создаёт пустую строку рецепта для сериализации Unity.
        /// </summary>
        public RecipeIngredient()
        {
        }

        /// <summary>
        /// Создаёт строку рецепта с указанным идентификатором ингредиента и количеством.
        /// </summary>
        public RecipeIngredient(string ingredientId, int amount)
        {
            _ingredientId = ingredientId ?? string.Empty;
            _amount = amount;
        }

        /// <summary>
        /// Идентификатор ингредиента.
        /// </summary>
        public string IngredientId => _ingredientId ?? string.Empty;

        /// <summary>
        /// Требуемое количество штук ингредиента.
        /// </summary>
        public int Amount => _amount;
    }
}
