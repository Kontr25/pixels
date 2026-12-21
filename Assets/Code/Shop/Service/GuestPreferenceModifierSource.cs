using System;
using System.Collections.Generic;
using Game.Modifiers;

namespace Game.Shop
{
    /// <summary>
    /// Источник модификаторов и единый расчётчик предпочтений гостей (грин-флаги и ред-флаги)
    /// по текущим <see cref="VisitModifierContext.HorneySkinId"/> и <see cref="VisitModifierContext.HorneyOutfitId"/>.
    /// Независимо суммирует все совпавшие правила с <see cref="GuestAsset"/> и <see cref="OrderAsset"/>,
    /// подставляя дефолтные модификаторы <see cref="CampaignConfig"/> при пустом списке индивидуальных.
    /// </summary>
    public sealed class GuestPreferenceModifierSource : IVisitModifierSource
    {
        /// <summary>
        /// Корневой конфиг кампании с дефолтными модификаторами предпочтений и фиксированными заказами.
        /// </summary>
        private readonly CampaignConfig _campaignConfig;

        /// <summary>
        /// Реестр всех типов гостей магазина.
        /// </summary>
        private readonly GuestCatalog _guestCatalog;

        /// <summary>
        /// Создаёт источник модификаторов предпочтений гостей.
        /// </summary>
        public GuestPreferenceModifierSource(CampaignConfig campaignConfig, GuestCatalog guestCatalog)
        {
            _campaignConfig = campaignConfig;
            _guestCatalog = guestCatalog;
        }

        /// <summary>
        /// Собирает копии модификаторов всех совпавших грин- и ред-флагов гостя и заказа для переданного контекста визита.
        /// </summary>
        public void CollectModifiers(in VisitModifierContext context, List<ModifierEntry> target)
        {
            if (target == null)
                throw new ArgumentNullException(nameof(target));

            var guest = _guestCatalog != null ? _guestCatalog.FindById(context.GuestId) : null;
            var order = FindOrder(guest, context.OrderId);
            Evaluate(_campaignConfig, guest, order, context.HorneySkinId, context.HorneyOutfitId, target);
        }

        /// <summary>
        /// Вычисляет независимые флаги срабатывания грин- и ред-флагов по контексту визита
        /// тем же алгоритмом, что и сбор модификаторов.
        /// </summary>
        public GuestPreferenceEvaluation Evaluate(in VisitModifierContext context)
        {
            var guest = _guestCatalog != null ? _guestCatalog.FindById(context.GuestId) : null;
            var order = FindOrder(guest, context.OrderId);
            return Evaluate(_campaignConfig, guest, order, context.HorneySkinId, context.HorneyOutfitId, null);
        }

        /// <summary>
        /// Единая чистая функция оценки предпочтений гостя и заказа: проверяет все правила на совпадение с обликом Хорни,
        /// вычисляет независимые флаги <see cref="GuestPreferenceEvaluation"/> и при переданном <paramref name="target"/>
        /// дописывает копии всех сработавших модификаторов без мутации конфигов.
        /// </summary>
        public static GuestPreferenceEvaluation Evaluate(
            CampaignConfig campaignConfig,
            GuestAsset guest,
            OrderAsset order,
            string horneySkinId,
            string horneyOutfitId,
            List<ModifierEntry> target = null)
        {
            var hasGreen = false;
            var hasRed = false;

            if (guest != null)
            {
                EvaluateRules(
                    guest.AppearancePreferences,
                    campaignConfig,
                    "guest:" + guest.Id,
                    horneySkinId,
                    horneyOutfitId,
                    target,
                    ref hasGreen,
                    ref hasRed);
            }

            if (order != null)
            {
                EvaluateRules(
                    order.AppearancePreferences,
                    campaignConfig,
                    "order:" + order.Id,
                    horneySkinId,
                    horneyOutfitId,
                    target,
                    ref hasGreen,
                    ref hasRed);
            }

            return new GuestPreferenceEvaluation(hasGreen, hasRed);
        }

        /// <summary>
        /// Проверяет список правил предпочтений одного владельца (гостя или заказа) и собирает совпавшие флаги и модификаторы.
        /// </summary>
        private static void EvaluateRules(
            IReadOnlyList<GuestAppearancePreference> rules,
            CampaignConfig campaignConfig,
            string ownerTag,
            string horneySkinId,
            string horneyOutfitId,
            List<ModifierEntry> target,
            ref bool hasGreen,
            ref bool hasRed)
        {
            if (rules == null || rules.Count == 0)
                return;

            for (var index = 0; index < rules.Count; index++)
            {
                var rule = rules[index];

                if (rule == null || !rule.Matches(horneySkinId, horneyOutfitId))
                    continue;

                if (rule.Kind == AppearancePreferenceKind.GreenFlag)
                    hasGreen = true;
                else if (rule.Kind == AppearancePreferenceKind.RedFlag)
                    hasRed = true;
                else
                    continue;

                if (target == null)
                    continue;

                var modifiers = ResolveModifiers(rule, campaignConfig);
                var prefix = rule.Kind == AppearancePreferenceKind.GreenFlag ? "pref_green:" : "pref_red:";
                AppendEntries(modifiers, prefix + ownerTag, target);
            }
        }

        /// <summary>
        /// Возвращает индивидуальные модификаторы правила, если они заданы, иначе дефолтные модификаторы кампании.
        /// </summary>
        private static IReadOnlyList<ModifierEntry> ResolveModifiers(
            GuestAppearancePreference rule,
            CampaignConfig campaignConfig)
        {
            if (rule.CustomModifiers != null && rule.CustomModifiers.Count > 0)
                return rule.CustomModifiers;

            if (campaignConfig == null)
                return null;

            return rule.Kind == AppearancePreferenceKind.GreenFlag
                ? campaignConfig.DefaultGreenFlagModifiers
                : campaignConfig.DefaultRedFlagModifiers;
        }

        /// <summary>
        /// Ищет заказ по идентификатору сначала в списке допустимых заказов гостя, затем среди фиксированных визитов кампании.
        /// </summary>
        private OrderAsset FindOrder(GuestAsset guest, string orderId)
        {
            if (string.IsNullOrEmpty(orderId))
                return null;

            if (guest != null && guest.AllowedOrders != null)
            {
                for (var index = 0; index < guest.AllowedOrders.Count; index++)
                {
                    var candidate = guest.AllowedOrders[index];

                    if (candidate != null && string.Equals(candidate.Id, orderId, StringComparison.Ordinal))
                        return candidate;
                }
            }

            if (_campaignConfig == null || _campaignConfig.Biomes == null)
                return null;

            var biomes = _campaignConfig.Biomes;

            for (var biomeIndex = 0; biomeIndex < biomes.Count; biomeIndex++)
            {
                var biome = biomes[biomeIndex];

                if (biome == null || biome.Days == null)
                    continue;

                for (var dayIndex = 0; dayIndex < biome.Days.Count; dayIndex++)
                {
                    var day = biome.Days[dayIndex];

                    if (day == null || day.FixedVisits == null)
                        continue;

                    for (var slotIndex = 0; slotIndex < day.FixedVisits.Count; slotIndex++)
                    {
                        var slot = day.FixedVisits[slotIndex];

                        if (slot != null
                            && slot.FixedOrder != null
                            && string.Equals(slot.FixedOrder.Id, orderId, StringComparison.Ordinal))
                        {
                            return slot.FixedOrder;
                        }
                    }
                }
            }

            return null;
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
