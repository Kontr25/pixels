using Game.Modifiers;
using System;
using System.Collections.Generic;

namespace Game.Shop
{
    /// <summary>
    /// Неизменяемый итог обслуживания одного гостя: вид результата, выбранный товар и вариант,
    /// изменения валют, фактически потраченные ингредиенты и имена сцен реакции или ухода.
    /// </summary>
    public sealed class ServiceOutcome
    {
        /// <summary>
        /// Создаёт неизменяемый итог обслуживания.
        /// </summary>
        public ServiceOutcome(
            ServiceResultKind resultKind,
            string productId,
            int coinsDelta,
            int lustDelta,
            string reactionScene,
            string extraDialogScene,
            string leaveScene,
            string leaveTextKey,
            string variantId = "",
            IReadOnlyList<RecipeIngredient> consumedIngredients = null)
        {
            ResultKind = resultKind;
            ProductId = productId ?? string.Empty;
            VariantId = variantId ?? string.Empty;
            CoinsDelta = coinsDelta;
            LustDelta = lustDelta;
            ReactionScene = reactionScene ?? string.Empty;
            ExtraDialogScene = extraDialogScene ?? string.Empty;
            LeaveScene = leaveScene ?? string.Empty;
            LeaveTextKey = leaveTextKey ?? string.Empty;
            ConsumedIngredients = consumedIngredients == null || consumedIngredients.Count == 0
                ? Array.Empty<RecipeIngredient>()
                : new List<RecipeIngredient>(consumedIngredients).AsReadOnly();
        }

        /// <summary>
        /// Вид результата обслуживания.
        /// </summary>
        public ServiceResultKind ResultKind { get; }

        /// <summary>
        /// Идентификатор выбранного товара или пустая строка при уходе до выбора товара.
        /// </summary>
        public string ProductId { get; }

        /// <summary>
        /// Идентификатор выбранного визуального варианта товара или пустая строка.
        /// </summary>
        public string VariantId { get; }

        /// <summary>
        /// Изменение монет игрока (может быть отрицательным при штрафе).
        /// </summary>
        public int CoinsDelta { get; }

        /// <summary>
        /// Изменение похоти игрока (может быть отрицательным при штрафе).
        /// </summary>
        public int LustDelta { get; }

        /// <summary>
        /// Имя сцены реакции при успешном обслуживании.
        /// </summary>
        public string ReactionScene { get; }

        /// <summary>
        /// Имя необязательного дополнительного диалога после сцены реакции.
        /// </summary>
        public string ExtraDialogScene { get; }

        /// <summary>
        /// Имя сцены ухода при провале обслуживания.
        /// </summary>
        public string LeaveScene { get; }

        /// <summary>
        /// Ключ локализации реплики ухода для панели-заглушки.
        /// </summary>
        public string LeaveTextKey { get; }

        /// <summary>
        /// Список фактически потраченных ингредиентов, подлежащих списанию со склада.
        /// </summary>
        public IReadOnlyList<RecipeIngredient> ConsumedIngredients { get; }

        /// <summary>Успех обычного или приоритетного заказа.</summary>
        public bool IsSuccess => ResultKind == ServiceResultKind.SuccessRegular
            || ResultKind == ServiceResultKind.SuccessIdeal;

        /// <summary>Формирует штраф за отказ до начала дедукции.</summary>
        internal static ServiceOutcome Refusal(OrderAsset order)
        {
            return new ServiceOutcome(
                ServiceResultKind.Refused,
                string.Empty,
                -order.RefuseCoinsPenalty,
                -order.RefuseLustPenalty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty);
        }

        /// <summary>Применяет приоритет ровно один раз до модификаторов награды.</summary>
        internal static ServiceOutcome Success(OrderHypothesis hypothesis, OrderProductOption option,
            CampaignConfig campaign, VisitParameters parameters, CraftResult craftResult)
        {
            var isIdeal = hypothesis.Role == DeductionOptionRole.Priority
                || option.Role == DeductionOptionRole.Priority;
            var multiplier = isIdeal ? (double)campaign.PriorityRewardMultiplier : 1d;
            var baseCoins = option.CoinsReward * multiplier;
            var baseLust = option.LustReward * multiplier;
            var coins = ModifierEvaluator.EvaluateRoundedInt(
                baseCoins,
                parameters.CoinsPercentSum,
                parameters.CoinsFlatSum,
                0,
                int.MaxValue);
            var lust = ModifierEvaluator.EvaluateRoundedInt(
                baseLust,
                parameters.LustPercentSum,
                parameters.LustFlatSum,
                0,
                int.MaxValue);

            return new ServiceOutcome(
                isIdeal ? ServiceResultKind.SuccessIdeal : ServiceResultKind.SuccessRegular,
                option.Product.Id,
                coins,
                lust,
                option.ReactionScene,
                option.ExtraDialogScene,
                string.Empty,
                string.Empty,
                option.VariantId,
                craftResult.ConsumedIngredients);
        }

        /// <summary>Выбирает сцену или реплику ухода и рассчитывает штраф.</summary>
        internal static ServiceOutcome Failure(OrderAsset order, GuestAsset guest, CampaignConfig campaign,
            OrderProductOption option, Random random, ServiceResultKind failureKind,
            IReadOnlyList<RecipeIngredient> consumedIngredients)
        {
            var leaveScene = PickRandomNonEmpty(random,
                order.LeaveScenes,
                guest.DefaultLeaveScenes,
                campaign.FallbackLeaveScenes);
            var leaveTextKey = string.IsNullOrEmpty(leaveScene)
                ? PickRandomNonEmpty(random, guest.DefaultLeaveTextKeys, campaign.FallbackLeaveTextKeys)
                : string.Empty;

            return new ServiceOutcome(
                failureKind,
                option != null && option.Product != null
                    ? option.Product.Id
                    : string.Empty,
                -order.FailCoinsPenalty,
                -order.FailLustPenalty,
                string.Empty,
                string.Empty,
                leaveScene,
                leaveTextKey,
                option != null ? option.VariantId : string.Empty,
                consumedIngredients);
        }

        /// <summary>
        /// Выбирает случайную непустую строку из первого непустого источника по порядку приоритета.
        /// </summary>
        private static string PickRandomNonEmpty(Random random, params IReadOnlyList<string>[] sources)
        {
            var candidates = new List<string>();

            for (var sourceIndex = 0; sourceIndex < sources.Length; sourceIndex++)
            {
                var source = sources[sourceIndex];

                if (source == null)
                    continue;

                candidates.Clear();

                for (var index = 0; index < source.Count; index++)
                    if (!string.IsNullOrWhiteSpace(source[index]))
                        candidates.Add(source[index]);

                if (candidates.Count > 0)
                    return candidates[random.Next(candidates.Count)];
            }

            return string.Empty;
        }
    }
}
