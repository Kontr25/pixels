using System;
using System.Collections.Generic;
using System.Text;
using Game.Economy;
using Game.Ids;
using Game.Shop;
using Game.ShopView;
using StarterKit.Tooltips;

namespace Game.Entry
{
    /// <summary>
    /// Полная проверка готовности контента кампании и экономики до старта игры:
    /// объединяет проверку правил кампании (<see cref="ShopContentValidator"/>), каталога ингредиентов,
    /// конфига экономики (анти-арбитраж, цены, стартовый склад), перекрёстных ссылок рецептов,
    /// всех каталогов вида и глобальной уникальности ключей подсказок между тремя каталогами.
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
            ValidateBaseLooks(result, biomeLooks, guestLooks, productLooks, problems);
            return problems;
        }

        /// <summary>
        /// Выполняет полную сквозную проверку кампании, экономики, рецептов, вариантов товаров и всех каталогов вида.
        /// Пустой список означает, что игра готова к запуску.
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
            var result = ShopContentValidator.Validate(idCatalog, guestCatalog, campaignConfig);
            var problems = new List<string>(result.Problems);

            var economyIdCheck = idCatalog != null ? new IdCheck(idCatalog) : null;
            ValidateEconomy(
                ingredientCatalog,
                economyConfig,
                result.ParticipatingIngredientIds,
                economyIdCheck,
                problems);

            if (economyIdCheck != null && economyIdCheck.HasProblems)
            {
                for (var index = 0; index < economyIdCheck.Problems.Count; index++)
                    problems.Add($"Неизвестный ключ: {economyIdCheck.Problems[index]}");
            }

            ValidateBaseLooks(result, biomeLooks, guestLooks, productLooks, problems);
            ValidateVariantLooks(result.ParticipatingVariantIds, variantLooks, problems);
            ValidateIngredientLooks(ingredientCatalog, ingredientLooks, problems);
            ValidateTooltipIdUniqueness(
                result.ParticipatingProductIds,
                result.ParticipatingVariantIds,
                ingredientCatalog,
                productLooks,
                variantLooks,
                ingredientLooks,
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
        /// Проверяет базовые каталоги вида: биомы, гости со скинами и базовые товары.
        /// </summary>
        private static void ValidateBaseLooks(
            ShopContentValidationResult result,
            BiomeLookCatalog biomeLooks,
            GuestLookCatalog guestLooks,
            ProductLookCatalog productLooks,
            List<string> problems)
        {
            if (biomeLooks == null)
            {
                problems.Add("Не задан каталог вида биомов (BiomeLookCatalog).");
            }
            else
            {
                biomeLooks.CollectProblems(problems);
                ValidateBiomeCoverage(result.ParticipatingBiomeIds, biomeLooks, problems);
            }

            if (guestLooks == null)
            {
                problems.Add("Не задан каталог внешности гостей (GuestLookCatalog).");
            }
            else
            {
                guestLooks.CollectProblems(problems);
                ValidateGuestSkinsCoverage(result.ParticipatingGuestSkins, guestLooks, problems);
            }

            if (productLooks == null)
            {
                problems.Add("Не задан каталог вида и подсказок товаров (ProductLookCatalog).");
            }
            else
            {
                productLooks.CollectProblems(problems);
                ValidateProductCoverage(result.ParticipatingProductIds, productLooks, problems);
            }
        }

        /// <summary>
        /// Проверяет каталог вида вариантов товаров и покрытие всех участвующих вариантов кампании.
        /// </summary>
        private static void ValidateVariantLooks(
            IReadOnlyCollection<string> variantIds,
            ProductVariantLookCatalog variantLooks,
            List<string> problems)
        {
            if (variantLooks == null)
            {
                problems.Add("Не задан каталог вида и подсказок вариантов товаров (ProductVariantLookCatalog).");
                return;
            }

            variantLooks.CollectProblems(problems);

            if (variantIds == null)
                return;

            foreach (var variantId in variantIds)
            {
                if (!variantLooks.TryGetEntry(variantId, out _))
                    problems.Add(
                        $"ProductVariantLookCatalog '{variantLooks.name}': нет записи внешнего вида для варианта товара '{variantId}'.");
            }
        }

        /// <summary>
        /// Проверяет каталог вида ингредиентов и покрытие всех ингредиентов из каталога экономики.
        /// </summary>
        private static void ValidateIngredientLooks(
            IngredientCatalog ingredientCatalog,
            IngredientLookCatalog ingredientLooks,
            List<string> problems)
        {
            if (ingredientLooks == null)
            {
                problems.Add("Не задан каталог вида и подсказок ингредиентов (IngredientLookCatalog).");
                return;
            }

            ingredientLooks.CollectProblems(problems);

            if (ingredientCatalog == null)
                return;

            var ingredients = ingredientCatalog.Ingredients;

            for (var index = 0; index < ingredients.Count; index++)
            {
                var ingredient = ingredients[index];

                if (ingredient == null || string.IsNullOrWhiteSpace(ingredient.Id))
                    continue;

                if (!ingredientLooks.TryGetEntry(ingredient.Id, out _))
                    problems.Add(
                        $"IngredientLookCatalog '{ingredientLooks.name}': нет записи внешнего вида для ингредиента '{ingredient.Id}'.");
            }
        }

        /// <summary>
        /// Проверяет глобальную уникальность идентификаторов между товарами, вариантами и ингредиентами
        /// как в логических каталогах, так и в трёх каталогах подсказок (Inv-6).
        /// </summary>
        private static void ValidateTooltipIdUniqueness(
            IReadOnlyCollection<string> productIds,
            IReadOnlyCollection<string> variantIds,
            IngredientCatalog ingredientCatalog,
            ProductLookCatalog productLooks,
            ProductVariantLookCatalog variantLooks,
            IngredientLookCatalog ingredientLooks,
            List<string> problems)
        {
            var seenCatalogOwners = new Dictionary<string, string>(StringComparer.Ordinal);
            RegisterTooltipCatalogIds(productLooks, seenCatalogOwners, problems);
            RegisterTooltipCatalogIds(variantLooks, seenCatalogOwners, problems);
            RegisterTooltipCatalogIds(ingredientLooks, seenCatalogOwners, problems);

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

        /// <summary>
        /// Проверяет наличие записей в каталоге биомов для всех биомов кампании.
        /// </summary>
        private static void ValidateBiomeCoverage(
            IReadOnlyCollection<string> biomeIds,
            BiomeLookCatalog biomeLooks,
            List<string> problems)
        {
            foreach (var biomeId in biomeIds)
            {
                if (!biomeLooks.TryGetBiome(biomeId, out _))
                    problems.Add(
                        $"BiomeLookCatalog '{biomeLooks.name}': нет записи внешнего вида для биома '{biomeId}'.");
            }
        }

        /// <summary>
        /// Проверяет наличие записей внешности для всех участвующих гостей и скинов кампании.
        /// </summary>
        private static void ValidateGuestSkinsCoverage(
            IReadOnlyDictionary<string, HashSet<string>> guestSkins,
            GuestLookCatalog guestLooks,
            List<string> problems)
        {
            foreach (var pair in guestSkins)
            {
                var guestId = pair.Key;

                foreach (var skinId in pair.Value)
                {
                    if (!guestLooks.TryGetSkin(guestId, skinId, out _))
                        problems.Add(
                            $"GuestLookCatalog '{guestLooks.name}': нет записи для гостя '{guestId}' со скином '{skinId}'.");
                }
            }
        }

        /// <summary>
        /// Проверяет наличие записей вида и подсказки для всех участвующих товаров кампании.
        /// </summary>
        private static void ValidateProductCoverage(
            IReadOnlyCollection<string> productIds,
            ProductLookCatalog productLooks,
            List<string> problems)
        {
            foreach (var productId in productIds)
            {
                if (!productLooks.TryGetEntry(productId, out _))
                    problems.Add(
                        $"ProductLookCatalog '{productLooks.name}': нет записи внешнего вида для товара '{productId}'.");
            }
        }
    }
}
