using System;
using System.Collections.Generic;
using Game.Modifiers;

namespace Game.Appearance
{
    /// <summary>
    /// Источник модификаторов визита от текущего надетого скина и аутфита Хорни.
    /// Складывает модификаторы скина и (если надет и принадлежит этому скину) модификаторы аутфита,
    /// не мутируя исходные конфиги.
    /// </summary>
    public sealed class HorneyAppearanceModifierSource : IVisitModifierSource
    {
        /// <summary>
        /// Каталог скинов и аутфитов Хорни.
        /// </summary>
        private readonly HorneyAppearanceCatalog _catalog;

        /// <summary>
        /// Создаёт источник модификаторов внешности Хорни.
        /// </summary>
        public HorneyAppearanceModifierSource(HorneyAppearanceCatalog catalog)
        {
            _catalog = catalog;
        }

        /// <summary>
        /// Собирает копии модификаторов текущего надетого скина и аутфита Хорни из <paramref name="context"/>.
        /// </summary>
        public void CollectModifiers(in VisitModifierContext context, List<ModifierEntry> target)
        {
            if (target == null)
                throw new ArgumentNullException(nameof(target));

            if (_catalog == null || string.IsNullOrEmpty(context.HorneySkinId))
                return;

            if (!_catalog.TryGetSkin(context.HorneySkinId, out var skin))
                return;

            AppendEntries(skin.VisitModifiers, "horney_skin:" + skin.Id, target);

            if (!string.IsNullOrEmpty(context.HorneyOutfitId)
                && skin.TryGetOutfit(context.HorneyOutfitId, out var outfit))
            {
                AppendEntries(outfit.VisitModifiers, "horney_outfit:" + outfit.Id, target);
            }
        }

        /// <summary>
        /// Добавляет копии записей модификаторов с подстановкой запасного диагностического ключа источника.
        /// </summary>
        private static void AppendEntries(
            IReadOnlyList<ModifierEntry> source,
            string fallbackSourceKey,
            List<ModifierEntry> target)
        {
            if (source == null || source.Count == 0)
                return;

            for (var index = 0; index < source.Count; index++)
            {
                var entry = source[index];

                if (entry == null)
                    continue;

                target.Add(entry.WithFallbackSourceKey(fallbackSourceKey));
            }
        }
    }
}
