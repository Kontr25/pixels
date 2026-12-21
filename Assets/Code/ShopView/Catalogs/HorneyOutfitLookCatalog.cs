using System;
using System.Collections.Generic;
using StarterKit.Localization;
using StarterKit.Tooltips;
using UnityEngine;

namespace Game.ShopView
{
    /// <summary>
    /// Каталог внешнего вида и подсказок аутфитов Хорни. Подключается в <see cref="TooltipConfig"/>
    /// с префабом <see cref="StandardTooltipView"/> и отдаёт спрайты и иконки для магазина и гардероба.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Appearance/Horney Outfit Look Catalog", fileName = "HorneyOutfitLookCatalog")]
    public sealed class HorneyOutfitLookCatalog : TooltipCatalog<HorneyOutfitLookEntry, StandardTooltipData>
    {
        /// <summary>
        /// Ищет запись внешнего вида аутфита Хорни по его идентификатору.
        /// </summary>
        public bool TryGetEntry(string outfitId, out HorneyOutfitLookEntry entry)
        {
            entry = null;

            if (string.IsNullOrEmpty(outfitId))
                return false;

            var count = EntryCount;

            for (var index = 0; index < count; index++)
            {
                if (GetEntry(index) is HorneyOutfitLookEntry candidate
                    && string.Equals(candidate.Id, outfitId, StringComparison.Ordinal))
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
                var context = $"HorneyOutfitLookCatalog '{name}', запись {index}";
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
        /// Собирает переведённые название, описание и иконку аутфита Хорни для окна подсказки.
        /// </summary>
        protected override StandardTooltipData BuildViewData(HorneyOutfitLookEntry entry, object[] formatArgs)
        {
            var title = TextDictionary.TranslateOrKey(entry.NameKey);
            var description = TextDictionary.TranslateOrKey(entry.DescriptionKey);
            return new StandardTooltipData(title, description, entry.ResolvedIcon);
        }
    }
}
