using System;
using System.Collections.Generic;
using Game.Appearance;
using Game.Economy;
using Game.Shop;
using Game.ShopView;

namespace Game.Entry
{
    /// <summary>Сверяет игровые ключи с каталогами внешнего вида.</summary>
    internal static class ShopLookCoverage
    {
        /// <summary>
        /// Проверяет базовые каталоги вида: биомы, гости со скинами и базовые товары.
        /// </summary>
        internal static void ValidateBaseLooks(
            ShopContentValidationResult result,
            BiomeLookCatalog biomeLooks,
            GuestLookCatalog guestLooks,
            ProductLookCatalog productLooks,
            List<string> problems)
        {
            if (biomeLooks == null)
            {
                problems.Add("Не задан каталог вида биомов (BiomeLookCatalog).");
            }
            else
            {
                biomeLooks.CollectProblems(problems);
                ValidateBiomeCoverage(result.ParticipatingBiomeIds, biomeLooks, problems);
            }

            if (guestLooks == null)
            {
                problems.Add("Не задан каталог внешности гостей (GuestLookCatalog).");
            }
            else
            {
                guestLooks.CollectProblems(problems);
                ValidateGuestSkinsCoverage(result.ParticipatingGuestSkins, guestLooks, problems);
            }

            if (productLooks == null)
            {
                problems.Add("Не задан каталог вида и подсказок товаров (ProductLookCatalog).");
            }
            else
            {
                productLooks.CollectProblems(problems);
                ValidateProductCoverage(result.ParticipatingProductIds, productLooks, problems);
            }
        }

        /// <summary>
        /// Проверяет каталог вида вариантов товаров и покрытие всех участвующих вариантов кампании.
        /// </summary>
        internal static void ValidateVariantLooks(
            IReadOnlyCollection<string> variantIds,
            ProductVariantLookCatalog variantLooks,
            List<string> problems)
        {
            if (variantLooks == null)
            {
                problems.Add("Не задан каталог вида и подсказок вариантов товаров (ProductVariantLookCatalog).");
                return;
            }

            variantLooks.CollectProblems(problems);

            if (variantIds == null)
                return;

            foreach (var variantId in variantIds)
            {
                if (!variantLooks.TryGetEntry(variantId, out _))
                    problems.Add(
                        $"ProductVariantLookCatalog '{variantLooks.name}': нет записи внешнего вида для варианта товара '{variantId}'.");
            }
        }

        /// <summary>
        /// Проверяет каталог вида ингредиентов и покрытие всех ингредиентов из каталога экономики.
        /// </summary>
        internal static void ValidateIngredientLooks(
            IngredientCatalog ingredientCatalog,
            IngredientLookCatalog ingredientLooks,
            List<string> problems)
        {
            if (ingredientLooks == null)
            {
                problems.Add("Не задан каталог вида и подсказок ингредиентов (IngredientLookCatalog).");
                return;
            }

            ingredientLooks.CollectProblems(problems);

            if (ingredientCatalog == null)
                return;

            var ingredients = ingredientCatalog.Ingredients;

            for (var index = 0; index < ingredients.Count; index++)
            {
                var ingredient = ingredients[index];

                if (ingredient == null || string.IsNullOrWhiteSpace(ingredient.Id))
                    continue;

                if (!ingredientLooks.TryGetEntry(ingredient.Id, out _))
                    problems.Add(
                        $"IngredientLookCatalog '{ingredientLooks.name}': нет записи внешнего вида для ингредиента '{ingredient.Id}'.");
            }
        }

        /// <summary>
        /// Проверяет оба каталога вида Хорни и 100%-е покрытие всех скинов и аутфитов из <see cref="HorneyAppearanceCatalog"/>.
        /// </summary>
        internal static void ValidateHorneyLooks(
            HorneyAppearanceCatalog appearanceCatalog,
            HorneySkinLookCatalog skinLooks,
            HorneyOutfitLookCatalog outfitLooks,
            List<string> problems)
        {
            if (skinLooks == null)
                problems.Add("Не задан каталог вида и подсказок скинов Хорни (HorneySkinLookCatalog).");
            else
                skinLooks.CollectProblems(problems);

            if (outfitLooks == null)
                problems.Add("Не задан каталог вида и подсказок аутфитов Хорни (HorneyOutfitLookCatalog).");
            else
                outfitLooks.CollectProblems(problems);

            if (appearanceCatalog == null || appearanceCatalog.Skins == null)
                return;

            var skins = appearanceCatalog.Skins;

            for (var skinIndex = 0; skinIndex < skins.Count; skinIndex++)
            {
                var skin = skins[skinIndex];

                if (skin == null)
                    continue;

                if (skinLooks != null
                    && !string.IsNullOrWhiteSpace(skin.Id)
                    && !skinLooks.TryGetEntry(skin.Id, out _))
                {
                    problems.Add(
                        $"HorneySkinLookCatalog '{skinLooks.name}': нет записи внешнего вида для скина Хорни '{skin.Id}'.");
                }

                if (outfitLooks == null || skin.Outfits == null)
                    continue;

                for (var outfitIndex = 0; outfitIndex < skin.Outfits.Count; outfitIndex++)
                {
                    var outfit = skin.Outfits[outfitIndex];

                    if (outfit != null
                        && !string.IsNullOrWhiteSpace(outfit.Id)
                        && !outfitLooks.TryGetEntry(outfit.Id, out _))
                    {
                        problems.Add(
                            $"HorneyOutfitLookCatalog '{outfitLooks.name}': нет записи внешнего вида для аутфита Хорни '{outfit.Id}'.");
                    }
                }
            }
        }

        /// <summary>
        /// Проверяет наличие записей в каталоге биомов для всех биомов кампании.
        /// </summary>
        private static void ValidateBiomeCoverage(
            IReadOnlyCollection<string> biomeIds,
            BiomeLookCatalog biomeLooks,
            List<string> problems)
        {
            foreach (var biomeId in biomeIds)
            {
                if (!biomeLooks.TryGetBiome(biomeId, out _))
                    problems.Add(
                        $"BiomeLookCatalog '{biomeLooks.name}': нет записи внешнего вида для биома '{biomeId}'.");
            }
        }

        /// <summary>
        /// Проверяет наличие записей внешности для всех участвующих гостей и скинов кампании.
        /// </summary>
        private static void ValidateGuestSkinsCoverage(
            IReadOnlyDictionary<string, IReadOnlyCollection<string>> guestSkins,
            GuestLookCatalog guestLooks,
            List<string> problems)
        {
            foreach (var pair in guestSkins)
            {
                var guestId = pair.Key;

                foreach (var skinId in pair.Value)
                {
                    if (!guestLooks.TryGetSkin(guestId, skinId, out _))
                        problems.Add(
                            $"GuestLookCatalog '{guestLooks.name}': нет записи для гостя '{guestId}' со скином '{skinId}'.");
                }
            }
        }

        /// <summary>
        /// Проверяет наличие записей вида и подсказки для всех участвующих товаров кампании.
        /// </summary>
        private static void ValidateProductCoverage(
            IReadOnlyCollection<string> productIds,
            ProductLookCatalog productLooks,
            List<string> problems)
        {
            foreach (var productId in productIds)
            {
                if (!productLooks.TryGetEntry(productId, out _))
                    problems.Add(
                        $"ProductLookCatalog '{productLooks.name}': нет записи внешнего вида для товара '{productId}'.");
            }
        }
    }
}
