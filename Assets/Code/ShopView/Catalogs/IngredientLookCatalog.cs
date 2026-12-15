using System;
using System.Collections.Generic;
using StarterKit.Localization;
using StarterKit.Tooltips;
using UnityEngine;

namespace Game.ShopView
{
    /// <summary>
    /// Каталог внешнего вида и подсказок ингредиентов экономики. Подключается в <see cref="TooltipConfig"/>
    /// с префабом <see cref="StandardTooltipView"/> и отдаёт иконки и ключи названий для магазина и рецептов.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Economy/Ingredient Look Catalog", fileName = "IngredientLookCatalog")]
    public sealed class IngredientLookCatalog : TooltipCatalog<IngredientLookEntry, StandardTooltipData>
    {
        /// <summary>
        /// Ищет запись внешнего вида ингредиента по его идентификатору.
        /// </summary>
        public bool TryGetEntry(string ingredientId, out IngredientLookEntry entry)
        {
            entry = null;

            if (string.IsNullOrEmpty(ingredientId))
                return false;

            var count = EntryCount;

            for (var index = 0; index < count; index++)
            {
                if (GetEntry(index) is IngredientLookEntry candidate
                    && string.Equals(candidate.Id, ingredientId, StringComparison.Ordinal))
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
                var context = $"IngredientLookCatalog '{name}', запись {index}";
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
        /// Собирает переведённые название, описание и иконку ингредиента для окна подсказки.
        /// </summary>
        protected override StandardTooltipData BuildViewData(IngredientLookEntry entry, object[] formatArgs)
        {
            var title = TextDictionary.TranslateOrKey(entry.NameKey);
            var description = TextDictionary.TranslateOrKey(entry.DescriptionKey);
            return new StandardTooltipData(title, description, entry.Icon);
        }
    }
}
