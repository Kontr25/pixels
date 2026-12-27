using System;
using System.Collections.Generic;

namespace Game.Shop
{
    /// <summary>
    /// Результат работы режима крафта: исход изготовления и список фактически потраченных ингредиентов.
    /// При отмене список расхода всегда пуст.
    /// </summary>
    public readonly struct CraftResult
    {
        /// <summary>
        /// Создаёт результат режима крафта с указанным исходом и списком фактически потраченных ингредиентов.
        /// </summary>
        public CraftResult(
            CraftOutcomeKind outcome,
            IReadOnlyList<RecipeIngredient> consumedIngredients = null)
        {
            Outcome = outcome;
            ConsumedIngredients = outcome == CraftOutcomeKind.Cancelled || consumedIngredients == null
                ? Array.Empty<RecipeIngredient>()
                : new List<RecipeIngredient>(consumedIngredients).AsReadOnly();
        }

        /// <summary>
        /// Исход изготовления товара.
        /// </summary>
        public CraftOutcomeKind Outcome { get; }

        /// <summary>
        /// Список фактически потраченных в крафте ингредиентов (всегда пуст при <see cref="CraftOutcomeKind.Cancelled"/>).
        /// </summary>
        public IReadOnlyList<RecipeIngredient> ConsumedIngredients { get; }
    }
}
