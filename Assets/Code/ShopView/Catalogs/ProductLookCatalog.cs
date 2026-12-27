using System;
using System.Collections.Generic;
using StarterKit.Localization;
using StarterKit.Tooltips;
using UnityEngine;

namespace Game.ShopView
{
    /// <summary>
    /// Единый каталог внешнего вида и подсказок товаров магазина. Подключается в <see cref="TooltipConfig"/>
    /// с префабом <see cref="StandardTooltipView"/> и одновременно отдаёт иконки для кнопок выбора товара.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Shop/Product Look Catalog", fileName = "ProductLookCatalog")]
    public sealed class ProductLookCatalog : TooltipCatalog<ProductLookEntry, StandardTooltipData>
    {
        /// <summary>Выбирает иконку и имя варианта, при отсутствии записи использует базовый товар.</summary>
        internal static Sprite Resolve(string productId, string variantId, ProductLookCatalog products,
            ProductVariantLookCatalog variants, out string nameKey)
        {
            if (!string.IsNullOrEmpty(variantId) && variants != null && variants.TryGetEntry(variantId, out var variant))
            {
                nameKey = variant.NameKey;
                return variant.Icon;
            }

            if (products != null && products.TryGetEntry(productId, out var product))
            {
                nameKey = product.NameKey;
                return product.Icon;
            }

            nameKey = string.IsNullOrEmpty(variantId) ? productId : variantId;
            return null;
        }

        /// <summary>
        /// Ищет запись внешнего вида товара по его идентификатору.
        /// </summary>
        public bool TryGetEntry(string productId, out ProductLookEntry entry)
        {
            entry = null;

            if (string.IsNullOrEmpty(productId))
                return false;

            var count = EntryCount;

            for (var index = 0; index < count; index++)
            {
                if (GetEntry(index) is ProductLookEntry candidate
                    && string.Equals(candidate.Id, productId, StringComparison.Ordinal))
                {
                    entry = candidate;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Проверяет каталог и все его записи на пустые ссылки, пропуски и дубликаты идентификаторов.
        /// </summary>
        public void CollectProblems(List<string> problems)
        {
            if (problems == null)
                throw new ArgumentNullException(nameof(problems));

            Validate(problems);
            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            var count = EntryCount;

            for (var index = 0; index < count; index++)
            {
                var context = $"ProductLookCatalog '{name}', запись {index}";
                var raw = GetEntry(index);

                if (raw == null)
                {
                    problems.Add($"{context}: пустая запись");
                    continue;
                }

                raw.Validate(problems, context);

                if (!string.IsNullOrWhiteSpace(raw.Id) && !seenIds.Add(raw.Id))
                    problems.Add($"{context}: дубликат идентификатора '{raw.Id}'");
            }
        }

        /// <summary>
        /// Собирает переведённые название, описание (с динамическими строками рецепта, если они переданы) и иконку.
        /// </summary>
        protected override StandardTooltipData BuildViewData(ProductLookEntry entry, object[] formatArgs)
        {
            var title = TextDictionary.TranslateOrKey(entry.NameKey);
            var description = ProductTooltipRecipeFormatter.AppendRecipeLines(
                TextDictionary.TranslateOrKey(entry.DescriptionKey),
                formatArgs);
            return new StandardTooltipData(title, description, entry.Icon);
        }
    }
}
