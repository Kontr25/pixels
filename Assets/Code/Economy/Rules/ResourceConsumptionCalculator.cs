using System;
using System.Collections.Generic;

namespace Game.Economy
{
    /// <summary>
    /// Точка расчёта фактического расхода ингредиентов по рецепту с учётом детерминированного множителя расхода
    /// и вероятностного шанса бесплатной экономии одной случайной единицы ингредиента.
    /// </summary>
    public static class ResourceConsumptionCalculator
    {
        /// <summary>
        /// Вычисляет фактический расход по рецепту с указанным множителем расхода и правилом округления
        /// без вероятностной экономии. Гарантирует неотрицательные значения и защиту от переполнения <see cref="int.MaxValue"/>.
        /// </summary>
        public static List<IngredientAmount> CalculateConsumption(
            IReadOnlyList<IngredientAmount> recipe,
            float consumptionMultiplier = 1f,
            ResourceRoundingMode roundingMode = ResourceRoundingMode.RoundUp)
        {
            return CalculateConsumption(recipe, consumptionMultiplier, roundingMode, 0f, null);
        }

        /// <summary>
        /// Вычисляет фактический расход по рецепту в два шага: сначала применяет множитель расхода с округлением,
        /// затем при ненулевом шансе <paramref name="freeIngredientChancePercent"/> (0..100) делает один бросок
        /// и при успехе убирает ровно 1 случайную единицу ингредиента, выбранную равновероятно среди всех оставшихся штук.
        /// </summary>
        public static List<IngredientAmount> CalculateConsumption(
            IReadOnlyList<IngredientAmount> recipe,
            float consumptionMultiplier,
            ResourceRoundingMode roundingMode,
            float freeIngredientChancePercent,
            Random random)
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

            ApplyFreeIngredientChance(result, freeIngredientChancePercent, random);
            return result;
        }

        /// <summary>
        /// При ненулевом шансе экономии делает один бросок в [0, 100) и при выпадении строго ниже шанса
        /// уменьшает на 1 одну случайную единицу ингредиента (равновероятно по всем штукам рецепта).
        /// </summary>
        private static void ApplyFreeIngredientChance(
            List<IngredientAmount> adjusted,
            float freeIngredientChancePercent,
            Random random)
        {
            if (adjusted.Count == 0
                || float.IsNaN(freeIngredientChancePercent)
                || float.IsInfinity(freeIngredientChancePercent)
                || freeIngredientChancePercent <= 0f)
            {
                return;
            }

            var chance = freeIngredientChancePercent >= 100f ? 100d : (double)freeIngredientChancePercent;
            var rng = random ?? new Random();
            var roll = rng.NextDouble() * 100d;

            if (roll >= chance)
                return;

            long totalUnits = 0;

            for (var index = 0; index < adjusted.Count; index++)
                totalUnits += adjusted[index].Amount;

            if (totalUnits <= 0)
                return;

            long pickedUnit;

            if (totalUnits <= int.MaxValue)
            {
                pickedUnit = rng.Next((int)totalUnits);
            }
            else
            {
                pickedUnit = (long)(rng.NextDouble() * totalUnits);

                if (pickedUnit >= totalUnits)
                    pickedUnit = totalUnits - 1;
            }

            for (var index = 0; index < adjusted.Count; index++)
            {
                var current = adjusted[index];

                if (pickedUnit < current.Amount)
                {
                    var remaining = current.Amount - 1;

                    if (remaining > 0)
                        adjusted[index] = new IngredientAmount(current.IngredientId, remaining);
                    else
                        adjusted.RemoveAt(index);

                    return;
                }

                pickedUnit -= current.Amount;
            }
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
