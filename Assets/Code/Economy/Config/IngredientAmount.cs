using System;
using UnityEngine;

namespace Game.Economy
{
    /// <summary>
    /// Пара «идентификатор ингредиента + количество» для стартового склада, корзины и расчётов экономики.
    /// </summary>
    [Serializable]
    public sealed class IngredientAmount
    {
        /// <summary>
        /// Идентификатор ингредиента из каталога ключей.
        /// </summary>
        [SerializeField, Tooltip("Идентификатор ингредиента из каталога ключей.")]
        private string _ingredientId;

        /// <summary>
        /// Количество штук ингредиента.
        /// </summary>
        [SerializeField, Min(0), Tooltip("Количество штук ингредиента.")]
        private int _amount;

        /// <summary>
        /// Создаёт пустую пару для сериализации Unity.
        /// </summary>
        public IngredientAmount()
        {
        }

        /// <summary>
        /// Создаёт пару «ингредиент + количество».
        /// </summary>
        public IngredientAmount(string ingredientId, int amount)
        {
            _ingredientId = ingredientId ?? string.Empty;
            _amount = amount;
        }

        /// <summary>
        /// Идентификатор ингредиента.
        /// </summary>
        public string IngredientId => _ingredientId ?? string.Empty;

        /// <summary>
        /// Количество штук ингредиента.
        /// </summary>
        public int Amount => _amount;
    }
}
