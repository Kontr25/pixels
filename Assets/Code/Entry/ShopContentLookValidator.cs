using System;
using System.Collections.Generic;
using System.Text;
using Game.Appearance;
using Game.Economy;
using Game.Ids;
using Game.Shop;
using Game.ShopView;

namespace Game.Entry
{
    /// <summary>
    /// Полная проверка готовности контента кампании и экономики до старта игры:
    /// объединяет проверку правил кампании (<see cref="ShopContentValidator"/>), каталога ингредиентов,
    /// конфига экономики (анти-арбитраж, цены, стартовый склад), перекрёстных ссылок рецептов,
    /// всех каталогов вида и глобальной уникальности ключей подсказок между каталогами.
    /// </summary>
    public static class ShopContentLookValidator
    {
        /// <summary>
        /// Проверяет контент кампании и базовые каталоги вида (упрощённая перегрузка без экономики).
        /// </summary>
        public static List<string> ValidateCampaign(
            IdCatalog idCatalog,
            GuestCatalog guestCatalog,
            CampaignConfig campaignConfig,
            BiomeLookCatalog biomeLooks,
            GuestLookCatalog guestLooks,
            ProductLookCatalog productLooks)
        {
            var result = ShopContentValidator.Validate(idCatalog, guestCatalog, campaignConfig);
            var problems = new List<string>(result.Problems);
            ShopLookCoverage.ValidateBaseLooks(result, biomeLooks, guestLooks, productLooks, problems);
            return problems;
        }

        /// <summary>
        /// Выполняет полную сквозную проверку кампании, экономики, внешности Хорни, перекрёстных ссылок
        /// предпочтений, всех каталогов вида и глобальной уникальности ключей всех 5 каталогов подсказок.
        /// Пустой список означает, что игра готова к запуску.
        /// </summary>
        public static List<string> ValidateCampaign(
            IdCatalog idCatalog,
            GuestCatalog guestCatalog,
            CampaignConfig campaignConfig,
            IngredientCatalog ingredientCatalog,
            EconomyConfig economyConfig,
            HorneyAppearanceCatalog appearanceCatalog,
            BiomeLookCatalog biomeLooks,
            GuestLookCatalog guestLooks,
            ProductLookCatalog productLooks,
            ProductVariantLookCatalog variantLooks,
            IngredientLookCatalog ingredientLooks,
            HorneySkinLookCatalog horneySkinLooks,
            HorneyOutfitLookCatalog horneyOutfitLooks)
        {
            return ValidateCampaignCore(
                idCatalog,
                guestCatalog,
                campaignConfig,
                ingredientCatalog,
                economyConfig,
                appearanceCatalog,
                biomeLooks,
                guestLooks,
                productLooks,
                variantLooks,
                ingredientLooks,
                horneySkinLooks,
                horneyOutfitLooks,
                includeAppearance: true);
        }

        /// <summary>
        /// Выполняет полную сквозную проверку кампании, экономики, рецептов, вариантов товаров и базовых каталогов вида
        /// (перегрузка без каталога внешности Хорни).
        /// </summary>
        public static List<string> ValidateCampaign(
            IdCatalog idCatalog,
            GuestCatalog guestCatalog,
            CampaignConfig campaignConfig,
            IngredientCatalog ingredientCatalog,
            EconomyConfig economyConfig,
            BiomeLookCatalog biomeLooks,
            GuestLookCatalog guestLooks,
            ProductLookCatalog productLooks,
            ProductVariantLookCatalog variantLooks,
            IngredientLookCatalog ingredientLooks)
        {
            return ValidateCampaignCore(
                idCatalog,
                guestCatalog,
                campaignConfig,
                ingredientCatalog,
                economyConfig,
                appearanceCatalog: null,
                biomeLooks,
                guestLooks,
                productLooks,
                variantLooks,
                ingredientLooks,
                horneySkinLooks: null,
                horneyOutfitLooks: null,
                includeAppearance: false);
        }

        /// <summary>
        /// Общее ядро полной проверки кампании, экономики, опциональной внешности Хорни, каталогов вида и подсказок.
        /// </summary>
        private static List<string> ValidateCampaignCore(
            IdCatalog idCatalog,
            GuestCatalog guestCatalog,
            CampaignConfig campaignConfig,
            IngredientCatalog ingredientCatalog,
            EconomyConfig economyConfig,
            HorneyAppearanceCatalog appearanceCatalog,
            BiomeLookCatalog biomeLooks,
            GuestLookCatalog guestLooks,
            ProductLookCatalog productLooks,
            ProductVariantLookCatalog variantLooks,
            IngredientLookCatalog ingredientLooks,
            HorneySkinLookCatalog horneySkinLooks,
            HorneyOutfitLookCatalog horneyOutfitLooks,
            bool includeAppearance)
        {
            var sharedIdCheck = idCatalog != null ? new IdCheck(idCatalog) : null;
            var result = ShopContentValidator.Validate(idCatalog, guestCatalog, campaignConfig, sharedIdCheck);
            var problems = new List<string>(result.Problems);

            ValidateEconomy(
                ingredientCatalog,
                economyConfig,
                result.ParticipatingIngredientIds,
                sharedIdCheck,
                problems);

            if (includeAppearance)
            {
                ValidateAppearance(
                    appearanceCatalog,
                    result.ParticipatingHorneySkinIds,
                    result.ParticipatingHorneyOutfitIds,
                    sharedIdCheck,
                    problems);
            }

            if (sharedIdCheck != null && sharedIdCheck.HasProblems)
            {
                for (var index = 0; index < sharedIdCheck.Problems.Count; index++)
                    problems.Add($"Неизвестный ключ: {sharedIdCheck.Problems[index]}");
            }

            ShopLookCoverage.ValidateBaseLooks(result, biomeLooks, guestLooks, productLooks, problems);
            ShopLookCoverage.ValidateVariantLooks(result.ParticipatingVariantIds, variantLooks, problems);
            ShopLookCoverage.ValidateIngredientLooks(ingredientCatalog, ingredientLooks, problems);

            if (includeAppearance)
                ShopLookCoverage.ValidateHorneyLooks(appearanceCatalog, horneySkinLooks, horneyOutfitLooks, problems);

            TooltipIdValidator.ValidateTooltipIdUniqueness(
                result.ParticipatingProductIds,
                result.ParticipatingVariantIds,
                ingredientCatalog,
                includeAppearance ? appearanceCatalog : null,
                productLooks,
                variantLooks,
                ingredientLooks,
                includeAppearance ? horneySkinLooks : null,
                includeAppearance ? horneyOutfitLooks : null,
                problems);

            return problems;
        }

        /// <summary>
        /// Складывает список ошибок проверки в одно структурированное сообщение для консоли.
        /// </summary>
        public static string FormatReport(IReadOnlyList<string> problems)
        {
            if (problems == null || problems.Count == 0)
                return string.Empty;

            var builder = new StringBuilder();
            builder.Append("Запуск кампании отменён — найдены ошибки настройки контента (")
                .Append(problems.Count).Append("):");

            for (var index = 0; index < problems.Count; index++)
                builder.AppendLine().Append("  • ").Append(problems[index]);

            return builder.ToString();
        }

        /// <summary>
        /// Проверяет каталог ингредиентов, конфиг экономики и перекрёстные ссылки рецептов на каталог ингредиентов.
        /// </summary>
        private static void ValidateEconomy(
            IngredientCatalog ingredientCatalog,
            EconomyConfig economyConfig,
            IReadOnlyCollection<string> recipeIngredientIds,
            IdCheck idCheck,
            List<string> problems)
        {
            if (ingredientCatalog == null)
                problems.Add("Не задан каталог ингредиентов (IngredientCatalog).");
            else
                ingredientCatalog.CollectProblems(idCheck, problems);

            if (economyConfig == null)
                problems.Add("Не задан конфиг экономики (EconomyConfig).");
            else
                economyConfig.CollectProblems(ingredientCatalog, idCheck, problems);

            if (ingredientCatalog == null || recipeIngredientIds == null)
                return;

            foreach (var ingredientId in recipeIngredientIds)
            {
                if (!ingredientCatalog.TryGetById(ingredientId, out _))
                    problems.Add(
                        $"Рецепт товара ссылается на ингредиент '{ingredientId}', которого нет в IngredientCatalog '{ingredientCatalog.name}'.");
            }
        }

        /// <summary>
        /// Проверяет каталог внешности Хорни и перекрёстные ссылки предпочтений гостей и заказов на скины и аутфиты.
        /// </summary>
        private static void ValidateAppearance(
            HorneyAppearanceCatalog appearanceCatalog,
            IReadOnlyCollection<string> preferenceSkinIds,
            IReadOnlyCollection<string> preferenceOutfitIds,
            IdCheck idCheck,
            List<string> problems)
        {
            AppearanceContentValidator.CollectProblems(appearanceCatalog, idCheck, problems);

            if (appearanceCatalog == null)
                return;

            if (preferenceSkinIds != null)
            {
                foreach (var skinId in preferenceSkinIds)
                {
                    if (!appearanceCatalog.TryGetSkin(skinId, out _))
                        problems.Add(
                            $"Предпочтение гостя/заказа ссылается на скин Хорни '{skinId}', которого нет в HorneyAppearanceCatalog '{appearanceCatalog.name}'.");
                }
            }

            if (preferenceOutfitIds != null)
            {
                foreach (var outfitId in preferenceOutfitIds)
                {
                    if (!appearanceCatalog.TryGetOutfit(outfitId, out _, out _))
                        problems.Add(
                            $"Предпочтение гостя/заказа ссылается на аутфит Хорни '{outfitId}', которого нет в HorneyAppearanceCatalog '{appearanceCatalog.name}'.");
                }
            }
        }
    }
}
