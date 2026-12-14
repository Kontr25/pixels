using System.Collections.Generic;
using System.Text;
using Game.Ids;
using Game.Shop;
using Game.ShopView;

namespace Game.Entry
{
    /// <summary>
    /// Полная проверка готовности контента рабочего дня: объединяет проверку правил из <see cref="ShopContentValidator"/>
    /// со сверкой каталогов внешнего вида <see cref="GuestLookCatalog"/> и <see cref="ProductLookCatalog"/>.
    /// </summary>
    public static class ShopContentLookValidator
    {
        /// <summary>
        /// Проверяет весь участвующий контент дня и возвращает полный список ошибок. Пустой список — контент готов.
        /// </summary>
        public static List<string> Validate(
            IdCatalog idCatalog,
            GuestCatalog guestCatalog,
            ShopDayConfig dayConfig,
            GuestLookCatalog guestLooks,
            ProductLookCatalog productLooks)
        {
            var result = ShopContentValidator.Validate(idCatalog, guestCatalog, dayConfig);
            var problems = new List<string>(result.Problems);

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
            builder.Append("Запуск рабочего дня отменён — найдены ошибки настройки контента (")
                .Append(problems.Count).Append("):");

            for (var index = 0; index < problems.Count; index++)
                builder.AppendLine().Append("  • ").Append(problems[index]);

            return builder.ToString();
        }

        /// <summary>
        /// Проверяет наличие полных записей внешности и имени для всех участвующих гостей и скинов дня.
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
        /// Проверяет наличие полных записей вида и подсказки для всех участвующих товаров дня.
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
