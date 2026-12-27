using System;
using System.Collections.Generic;
using Game.Appearance;
using Game.Economy;
using Game.Shop;
using Game.ShopView;
using StarterKit.Tooltips;

namespace Game.Entry
{
    /// <summary>Проверяет пересечения ключей подсказок и игровых категорий.</summary>
    internal static class TooltipIdValidator
    {
        /// <summary>
        /// Проверяет глобальную уникальность идентификаторов между товарами, вариантами, ингредиентами,
        /// скинами и аутфитами Хорни во всех 5 каталогах подсказок и логических каталогах (Inv-2).
        /// </summary>
        internal static void ValidateTooltipIdUniqueness(
            IReadOnlyCollection<string> productIds,
            IReadOnlyCollection<string> variantIds,
            IngredientCatalog ingredientCatalog,
            HorneyAppearanceCatalog appearanceCatalog,
            ProductLookCatalog productLooks,
            ProductVariantLookCatalog variantLooks,
            IngredientLookCatalog ingredientLooks,
            HorneySkinLookCatalog horneySkinLooks,
            HorneyOutfitLookCatalog horneyOutfitLooks,
            List<string> problems)
        {
            var seenCatalogOwners = new Dictionary<string, string>(StringComparer.Ordinal);
            RegisterTooltipCatalogIds(productLooks, seenCatalogOwners, problems);
            RegisterTooltipCatalogIds(variantLooks, seenCatalogOwners, problems);
            RegisterTooltipCatalogIds(ingredientLooks, seenCatalogOwners, problems);
            RegisterTooltipCatalogIds(horneySkinLooks, seenCatalogOwners, problems);
            RegisterTooltipCatalogIds(horneyOutfitLooks, seenCatalogOwners, problems);

            var seenDomainOwners = new Dictionary<string, string>(StringComparer.Ordinal);
            RegisterDomainIds(productIds, "товар (ProductId)", seenDomainOwners, problems);
            RegisterDomainIds(variantIds, "вариант товара (VariantId)", seenDomainOwners, problems);

            if (ingredientCatalog != null)
            {
                var ingredientIds = new List<string>(ingredientCatalog.Ingredients.Count);

                for (var index = 0; index < ingredientCatalog.Ingredients.Count; index++)
                {
                    var item = ingredientCatalog.Ingredients[index];

                    if (item != null && !string.IsNullOrWhiteSpace(item.Id))
                        ingredientIds.Add(item.Id);
                }

                RegisterDomainIds(ingredientIds, "ингредиент (IngredientId)", seenDomainOwners, problems);
            }

            if (appearanceCatalog != null && appearanceCatalog.Skins != null)
            {
                var skinIds = new List<string>(appearanceCatalog.Skins.Count);
                var outfitIds = new List<string>();

                for (var skinIndex = 0; skinIndex < appearanceCatalog.Skins.Count; skinIndex++)
                {
                    var skin = appearanceCatalog.Skins[skinIndex];

                    if (skin == null)
                        continue;

                    if (!string.IsNullOrWhiteSpace(skin.Id))
                        skinIds.Add(skin.Id);

                    if (skin.Outfits == null)
                        continue;

                    for (var outfitIndex = 0; outfitIndex < skin.Outfits.Count; outfitIndex++)
                    {
                        var outfit = skin.Outfits[outfitIndex];

                        if (outfit != null && !string.IsNullOrWhiteSpace(outfit.Id))
                            outfitIds.Add(outfit.Id);
                    }
                }

                RegisterDomainIds(skinIds, "скин Хорни (HorneySkinId)", seenDomainOwners, problems);
                RegisterDomainIds(outfitIds, "аутфит Хорни (HorneyOutfitId)", seenDomainOwners, problems);
            }
        }

        /// <summary>
        /// Регистрирует идентификаторы одного каталога подсказок и сообщает о пересечениях с другими каталогами.
        /// </summary>
        private static void RegisterTooltipCatalogIds(
            TooltipCatalog catalog,
            Dictionary<string, string> seenOwners,
            List<string> problems)
        {
            if (catalog == null)
                return;

            var localSeen = new HashSet<string>(StringComparer.Ordinal);
            var count = catalog.EntryCount;

            for (var index = 0; index < count; index++)
            {
                var entry = catalog.GetEntry(index);

                if (entry == null || string.IsNullOrWhiteSpace(entry.Id) || !localSeen.Add(entry.Id))
                    continue;

                if (seenOwners.TryGetValue(entry.Id, out var existingCatalog))
                    problems.Add(
                        $"Конфликт ключей подсказок: идентификатор '{entry.Id}' присутствует и в '{existingCatalog}', и в '{catalog.name}'.");
                else
                    seenOwners[entry.Id] = catalog.name;
            }
        }

        /// <summary>
        /// Регистрирует логические идентификаторы сущностей и сообщает о пересечении множеств ProductId / VariantId / IngredientId.
        /// </summary>
        private static void RegisterDomainIds(
            IEnumerable<string> ids,
            string ownerLabel,
            Dictionary<string, string> seenOwners,
            List<string> problems)
        {
            if (ids == null)
                return;

            var localSeen = new HashSet<string>(StringComparer.Ordinal);

            foreach (var id in ids)
            {
                if (string.IsNullOrWhiteSpace(id) || !localSeen.Add(id))
                    continue;

                if (seenOwners.TryGetValue(id, out var existingOwner))
                    problems.Add(
                        $"Конфликт идентификаторов: ключ '{id}' пересекается между категориями '{existingOwner}' и '{ownerLabel}'.");
                else
                    seenOwners[id] = ownerLabel;
            }
        }
    }
}
