using System;
using System.Collections.Generic;
using Game.Modifiers;

namespace Game.Shop
{
    /// <summary>
    /// Источник модификаторов визита от особого скина гостя (<see cref="GuestAsset.SkinModifiers"/>).
    /// Находит гостя по <see cref="VisitModifierContext.GuestId"/> и выдаёт копии модификаторов для
    /// <see cref="VisitModifierContext.SkinId"/> без мутации исходных ассетов.
    /// </summary>
    public sealed class GuestSkinModifierSource : IVisitModifierSource
    {
        /// <summary>
        /// Реестр всех типов гостей магазина.
        /// </summary>
        private readonly GuestCatalog _guestCatalog;

        /// <summary>
        /// Создаёт источник модификаторов особых скинов NPC.
        /// </summary>
        public GuestSkinModifierSource(GuestCatalog guestCatalog)
        {
            _guestCatalog = guestCatalog;
        }

        /// <summary>
        /// Добавляет копии модификаторов особого скина пришедшего гостя в <paramref name="target"/>.
        /// </summary>
        public void CollectModifiers(in VisitModifierContext context, List<ModifierEntry> target)
        {
            if (target == null)
                throw new ArgumentNullException(nameof(target));

            if (_guestCatalog == null
                || string.IsNullOrEmpty(context.GuestId)
                || string.IsNullOrEmpty(context.SkinId))
            {
                return;
            }

            var guest = _guestCatalog.FindById(context.GuestId);

            if (guest == null || guest.SkinModifiers == null || guest.SkinModifiers.Count == 0)
                return;

            var fallbackKey = "guest_skin:" + guest.Id + ":" + context.SkinId;

            for (var index = 0; index < guest.SkinModifiers.Count; index++)
            {
                var rule = guest.SkinModifiers[index];

                if (rule == null || !string.Equals(rule.SkinId, context.SkinId, StringComparison.Ordinal))
                    continue;

                AppendEntries(rule.Modifiers, fallbackKey, target);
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
