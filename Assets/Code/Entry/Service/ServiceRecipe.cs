using System;
using System.Collections.Generic;
using Game.Economy;
using Game.Shop;

namespace Game.Entry
{
    /// <summary>Переводит рецепт магазина в количества для правил экономики.</summary>
    internal static class ServiceRecipe
    {
        /// <summary>Рассчитывает потребность без случайной экономии.</summary>
        public static List<IngredientAmount> Required(OrderProductOption option, float multiplier)
        {
            return Calculate(option.Product.GetEffectiveRecipe(option.VariantId), multiplier, 0f, null);
        }

        /// <summary>Применяет множитель и при завершении крафта учитывает шанс экономии.</summary>
        public static List<IngredientAmount> Calculate(IReadOnlyList<RecipeIngredient> recipe,
            float multiplier, float chance, System.Random random)
        {
            var baseAmounts = new List<IngredientAmount>(recipe.Count);

            for (var index = 0; index < recipe.Count; index++)
            {
                var line = recipe[index];

                if (line != null && !string.IsNullOrWhiteSpace(line.IngredientId) && line.Amount > 0)
                    baseAmounts.Add(new IngredientAmount(line.IngredientId, line.Amount));
            }

            return ResourceConsumptionCalculator.CalculateConsumption(
                baseAmounts, multiplier, ResourceRoundingMode.RoundUp, chance, random);
        }
    }
}
