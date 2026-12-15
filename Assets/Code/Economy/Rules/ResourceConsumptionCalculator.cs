using System;
using System.Collections.Generic;

namespace Game.Economy
{
    /// <summary>
    /// Точка расчёта фактического расхода ингредиентов по рецепту с учётом модификатора экономии ресурса
    /// (по умолчанию 100% рецепта; в узлах 04–05 сюда передаётся активный модификатор расхода).
    /// </summary>
    public static class ResourceConsumptionCalculator
    {
        /// <summary>
        /// Вычисляет фактический расход по рецепту с указанным множителем расхода и правилом округления.
        /// Гарантирует неотрицательные значения и защиту от переполнения <see cref="int.MaxValue"/>.
        /// </summary>
        public static List<IngredientAmount> CalculateConsumption(
            IReadOnlyList<IngredientAmount> recipe,
            float consumptionMultiplier = 1f,
            ResourceRoundingMode roundingMode = ResourceRoundingMode.RoundUp)
        {
            var result = new List<IngredientAmount>();

            if (recipe == null || recipe.Count == 0)
                return result;

            if (float.IsNaN(consumptionMultiplier) || float.IsInfinity(consumptionMultiplier) || consumptionMultiplier <= 0f)
                return result;

            for (var index = 0; index < recipe.Count; index++)
            {
                var item = recipe[index];

                if (item == null || string.IsNullOrWhiteSpace(item.IngredientId) || item.Amount <= 0)
                    continue;

                var amount = ComputeAdjustedAmount(item.Amount, consumptionMultiplier, roundingMode);

                if (amount > 0)
                    result.Add(new IngredientAmount(item.IngredientId, amount));
            }

            return result;
        }

        /// <summary>
        /// Применяет множитель и правило округления к одному количеству ингредиента с ограничением диапазона.
        /// </summary>
        private static int ComputeAdjustedAmount(
            int baseAmount,
            float consumptionMultiplier,
            ResourceRoundingMode roundingMode)
        {
            if (Math.Abs(consumptionMultiplier - 1f) < 1e-6f)
                return baseAmount;

            var scaled = baseAmount * (double)consumptionMultiplier;
            double rounded;

            switch (roundingMode)
            {
                case ResourceRoundingMode.RoundNearest:
                    rounded = Math.Round(scaled, MidpointRounding.AwayFromZero);
                    break;
                case ResourceRoundingMode.RoundDown:
                    rounded = Math.Floor(scaled);
                    break;
                default:
                    rounded = Math.Ceiling(scaled);
                    break;
            }

            if (rounded <= 0d)
                return 0;

            return rounded >= int.MaxValue ? int.MaxValue : (int)rounded;
        }
    }
}
