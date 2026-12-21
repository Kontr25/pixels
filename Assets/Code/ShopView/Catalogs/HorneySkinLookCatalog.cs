using System;
using System.Collections.Generic;
using StarterKit.Localization;
using StarterKit.Tooltips;
using UnityEngine;

namespace Game.ShopView
{
    /// <summary>
    /// Каталог внешнего вида и подсказок скинов Хорни. Подключается в <see cref="TooltipConfig"/>
    /// с префабом <see cref="StandardTooltipView"/> и отдаёт спрайты и иконки для магазина и гардероба.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Appearance/Horney Skin Look Catalog", fileName = "HorneySkinLookCatalog")]
    public sealed class HorneySkinLookCatalog : TooltipCatalog<HorneySkinLookEntry, StandardTooltipData>
    {
        /// <summary>
        /// Ищет запись внешнего вида скина Хорни по его идентификатору.
        /// </summary>
        public bool TryGetEntry(string skinId, out HorneySkinLookEntry entry)
        {
            entry = null;

            if (string.IsNullOrEmpty(skinId))
                return false;

            var count = EntryCount;

            for (var index = 0; index < count; index++)
            {
                if (GetEntry(index) is HorneySkinLookEntry candidate
                    && string.Equals(candidate.Id, skinId, StringComparison.Ordinal))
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
                var context = $"HorneySkinLookCatalog '{name}', запись {index}";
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
        /// Собирает переведённые название, описание и иконку скина Хорни для окна подсказки.
        /// </summary>
        protected override StandardTooltipData BuildViewData(HorneySkinLookEntry entry, object[] formatArgs)
        {
            var title = TextDictionary.TranslateOrKey(entry.NameKey);
            var description = TextDictionary.TranslateOrKey(entry.DescriptionKey);
            return new StandardTooltipData(title, description, entry.ResolvedIcon);
        }
    }
}
