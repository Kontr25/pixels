using System;
using System.Collections.Generic;
using Game.Modifiers;

namespace Game.Shop
{
    /// <summary>
    /// Чистый расчётчик снимка <see cref="VisitParameters"/> по базовым конфигам и списку активных модификаторов
    /// по формуле База * (1 + Сумма% / 100) + Сумма плоских с защитными границами (Inv-1, Inv-2).
    /// </summary>
    public static class VisitParametersCalculator
    {
        /// <summary>
        /// Вычисляет неизменяемый снимок параметров для указанного визита, не мутируя исходные конфиги.
        /// </summary>
        public static VisitParameters Calculate(
            CampaignConfig campaignConfig,
            BiomeConfig biomeConfig,
            PlannedVisit visit,
            IReadOnlyList<ModifierEntry> modifiers)
        {
            if (campaignConfig == null)
                throw new ArgumentNullException(nameof(campaignConfig));

            if (visit == null)
                throw new ArgumentNullException(nameof(visit));

            var moodMax = Math.Max(1, campaignConfig.MoodMax);
            var basePenalty = Math.Max(1, campaignConfig.WrongChoiceMoodPenalty);
            var baseTime = biomeConfig != null ? biomeConfig.ServiceTimeSeconds : 0f;
            var minServiceTime = !float.IsNaN(campaignConfig.MinServiceTimeSeconds)
                && !float.IsInfinity(campaignConfig.MinServiceTimeSeconds)
                && campaignConfig.MinServiceTimeSeconds >= 1f
                ? campaignConfig.MinServiceTimeSeconds
                : 1f;

            var timerDisabled = float.IsNaN(baseTime)
                || float.IsInfinity(baseTime)
                || baseTime <= 0f
                || visit.DisableTimer
                || (visit.Guest.ClientType == GuestClientType.Story && campaignConfig.DisableTimerForStoryGuests);

            var hasTimer = !timerDisabled;
            var serviceTimeSeconds = 0f;

            if (hasTimer)
            {
                ModifierEvaluator.SumTarget(modifiers, ModifierTarget.ServiceTime, out var timePercent, out var timeFlat);
                serviceTimeSeconds = ModifierEvaluator.EvaluateClampedFloat(
                    baseTime,
                    timePercent,
                    timeFlat,
                    minServiceTime,
                    float.MaxValue);
            }

            ModifierEvaluator.SumTarget(modifiers, ModifierTarget.StartMood, out var startMoodPercent, out var startMoodFlat);
            var startMood = ModifierEvaluator.EvaluateRoundedInt(
                moodMax,
                startMoodPercent,
                startMoodFlat,
                1,
                moodMax);

            ModifierEvaluator.SumTarget(modifiers, ModifierTarget.WrongChoiceMoodPenalty, out var penaltyPercent, out var penaltyFlat);
            var wrongChoicePenalty = ModifierEvaluator.EvaluateRoundedInt(
                basePenalty,
                penaltyPercent,
                penaltyFlat,
                1,
                moodMax);

            ModifierEvaluator.SumTarget(modifiers, ModifierTarget.CoinsReward, out var coinsPercent, out var coinsFlat);
            ModifierEvaluator.SumTarget(modifiers, ModifierTarget.LustReward, out var lustPercent, out var lustFlat);

            ModifierEvaluator.SumTarget(modifiers, ModifierTarget.ResourceConsumption, out var consumptionPercent, out var consumptionFlat);
            var consumptionMultiplier = ModifierEvaluator.EvaluateClampedFloat(
                1d,
                consumptionPercent,
                consumptionFlat,
                0f,
                float.MaxValue);

            ModifierEvaluator.SumTarget(modifiers, ModifierTarget.FreeIngredientChance, out _, out var freeChanceFlat);
            var freeChancePercent = ModifierEvaluator.EvaluateClampedFloat(
                0d,
                0d,
                freeChanceFlat,
                0f,
                100f);

            return new VisitParameters(
                hasTimer,
                serviceTimeSeconds,
                moodMax,
                startMood,
                wrongChoicePenalty,
                ToClampedFloat(coinsPercent),
                ToClampedFloat(coinsFlat),
                ToClampedFloat(lustPercent),
                ToClampedFloat(lustFlat),
                consumptionMultiplier,
                freeChancePercent);
        }

        /// <summary>
        /// Безопасно приводит double к конечному float без переполнения в Infinity.
        /// </summary>
        private static float ToClampedFloat(double value)
        {
            if (double.IsNaN(value))
                return 0f;

            if (value >= float.MaxValue)
                return float.MaxValue;

            if (value <= float.MinValue)
                return float.MinValue;

            return (float)value;
        }
    }
}
