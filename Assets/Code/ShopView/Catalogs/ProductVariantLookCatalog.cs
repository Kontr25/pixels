using System;
using System.Collections.Generic;
using StarterKit.Localization;
using StarterKit.Tooltips;
using UnityEngine;

namespace Game.ShopView
{
    /// <summary>
    /// Каталог внешнего вида и подсказок визуальных вариантов товаров. Подключается в <see cref="TooltipConfig"/>
    /// с префабом <see cref="StandardTooltipView"/> и поддерживает динамические строки рецепта в подсказке.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Shop/Product Variant Look Catalog", fileName = "ProductVariantLookCatalog")]
    public sealed class ProductVariantLookCatalog : TooltipCatalog<ProductVariantLookEntry, StandardTooltipData>
    {
        /// <summary>
        /// Ищет запись внешнего вида варианта товара по его идентификатору.
        /// </summary>
        public bool TryGetEntry(string variantId, out ProductVariantLookEntry entry)
        {
            entry = null;

            if (string.IsNullOrEmpty(variantId))
                return false;

            var count = EntryCount;

            for (var index = 0; index < count; index++)
            {
                if (GetEntry(index) is ProductVariantLookEntry candidate
                    && string.Equals(candidate.Id, variantId, StringComparison.Ordinal))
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
                var context = $"ProductVariantLookCatalog '{name}', запись {index}";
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
        protected override StandardTooltipData BuildViewData(ProductVariantLookEntry entry, object[] formatArgs)
        {
            var title = TextDictionary.TranslateOrKey(entry.NameKey);
            var description = ProductTooltipRecipeFormatter.AppendRecipeLines(
                TextDictionary.TranslateOrKey(entry.DescriptionKey),
                formatArgs);
            return new StandardTooltipData(title, description, entry.Icon);
        }
    }
}
