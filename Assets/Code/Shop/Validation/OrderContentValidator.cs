using System;
using System.Collections.Generic;
using Game.Ids;
using Game.Modifiers;

namespace Game.Shop
{
    /// <summary>Проверяет заказы, ответы и источники реплик ухода.</summary>
    internal static class OrderContentValidator
    {
        /// <summary>
        /// Минимально допустимое число гипотез в заказе.
        /// </summary>
        private const int MinHypotheses = 1;

        /// <summary>
        /// Максимально допустимое число гипотез в заказе.
        /// </summary>
        private const int MaxHypotheses = 4;

        /// <summary>
        /// Минимально допустимое число товаров у допустимой гипотезы.
        /// </summary>
        private const int MinProducts = 1;

        /// <summary>
        /// Максимально допустимое число товаров в одном списке.
        /// </summary>
        private const int MaxProducts = 6;

        /// <summary>
        /// Проверяет структуру одного заказа (один раз за проход валидации) и уникальность его ID в кампании.
        /// </summary>
        internal static void ValidateOrderOnce(OrderAsset order, ValidationState state)
        {
            if (!state.ValidatedOrders.Add(order))
                return;

            if (string.IsNullOrWhiteSpace(order.Id))
            {
                state.Problems.Add($"OrderAsset '{order.name}': пустой идентификатор заказа.");
            }
            else
            {
                if (state.SeenOrderById.TryGetValue(order.Id, out var existingOrder) && existingOrder != order)
                    state.Problems.Add(
                        $"OrderAsset '{order.name}': дубликат идентификатора заказа '{order.Id}' в кампании (уже используется в '{existingOrder.name}').");
                else
                    state.SeenOrderById[order.Id] = order;

                state.IdCheck?.Check(IdFieldKind.Order, order.Id, $"OrderAsset '{order.name}'._id");
            }

            var hypotheses = order.Hypotheses;

            if (hypotheses.Count < MinHypotheses || hypotheses.Count > MaxHypotheses)
                state.Problems.Add(
                    $"OrderAsset '{order.name}': число гипотез должно быть от {MinHypotheses} до {MaxHypotheses} (сейчас {hypotheses.Count}).");

            var hasValidHypothesis = false;
            var defaultListValidated = false;

            for (var index = 0; index < hypotheses.Count; index++)
            {
                var hypothesis = hypotheses[index];

                if (hypothesis == null)
                {
                    state.Problems.Add($"OrderAsset '{order.name}': гипотеза {index} не задана.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(hypothesis.TextKey))
                    state.Problems.Add($"OrderAsset '{order.name}': у гипотезы {index} пустой TextKey.");

                if (hypothesis.Role == DeductionOptionRole.Wrong)
                    continue;

                hasValidHypothesis = true;
                var usesOwnProducts = hypothesis.Products != null && hypothesis.Products.Count > 0;

                if (usesOwnProducts)
                {
                    ValidateProductList(hypothesis.Products, $"OrderAsset '{order.name}', гипотеза {index}", state);
                }
                else if (!defaultListValidated)
                {
                    defaultListValidated = true;
                    ValidateProductList(order.DefaultProducts, $"OrderAsset '{order.name}', общий список товаров", state);
                }
            }

            if (hypotheses.Count > 0 && !hasValidHypothesis)
                state.Problems.Add($"OrderAsset '{order.name}': нет ни одной допустимой или приоритетной гипотезы.");

            VisitModifierValidator.ValidateModifiers(order.VisitModifiers, $"OrderAsset '{order.name}'.VisitModifiers", state);
            VisitModifierValidator.ValidateAppearancePreferences(
                order.AppearancePreferences,
                $"OrderAsset '{order.name}'.AppearancePreferences",
                state);
        }

        /// <summary>
        /// Проверяет список вариантов товаров (от 1 до 6, уникальность пар (ProductId, VariantId), минимум один верный товар)
        /// и валидирует участвующие товары, их рецепты и варианты.
        /// </summary>
        private static void ValidateProductList(
            IReadOnlyList<OrderProductOption> options,
            string context,
            ValidationState state)
        {
            if (options == null || options.Count < MinProducts || options.Count > MaxProducts)
            {
                var count = options != null ? options.Count : 0;
                state.Problems.Add($"{context}: число товаров должно быть от {MinProducts} до {MaxProducts} (сейчас {count}).");

                if (options == null || options.Count == 0)
                    return;
            }

            var hasValidProduct = false;
            var seenOptionKeys = new HashSet<(string, string)>();

            for (var index = 0; index < options.Count; index++)
            {
                var option = options[index];

                if (option == null)
                {
                    state.Problems.Add($"{context}: вариант товара {index} не задан.");
                    continue;
                }

                if (option.Role != DeductionOptionRole.Wrong)
                    hasValidProduct = true;

                var product = option.Product;

                if (product == null)
                {
                    state.Problems.Add($"{context}: в варианте {index} не задан ProductAsset.");
                    continue;
                }

                ProductContentValidator.ValidateProductAssetOnce(product, state);

                var variantId = option.VariantId;
                var normalizedVariantId = string.IsNullOrWhiteSpace(variantId) ? string.Empty : variantId.Trim();

                if (!string.IsNullOrEmpty(variantId) && string.IsNullOrWhiteSpace(variantId))
                {
                    state.Problems.Add($"{context}: в варианте {index} указан пробельный VariantId.");
                }
                else if (normalizedVariantId.Length > 0)
                {
                    if (!string.Equals(variantId, normalizedVariantId, StringComparison.Ordinal))
                        state.Problems.Add(
                            $"{context}: в варианте {index} указан VariantId '{variantId}' с лишними пробелами по краям.");

                    state.IdCheck?.Check(IdFieldKind.ProductVariant, normalizedVariantId, $"{context}[{index}]._variantId");
                    state.VariantIds.Add(normalizedVariantId);

                    if (product.FindVariant(normalizedVariantId) == null)
                        state.Problems.Add(
                            $"{context}: вариант '{normalizedVariantId}' не найден в списке Variants товара '{product.name}'.");
                }

                if (!string.IsNullOrWhiteSpace(product.Id))
                {
                    var pairKey = (product.Id, normalizedVariantId);

                    if (!seenOptionKeys.Add(pairKey))
                    {
                        var label = string.IsNullOrEmpty(normalizedVariantId)
                            ? $"'{product.Id}'"
                            : $"('{product.Id}', '{normalizedVariantId}')";
                        state.Problems.Add($"{context}: дубликат товара {label} в одном списке выбора.");
                    }
                }
            }

            if (!hasValidProduct)
                state.Problems.Add($"{context}: нет ни одного допустимого или приоритетного товара.");
        }

        /// <summary>
        /// Проверяет, что для пары (заказ, гость) задан хотя бы один источник сцены или реплики ухода.
        /// </summary>
        internal static void ValidateLeaveSourceOnce(
            OrderAsset order,
            GuestAsset guest,
            CampaignConfig campaignConfig,
            ValidationState state)
        {
            var pairKey = (order, guest);

            if (!state.ValidatedLeavePairs.Add(pairKey))
                return;

            if (HasAnyNonEmpty(order.LeaveScenes)
                || HasAnyNonEmpty(guest.DefaultLeaveScenes)
                || HasAnyNonEmpty(campaignConfig.FallbackLeaveScenes)
                || HasAnyNonEmpty(guest.DefaultLeaveTextKeys)
                || HasAnyNonEmpty(campaignConfig.FallbackLeaveTextKeys))
                return;

            state.Problems.Add(
                $"OrderAsset '{order.name}' / GuestAsset '{guest.name}': не задан ни один источник сцены или реплики ухода.");
        }

        /// <summary>
        /// Есть ли в списке хотя бы одна непустая строка.
        /// </summary>
        private static bool HasAnyNonEmpty(IReadOnlyList<string> values)
        {
            if (values == null)
                return false;

            for (var index = 0; index < values.Count; index++)
                if (!string.IsNullOrWhiteSpace(values[index]))
                    return true;

            return false;
        }
    }
}
