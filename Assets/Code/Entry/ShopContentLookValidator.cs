using System.Collections.Generic;
using System.Text;
using Game.Ids;
using Game.Shop;
using Game.ShopView;

namespace Game.Entry
{
    /// <summary>
    /// Полная проверка готовности контента кампании: объединяет проверку правил из <see cref="ShopContentValidator"/>
    /// со сверкой каталогов внешнего вида <see cref="BiomeLookCatalog"/>, <see cref="GuestLookCatalog"/>
    /// и <see cref="ProductLookCatalog"/>.
    /// </summary>
    public static class ShopContentLookValidator
    {
        /// <summary>
        /// Проверяет весь контент кампании и каталоги вида и возвращает полный список ошибок.
        /// Пустой список означает, что кампания готова к запуску.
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
        /// Проверяет наличие записей и ключей названий в каталоге биомов для всех биомов кампании.
        /// </summary>
        private static void ValidateBiomeCoverage(
            IReadOnlyCollection<string> biomeIds,
            BiomeLookCatalog biomeLooks,
            List<string> problems)
        {
            foreach (var biomeId in biomeIds)
            {
                if (!biomeLooks.TryGetBiome(biomeId, out var entry))
                {
                    problems.Add(
                        $"BiomeLookCatalog '{biomeLooks.name}': нет записи внешнего вида для биома '{biomeId}'.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(entry.DisplayNameKey))
                    problems.Add(
                        $"BiomeLookCatalog '{biomeLooks.name}': у биома '{biomeId}' пустой ключ названия.");
            }
        }

        /// <summary>
        /// Проверяет наличие полных записей внешности и имени для всех участвующих гостей и скинов кампании.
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
                    if (!guestLooks.TryGetSkin(guestId, skinId, out var look))
                    {
                        problems.Add(
                            $"GuestLookCatalog '{guestLooks.name}': нет записи для гостя '{guestId}' со скином '{skinId}'.");
                        continue;
                    }

                    if (look.Sprite == null)
                        problems.Add(
                            $"GuestLookCatalog '{guestLooks.name}': у гостя '{guestId}' / '{skinId}' не задан спрайт.");

                    if (string.IsNullOrWhiteSpace(look.NameKey))
                        problems.Add(
                            $"GuestLookCatalog '{guestLooks.name}': у гостя '{guestId}' / '{skinId}' пустой ключ имени.");
                }
            }
        }

        /// <summary>
        /// Проверяет наличие полных записей вида и подсказки для всех участвующих товаров кампании.
        /// </summary>
        private static void ValidateProductCoverage(
            IReadOnlyCollection<string> productIds,
            ProductLookCatalog productLooks,
            List<string> problems)
        {
            foreach (var productId in productIds)
            {
                if (!productLooks.TryGetEntry(productId, out var entry))
                {
                    problems.Add(
                        $"ProductLookCatalog '{productLooks.name}': нет записи внешнего вида для товара '{productId}'.");
                    continue;
                }

                if (entry.Icon == null)
                    problems.Add(
                        $"ProductLookCatalog '{productLooks.name}': у товара '{productId}' не задана иконка.");

                if (string.IsNullOrWhiteSpace(entry.NameKey))
                    problems.Add(
                        $"ProductLookCatalog '{productLooks.name}': у товара '{productId}' пустой ключ названия.");

                if (string.IsNullOrWhiteSpace(entry.DescriptionKey))
                    problems.Add(
                        $"ProductLookCatalog '{productLooks.name}': у товара '{productId}' пустой ключ описания.");
            }
        }
    }
}
