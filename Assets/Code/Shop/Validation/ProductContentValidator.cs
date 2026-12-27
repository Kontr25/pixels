using System;
using System.Collections.Generic;
using Game.Ids;
using Game.Modifiers;

namespace Game.Shop
{
    /// <summary>Проверяет товары, рецепты и варианты.</summary>
    internal static class ProductContentValidator
    {
        /// <summary>
        /// Проверяет ассет товара один раз за проход валидации: уникальный ID, базовый рецепт и все варианты.
        /// </summary>
        internal static void ValidateProductAssetOnce(ProductAsset product, ValidationState state)
        {
            if (!state.ValidatedProducts.Add(product))
                return;

            if (string.IsNullOrWhiteSpace(product.Id))
            {
                state.Problems.Add($"ProductAsset '{product.name}': пустой идентификатор товара.");
            }
            else
            {
                if (state.SeenProductById.TryGetValue(product.Id, out var existingProduct) && existingProduct != product)
                {
                    state.Problems.Add(
                        $"ProductAsset '{product.name}': дубликат идентификатора товара '{product.Id}' в кампании (уже используется в '{existingProduct.name}').");
                }
                else
                {
                    state.SeenProductById[product.Id] = product;
                }

                state.IdCheck?.Check(IdFieldKind.Product, product.Id, $"ProductAsset '{product.name}'._id");
                state.ProductIds.Add(product.Id);
            }

            var baseAmounts = ValidateRecipeList(
                product.BaseRecipe,
                $"ProductAsset '{product.name}'.BaseRecipe",
                state);

            ValidateProductVariants(product, baseAmounts, state);
        }

        /// <summary>
        /// Проверяет список строк рецепта на пустые ключи, дубликаты и положительное количество ингредиентов.
        /// Возвращает словарь сумм по ключам для проверки переполнения при сложении с вариантами.
        /// </summary>
        private static Dictionary<string, int> ValidateRecipeList(
            IReadOnlyList<RecipeIngredient> recipe,
            string context,
            ValidationState state)
        {
            var amounts = new Dictionary<string, int>(StringComparer.Ordinal);

            if (recipe == null)
                return amounts;

            for (var index = 0; index < recipe.Count; index++)
            {
                var item = recipe[index];
                var itemContext = $"{context}[{index}]";

                if (item == null)
                {
                    state.Problems.Add($"{itemContext}: строка рецепта не задана.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(item.IngredientId))
                {
                    state.Problems.Add($"{itemContext}: пустой IngredientId.");
                    continue;
                }

                if (item.Amount < 1)
                    state.Problems.Add($"{itemContext}: количество '{item.IngredientId}' должно быть не меньше 1 (сейчас {item.Amount}).");

                if (!amounts.TryAdd(item.IngredientId, item.Amount))
                    state.Problems.Add($"{itemContext}: дубликат ингредиента '{item.IngredientId}' в одном рецепте.");

                state.IdCheck?.Check(IdFieldKind.Ingredient, item.IngredientId, $"{itemContext}._ingredientId");
                state.IngredientIds.Add(item.IngredientId);
            }

            return amounts;
        }

        /// <summary>
        /// Проверяет все визуальные варианты товара: уникальность ключей, корректность режима рецепта и переполнение сумм.
        /// </summary>
        private static void ValidateProductVariants(
            ProductAsset product,
            Dictionary<string, int> baseAmounts,
            ValidationState state)
        {
            var variants = product.Variants;

            if (variants == null)
                return;

            var seenLocalVariants = new HashSet<string>(StringComparer.Ordinal);

            for (var index = 0; index < variants.Count; index++)
            {
                var variant = variants[index];
                var context = $"ProductAsset '{product.name}'.Variants[{index}]";

                if (variant == null)
                {
                    state.Problems.Add($"{context}: вариант не задан.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(variant.VariantId))
                {
                    state.Problems.Add($"{context}: пустой VariantId.");
                }
                else
                {
                    if (!seenLocalVariants.Add(variant.VariantId))
                        state.Problems.Add($"{context}: дубликат VariantId '{variant.VariantId}' внутри товара '{product.name}'.");
                    else if (state.SeenVariantOwner.TryGetValue(variant.VariantId, out var owner) && owner != product)
                        state.Problems.Add(
                            $"{context}: дубликат VariantId '{variant.VariantId}' в кампании (уже используется в '{owner.name}').");
                    else
                        state.SeenVariantOwner[variant.VariantId] = product;

                    state.IdCheck?.Check(IdFieldKind.ProductVariant, variant.VariantId, $"{context}._variantId");
                    state.VariantIds.Add(variant.VariantId);
                }

                if (variant.RecipeMode == ProductVariantRecipeMode.UseBase
                    && variant.RecipeIngredients != null
                    && variant.RecipeIngredients.Count > 0)
                {
                    state.Problems.Add(
                        $"{context} ('{variant.VariantId}'): при режиме UseBase список RecipeIngredients должен быть пуст.");
                }

                var variantAmounts = ValidateRecipeList(
                    variant.RecipeIngredients,
                    $"{context} ('{variant.VariantId}').RecipeIngredients",
                    state);

                if (variant.RecipeMode == ProductVariantRecipeMode.AddToBase)
                {
                    foreach (var pair in variantAmounts)
                    {
                        if (baseAmounts.TryGetValue(pair.Key, out var baseAmount)
                            && (long)baseAmount + pair.Value > int.MaxValue)
                        {
                            state.Problems.Add(
                                $"{context} ('{variant.VariantId}'): суммарное количество ингредиента '{pair.Key}' в режиме AddToBase переполняет int.MaxValue.");
                        }
                    }
                }
            }
        }
    }
}
