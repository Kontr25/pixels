using System;
using System.Collections.Generic;
using Game.Ids;

namespace Game.Shop
{
    /// <summary>
    /// Валидатор готовности контента рабочего дня магазина: собирает все ошибки конфигурации до старта дня
    /// (справочник ключей, расписание, гости, заказы, гипотезы, товары и источники реплик ухода).
    /// </summary>
    public static class ShopContentValidator
    {
        /// <summary>
        /// Минимально допустимое число гипотез в заказе.
        /// </summary>
        private const int MinHypotheses = 1;

        /// <summary>
        /// Максимально допустимое число гипотез в заказе.
        /// </summary>
        private const int MaxHypotheses = 4;

        /// <summary>
        /// Минимально допустимое число товаров у допустимой гипотезы.
        /// </summary>
        private const int MinProducts = 1;

        /// <summary>
        /// Максимально допустимое число товаров в одном списке.
        /// </summary>
        private const int MaxProducts = 6;

        /// <summary>
        /// Выполняет полную проверку контента дня и возвращает список всех проблем вместе со списками
        /// задействованных идентификаторов для сверки с каталогами вида.
        /// </summary>
        public static ShopContentValidationResult Validate(
            IdCatalog idCatalog,
            GuestCatalog guestCatalog,
            ShopDayConfig dayConfig)
        {
            var problems = new List<string>();
            var guestSkins = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            var productIds = new HashSet<string>(StringComparer.Ordinal);

            IdCheck idCheck = null;

            if (idCatalog == null)
            {
                problems.Add("Не задан каталог идентификаторов (IdCatalog).");
            }
            else
            {
                var catalogProblems = new List<string>();
                idCatalog.CollectProblems(catalogProblems);

                for (var index = 0; index < catalogProblems.Count; index++)
                    problems.Add($"IdCatalog '{idCatalog.name}': {catalogProblems[index]}");

                idCheck = new IdCheck(idCatalog);
            }

            if (guestCatalog == null)
                problems.Add("Не задан каталог гостей (GuestCatalog).");

            if (dayConfig == null)
                problems.Add("Не задан конфиг рабочего дня (ShopDayConfig).");

            if (guestCatalog != null)
                ValidateGuestCatalog(guestCatalog, idCheck, problems);

            if (dayConfig != null)
                ValidateDayConfig(dayConfig, guestCatalog, idCheck, problems, guestSkins, productIds);

            if (idCheck != null && idCheck.HasProblems)
            {
                for (var index = 0; index < idCheck.Problems.Count; index++)
                    problems.Add($"Неизвестный ключ: {idCheck.Problems[index]}");
            }

            return new ShopContentValidationResult(problems, guestSkins, productIds);
        }

        /// <summary>
        /// Проверяет реестр гостей на пустые ссылки, пустые и повторяющиеся ключи гостей и скинов.
        /// </summary>
        private static void ValidateGuestCatalog(
            GuestCatalog guestCatalog,
            IdCheck idCheck,
            List<string> problems)
        {
            var seenGuestIds = new HashSet<string>(StringComparer.Ordinal);
            var guests = guestCatalog.Guests;

            for (var index = 0; index < guests.Count; index++)
            {
                var guest = guests[index];

                if (guest == null)
                {
                    problems.Add($"GuestCatalog '{guestCatalog.name}': строка {index} не задана.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(guest.Id))
                {
                    problems.Add($"GuestAsset '{guest.name}': пустой идентификатор гостя.");
                }
                else
                {
                    if (!seenGuestIds.Add(guest.Id))
                        problems.Add($"GuestCatalog '{guestCatalog.name}': дубликат гостя '{guest.Id}'.");

                    idCheck?.Check(IdFieldKind.Guest, guest.Id, $"GuestAsset '{guest.name}'._id");
                }

                ValidateGuestSkins(guest, idCheck, problems);
            }
        }

        /// <summary>
        /// Проверяет ключи скинов одного типа гостя на пустоту, дубли и присутствие в каталоге.
        /// </summary>
        private static void ValidateGuestSkins(GuestAsset guest, IdCheck idCheck, List<string> problems)
        {
            var seenSkins = new HashSet<string>(StringComparer.Ordinal);
            var skins = guest.SkinIds;

            for (var index = 0; index < skins.Count; index++)
            {
                var skinId = skins[index];

                if (string.IsNullOrWhiteSpace(skinId))
                {
                    problems.Add($"GuestAsset '{guest.name}': пустой SkinId в позиции {index}.");
                    continue;
                }

                if (!seenSkins.Add(skinId))
                    problems.Add($"GuestAsset '{guest.name}': дубликат SkinId '{skinId}'.");

                idCheck?.Check(IdFieldKind.GuestSkin, skinId, $"GuestAsset '{guest.name}'._skinIds[{index}]");
            }
        }

        /// <summary>
        /// Проверяет параметры конфига дня, расписание визитов и все участвующие гости и заказы.
        /// </summary>
        private static void ValidateDayConfig(
            ShopDayConfig dayConfig,
            GuestCatalog guestCatalog,
            IdCheck idCheck,
            List<string> problems,
            Dictionary<string, HashSet<string>> guestSkins,
            HashSet<string> productIds)
        {
            if (string.IsNullOrWhiteSpace(dayConfig.DayId))
                problems.Add($"ShopDayConfig '{dayConfig.name}': пустой DayId.");
            else
                idCheck?.Check(IdFieldKind.Day, dayConfig.DayId, $"ShopDayConfig '{dayConfig.name}'._dayId");

            if (string.IsNullOrWhiteSpace(dayConfig.RefuseVariableName))
                problems.Add($"ShopDayConfig '{dayConfig.name}': не задано имя переменной отказа (RefuseVariableName).");

            if (dayConfig.MoodMax < 1)
                problems.Add($"ShopDayConfig '{dayConfig.name}': MoodMax должен быть не меньше 1.");

            if (dayConfig.WrongChoiceMoodPenalty < 1)
                problems.Add($"ShopDayConfig '{dayConfig.name}': WrongChoiceMoodPenalty должен быть не меньше 1.");

            if (dayConfig.PriorityRewardMultiplier < 1f)
                problems.Add($"ShopDayConfig '{dayConfig.name}': PriorityRewardMultiplier должен быть не меньше 1.");

            var visits = dayConfig.Visits;

            if (visits == null || visits.Count == 0)
            {
                problems.Add($"ShopDayConfig '{dayConfig.name}': список визитов дня пуст.");
                return;
            }

            var validatedGuests = new HashSet<GuestAsset>();
            var validatedOrders = new HashSet<OrderAsset>();
            var validatedLeavePairs = new HashSet<string>(StringComparer.Ordinal);

            for (var index = 0; index < visits.Count; index++)
            {
                var slot = visits[index];

                if (slot == null)
                {
                    problems.Add($"ShopDayConfig '{dayConfig.name}': визит {index} не задан.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(slot.GuestId))
                {
                    problems.Add($"ShopDayConfig '{dayConfig.name}': у визита {index} пустой GuestId.");
                    continue;
                }

                idCheck?.Check(
                    IdFieldKind.Guest,
                    slot.GuestId,
                    $"ShopDayConfig '{dayConfig.name}'._visits[{index}]._guestId");

                var guest = guestCatalog != null ? guestCatalog.FindById(slot.GuestId) : null;

                if (guest == null)
                {
                    if (guestCatalog != null)
                        problems.Add($"ShopDayConfig '{dayConfig.name}': гость '{slot.GuestId}' не найден в GuestCatalog.");

                    continue;
                }

                if (validatedGuests.Add(guest))
                    RegisterParticipatingGuest(guest, guestSkins, problems);

                if (slot.FixedOrder != null)
                {
                    ValidateOrderOnce(slot.FixedOrder, idCheck, validatedOrders, productIds, problems);
                    ValidateLeaveSourceOnce(slot.FixedOrder, guest, dayConfig, validatedLeavePairs, problems);
                }
                else
                {
                    ValidateGuestAllowedOrders(guest, dayConfig, idCheck, validatedOrders, validatedLeavePairs, productIds, problems);
                }
            }
        }

        /// <summary>
        /// Проверяет, что у участвующего гостя есть хотя бы один скин, и регистрирует его скины для сверки вида.
        /// </summary>
        private static void RegisterParticipatingGuest(
            GuestAsset guest,
            Dictionary<string, HashSet<string>> guestSkins,
            List<string> problems)
        {
            if (guest.SkinIds.Count == 0)
                problems.Add($"GuestAsset '{guest.name}': список SkinIds пуст.");

            if (string.IsNullOrWhiteSpace(guest.Id))
                return;

            if (!guestSkins.TryGetValue(guest.Id, out var skins))
            {
                skins = new HashSet<string>(StringComparer.Ordinal);
                guestSkins[guest.Id] = skins;
            }

            for (var index = 0; index < guest.SkinIds.Count; index++)
                if (!string.IsNullOrWhiteSpace(guest.SkinIds[index]))
                    skins.Add(guest.SkinIds[index]);
        }

        /// <summary>
        /// Проверяет пул допустимых заказов гостя, если в расписании используется случайный выбор заказа.
        /// </summary>
        private static void ValidateGuestAllowedOrders(
            GuestAsset guest,
            ShopDayConfig dayConfig,
            IdCheck idCheck,
            HashSet<OrderAsset> validatedOrders,
            HashSet<string> validatedLeavePairs,
            HashSet<string> productIds,
            List<string> problems)
        {
            var allowed = guest.AllowedOrders;

            if (allowed.Count == 0)
            {
                problems.Add($"GuestAsset '{guest.name}': список AllowedOrders пуст при отсутствии FixedOrder.");
                return;
            }

            var seenOrderIds = new HashSet<string>(StringComparer.Ordinal);

            for (var index = 0; index < allowed.Count; index++)
            {
                var order = allowed[index];

                if (order == null)
                {
                    problems.Add($"GuestAsset '{guest.name}': пустая ссылка в AllowedOrders[{index}].");
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(order.Id) && !seenOrderIds.Add(order.Id))
                    problems.Add($"GuestAsset '{guest.name}': дубликат заказа '{order.Id}' в AllowedOrders.");

                ValidateOrderOnce(order, idCheck, validatedOrders, productIds, problems);
                ValidateLeaveSourceOnce(order, guest, dayConfig, validatedLeavePairs, problems);
            }
        }

        /// <summary>
        /// Проверяет структуру одного заказа (один раз за проход валидации).
        /// </summary>
        private static void ValidateOrderOnce(
            OrderAsset order,
            IdCheck idCheck,
            HashSet<OrderAsset> validatedOrders,
            HashSet<string> productIds,
            List<string> problems)
        {
            if (!validatedOrders.Add(order))
                return;

            if (string.IsNullOrWhiteSpace(order.Id))
                problems.Add($"OrderAsset '{order.name}': пустой идентификатор заказа.");
            else
                idCheck?.Check(IdFieldKind.Order, order.Id, $"OrderAsset '{order.name}'._id");

            var hypotheses = order.Hypotheses;

            if (hypotheses.Count < MinHypotheses || hypotheses.Count > MaxHypotheses)
                problems.Add(
                    $"OrderAsset '{order.name}': число гипотез должно быть от {MinHypotheses} до {MaxHypotheses} (сейчас {hypotheses.Count}).");

            var hasValidHypothesis = false;
            var defaultListValidated = false;

            for (var index = 0; index < hypotheses.Count; index++)
            {
                var hypothesis = hypotheses[index];

                if (hypothesis == null)
                {
                    problems.Add($"OrderAsset '{order.name}': гипотеза {index} не задана.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(hypothesis.TextKey))
                    problems.Add($"OrderAsset '{order.name}': у гипотезы {index} пустой TextKey.");

                if (hypothesis.Role == DeductionOptionRole.Wrong)
                    continue;

                hasValidHypothesis = true;
                var usesOwnProducts = hypothesis.Products != null && hypothesis.Products.Count > 0;

                if (usesOwnProducts)
                {
                    ValidateProductList(
                        hypothesis.Products,
                        $"OrderAsset '{order.name}', гипотеза {index}",
                        idCheck,
                        productIds,
                        problems);
                }
                else if (!defaultListValidated)
                {
                    defaultListValidated = true;
                    ValidateProductList(
                        order.DefaultProducts,
                        $"OrderAsset '{order.name}', общий список товаров",
                        idCheck,
                        productIds,
                        problems);
                }
            }

            if (hypotheses.Count > 0 && !hasValidHypothesis)
                problems.Add($"OrderAsset '{order.name}': нет ни одной допустимой или приоритетной гипотезы.");
        }

        /// <summary>
        /// Проверяет список вариантов товаров (от 1 до 6, без пропусков и дублей, минимум один верный товар).
        /// </summary>
        private static void ValidateProductList(
            IReadOnlyList<OrderProductOption> options,
            string context,
            IdCheck idCheck,
            HashSet<string> productIds,
            List<string> problems)
        {
            if (options == null || options.Count < MinProducts || options.Count > MaxProducts)
            {
                var count = options != null ? options.Count : 0;
                problems.Add($"{context}: число товаров должно быть от {MinProducts} до {MaxProducts} (сейчас {count}).");

                if (options == null || options.Count == 0)
                    return;
            }

            var hasValidProduct = false;
            var seenAssets = new HashSet<ProductAsset>();
            var seenIds = new HashSet<string>(StringComparer.Ordinal);

            for (var index = 0; index < options.Count; index++)
            {
                var option = options[index];

                if (option == null)
                {
                    problems.Add($"{context}: вариант товара {index} не задан.");
                    continue;
                }

                if (option.Role != DeductionOptionRole.Wrong)
                    hasValidProduct = true;

                var product = option.Product;

                if (product == null)
                {
                    problems.Add($"{context}: в варианте {index} не задан ProductAsset.");
                    continue;
                }

                if (!seenAssets.Add(product))
                    problems.Add($"{context}: товар '{product.name}' указан повторно.");

                if (string.IsNullOrWhiteSpace(product.Id))
                {
                    problems.Add($"ProductAsset '{product.name}': пустой идентификатор товара.");
                }
                else
                {
                    if (!seenIds.Add(product.Id))
                        problems.Add($"{context}: дубликат идентификатора товара '{product.Id}'.");

                    idCheck?.Check(IdFieldKind.Product, product.Id, $"ProductAsset '{product.name}'._id");
                    productIds.Add(product.Id);
                }
            }

            if (!hasValidProduct)
                problems.Add($"{context}: нет ни одного допустимого или приоритетного товара.");
        }

        /// <summary>
        /// Проверяет, что для пары (заказ, гость) задан хотя бы один источник сцены или реплики ухода.
        /// </summary>
        private static void ValidateLeaveSourceOnce(
            OrderAsset order,
            GuestAsset guest,
            ShopDayConfig dayConfig,
            HashSet<string> validatedPairs,
            List<string> problems)
        {
            var pairKey = order.GetInstanceID() + ":" + guest.GetInstanceID();

            if (!validatedPairs.Add(pairKey))
                return;

            if (HasAnyNonEmpty(order.LeaveScenes)
                || HasAnyNonEmpty(guest.DefaultLeaveScenes)
                || HasAnyNonEmpty(dayConfig.FallbackLeaveScenes)
                || HasAnyNonEmpty(guest.DefaultLeaveTextKeys)
                || HasAnyNonEmpty(dayConfig.FallbackLeaveTextKeys))
                return;

            problems.Add(
                $"OrderAsset '{order.name}' / GuestAsset '{guest.name}': не задан ни один источник сцены или реплики ухода.");
        }

        /// <summary>
        /// Есть ли в списке хотя бы одна непустая строка.
        /// </summary>
        private static bool HasAnyNonEmpty(IReadOnlyList<string> values)
        {
            if (values == null)
                return false;

            for (var index = 0; index < values.Count; index++)
                if (!string.IsNullOrWhiteSpace(values[index]))
                    return true;

            return false;
        }
    }
}
