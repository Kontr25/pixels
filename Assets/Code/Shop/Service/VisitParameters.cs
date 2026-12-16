using System;

namespace Game.Shop
{
    /// <summary>
    /// Зафиксированный неизменяемый снимок эффективных параметров одного визита после применения всех модификаторов.
    /// Гарантирует соблюдение защитных границ (Inv-2).
    /// </summary>
    public sealed class VisitParameters
    {
        /// <summary>
        /// Создаёт неизменяемый снимок параметров визита с проверкой защитных границ.
        /// </summary>
        public VisitParameters(
            bool hasTimer,
            float serviceTimeSeconds,
            int moodMax,
            int startMood,
            int wrongChoiceMoodPenalty,
            float coinsPercentSum,
            float coinsFlatSum,
            float lustPercentSum,
            float lustFlatSum,
            float resourceConsumptionMultiplier,
            float freeIngredientChancePercent)
        {
            MoodMax = moodMax < 1 ? 1 : moodMax;
            StartMood = ClampInt(startMood, 1, MoodMax);
            WrongChoiceMoodPenalty = ClampInt(wrongChoiceMoodPenalty, 1, MoodMax);

            var validTime = hasTimer
                && !float.IsNaN(serviceTimeSeconds)
                && !float.IsInfinity(serviceTimeSeconds)
                && serviceTimeSeconds > 0f;
            HasTimer = validTime;
            ServiceTimeSeconds = validTime ? serviceTimeSeconds : 0f;

            CoinsPercentSum = SanitizeFinite(coinsPercentSum);
            CoinsFlatSum = SanitizeFinite(coinsFlatSum);
            LustPercentSum = SanitizeFinite(lustPercentSum);
            LustFlatSum = SanitizeFinite(lustFlatSum);
            ResourceConsumptionMultiplier = SanitizeNonNegative(resourceConsumptionMultiplier, 1f);
            FreeIngredientChancePercent = ClampFloat(freeIngredientChancePercent, 0f, 100f);
        }

        /// <summary>
        /// Включён ли таймер обслуживания для этого визита.
        /// </summary>
        public bool HasTimer { get; }

        /// <summary>
        /// Итоговая длительность таймера обслуживания в секундах (0 при выключенном таймере).
        /// </summary>
        public float ServiceTimeSeconds { get; }

        /// <summary>
        /// Максимальное настроение гостя для этого визита.
        /// </summary>
        public int MoodMax { get; }

        /// <summary>
        /// Стартовое настроение гостя при входе в магазин (в диапазоне 1..MoodMax).
        /// </summary>
        public int StartMood { get; }

        /// <summary>
        /// Итоговый штраф настроения за одну ошибку выбора (в диапазоне 1..MoodMax).
        /// </summary>
        public int WrongChoiceMoodPenalty { get; }

        /// <summary>
        /// Сумма процентных модификаторов награды в монетах.
        /// </summary>
        public float CoinsPercentSum { get; }

        /// <summary>
        /// Сумма плоских модификаторов награды в монетах.
        /// </summary>
        public float CoinsFlatSum { get; }

        /// <summary>
        /// Сумма процентных модификаторов награды в похоти.
        /// </summary>
        public float LustPercentSum { get; }

        /// <summary>
        /// Сумма плоских модификаторов награды в похоти.
        /// </summary>
        public float LustFlatSum { get; }

        /// <summary>
        /// Детерминированный множитель расхода ингредиентов рецепта (не ниже 0; база 1.0).
        /// </summary>
        public float ResourceConsumptionMultiplier { get; }

        /// <summary>
        /// Вероятностный шанс в процентных пунктах (0..100) сэкономить 1 случайную штуку ингредиента при крафте.
        /// </summary>
        public float FreeIngredientChancePercent { get; }

        /// <summary>
        /// Создаёт базовый снимок параметров без модификаторов и без таймера по настройкам кампании.
        /// </summary>
        public static VisitParameters CreateDefault(CampaignConfig campaignConfig)
        {
            if (campaignConfig == null)
                throw new ArgumentNullException(nameof(campaignConfig));

            var moodMax = Math.Max(1, campaignConfig.MoodMax);
            var penalty = ClampInt(campaignConfig.WrongChoiceMoodPenalty, 1, moodMax);
            return new VisitParameters(
                hasTimer: false,
                serviceTimeSeconds: 0f,
                moodMax: moodMax,
                startMood: moodMax,
                wrongChoiceMoodPenalty: penalty,
                coinsPercentSum: 0f,
                coinsFlatSum: 0f,
                lustPercentSum: 0f,
                lustFlatSum: 0f,
                resourceConsumptionMultiplier: 1f,
                freeIngredientChancePercent: 0f);
        }

        /// <summary>
        /// Зажимает целое значение в указанный закрытый интервал.
        /// </summary>
        private static int ClampInt(int value, int min, int max)
        {
            if (value < min)
                return min;

            return value > max ? max : value;
        }

        /// <summary>
        /// Возвращает конечное значение или 0 при NaN/Infinity.
        /// </summary>
        private static float SanitizeFinite(float value)
        {
            return float.IsNaN(value) || float.IsInfinity(value) ? 0f : value;
        }

        /// <summary>
        /// Возвращает конечное неотрицательное значение или запасное при NaN/Infinity.
        /// </summary>
        private static float SanitizeNonNegative(float value, float fallbackOnInvalid)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                return fallbackOnInvalid;

            return value < 0f ? 0f : value;
        }

        /// <summary>
        /// Зажимает вещественное значение в [min, max]; неконечные значения приводятся к min.
        /// </summary>
        private static float ClampFloat(float value, float min, float max)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value < min)
                return min;

            return value > max ? max : value;
        }
    }
}
