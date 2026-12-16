using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Modifiers
{
    /// <summary>
    /// Чистый расчётчик итоговых значений параметров по формуле База * (1 + Сумма% / 100) + Сумма плоских
    /// с защитой от неконечных чисел, недопустимых операций и переполнения целых типов.
    /// </summary>
    public static class ModifierEvaluator
    {
        /// <summary>
        /// Собирает сумму процентных и плоских модификаторов для указанной цели.
        /// Невалидные записи (null, NaN/Infinity, Percent для FreeIngredientChance) пропускаются с предупреждением.
        /// </summary>
        public static void SumTarget(
            IReadOnlyList<ModifierEntry> modifiers,
            ModifierTarget target,
            out double percentSum,
            out double flatSum)
        {
            percentSum = 0d;
            flatSum = 0d;

            if (modifiers == null || modifiers.Count == 0)
                return;

            for (var index = 0; index < modifiers.Count; index++)
            {
                var entry = modifiers[index];

                if (entry == null)
                {
                    Debug.LogWarning(
                        $"ModifierEvaluator: пропущена пустая запись модификатора в позиции {index} для цели {target}.");
                    continue;
                }

                if (entry.Target != target)
                    continue;

                if (float.IsNaN(entry.Value) || float.IsInfinity(entry.Value))
                {
                    Debug.LogWarning(
                        $"ModifierEvaluator: неконечное значение ({entry.Value}) для цели {target} из источника '{FormatSource(entry)}'; запись пропущена.");
                    continue;
                }

                if (target == ModifierTarget.FreeIngredientChance && entry.Operation == ModifierOperation.Percent)
                {
                    Debug.LogWarning(
                        $"ModifierEvaluator: операция Percent недопустима для цели FreeIngredientChance (источник '{FormatSource(entry)}'); запись пропущена.");
                    continue;
                }

                if (entry.Operation == ModifierOperation.Percent)
                {
                    percentSum += entry.Value;
                }
                else if (entry.Operation == ModifierOperation.Flat)
                {
                    flatSum += entry.Value;
                }
                else
                {
                    Debug.LogWarning(
                        $"ModifierEvaluator: неизвестная операция ({entry.Operation}) для цели {target} из источника '{FormatSource(entry)}'; запись пропущена.");
                }
            }
        }

        /// <summary>
        /// Вычисляет итоговое значение в double по формуле База * (1 + percentSum / 100) + flatSum.
        /// </summary>
        public static double Evaluate(double baseValue, double percentSum, double flatSum)
        {
            if (double.IsNaN(baseValue) || double.IsInfinity(baseValue))
                return 0d;

            var safePercent = double.IsNaN(percentSum) || double.IsInfinity(percentSum) ? 0d : percentSum;
            var safeFlat = double.IsNaN(flatSum) || double.IsInfinity(flatSum) ? 0d : flatSum;
            return baseValue * (1d + safePercent / 100d) + safeFlat;
        }

        /// <summary>
        /// Вычисляет итоговое значение для цели по переданному списку модификаторов.
        /// </summary>
        public static double Evaluate(
            double baseValue,
            IReadOnlyList<ModifierEntry> modifiers,
            ModifierTarget target)
        {
            SumTarget(modifiers, target, out var percentSum, out var flatSum);
            return Evaluate(baseValue, percentSum, flatSum);
        }

        /// <summary>
        /// Вычисляет итоговое значение с математическим округлением (AwayFromZero) и безопасным зажимом в [minValue, maxValue].
        /// </summary>
        public static int EvaluateRoundedInt(
            double baseValue,
            double percentSum,
            double flatSum,
            int minValue,
            int maxValue)
        {
            if (maxValue < minValue)
                maxValue = minValue;

            var raw = Evaluate(baseValue, percentSum, flatSum);

            if (double.IsNaN(raw))
                return minValue;

            if (raw <= minValue)
                return minValue;

            if (raw >= maxValue)
                return maxValue;

            var rounded = Math.Round(raw, MidpointRounding.AwayFromZero);

            if (rounded <= minValue)
                return minValue;

            if (rounded >= maxValue)
                return maxValue;

            return (int)rounded;
        }

        /// <summary>
        /// Вычисляет итоговое значение в float с безопасным зажимом в [minValue, maxValue].
        /// </summary>
        public static float EvaluateClampedFloat(
            double baseValue,
            double percentSum,
            double flatSum,
            float minValue,
            float maxValue)
        {
            if (maxValue < minValue)
                maxValue = minValue;

            var raw = Evaluate(baseValue, percentSum, flatSum);

            if (double.IsNaN(raw) || raw <= minValue)
                return minValue;

            if (double.IsInfinity(raw) || raw >= maxValue)
                return maxValue;

            return (float)raw;
        }

        /// <summary>
        /// Возвращает читаемый ключ источника модификатора для диагностических сообщений.
        /// </summary>
        private static string FormatSource(ModifierEntry entry)
        {
            return string.IsNullOrEmpty(entry.SourceKey) ? "(без ключа)" : entry.SourceKey;
        }
    }
}
