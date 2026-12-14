using System;
using System.Collections.Generic;
using Game.Ids;

namespace Game.Shop
{
    /// <summary>
    /// Валидатор готовности контента кампании: собирает все ошибки конфигурации до старта игры
    /// (справочник ключей, кампания, биомы, дни, пулы рядовых, сюжетные и заскриптованные визиты,
    /// гости, заказы, гипотезы, товары и источники реплик ухода).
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
        /// Выполняет полную проверку контента кампании и возвращает список всех проблем вместе с множествами
        /// задействованных идентификаторов для сверки с каталогами вида.
        /// </summary>
        public static ShopContentValidationResult Validate(
            IdCatalog idCatalog,
            GuestCatalog guestCatalog,
            CampaignConfig campaignConfig)
        {
            var problems = new List<string>();
            var biomeIds = new HashSet<string>(StringComparer.Ordinal);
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

            if (campaignConfig == null)
                problems.Add("Не задан конфиг кампании (CampaignConfig).");

            if (guestCatalog != null)
                ValidateGuestCatalog(guestCatalog, idCheck, problems);

            if (campaignConfig != null)
                ValidateCampaignConfig(campaignConfig, guestCatalog, idCheck, problems, biomeIds, guestSkins, productIds);

            if (idCheck != null && idCheck.HasProblems)
            {
                for (var index = 0; index < idCheck.Problems.Count; index++)
                    problems.Add($"Неизвестный ключ: {idCheck.Problems[index]}");
            }

            return new ShopContentValidationResult(problems, biomeIds, guestSkins, productIds);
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
        /// Проверяет корневые правила кампании, список биомов, уникальность ключей и содержимое всех дней.
        /// </summary>
        private static void ValidateCampaignConfig(
            CampaignConfig campaignConfig,
            GuestCatalog guestCatalog,
            IdCheck idCheck,
            List<string> problems,
            HashSet<string> biomeIds,
            Dictionary<string, HashSet<string>> guestSkins,
            HashSet<string> productIds)
        {
            if (string.IsNullOrWhiteSpace(campaignConfig.RefuseVariableName))
                problems.Add($"CampaignConfig '{campaignConfig.name}': не задано имя переменной отказа (RefuseVariableName).");

            if (campaignConfig.MoodMax < 1)
                problems.Add($"CampaignConfig '{campaignConfig.name}': MoodMax должен быть не меньше 1.");

            if (campaignConfig.WrongChoiceMoodPenalty < 1)
                problems.Add($"CampaignConfig '{campaignConfig.name}': WrongChoiceMoodPenalty должен быть не меньше 1.");

            if (campaignConfig.PriorityRewardMultiplier < 1f)
                problems.Add($"CampaignConfig '{campaignConfig.name}': PriorityRewardMultiplier должен быть не меньше 1.");

            var biomes = campaignConfig.Biomes;

            if (biomes == null || biomes.Count == 0)
            {
                problems.Add($"CampaignConfig '{campaignConfig.name}': список биомов кампании пуст.");
                return;
            }

            var seenBiomeIds = new HashSet<string>(StringComparer.Ordinal);
            var seenDayIds = new HashSet<string>(StringComparer.Ordinal);
            var seenScriptedIds = new HashSet<string>(StringComparer.Ordinal);
            var validatedGuests = new HashSet<GuestAsset>();
            var validatedOrders = new HashSet<OrderAsset>();
            var validatedLeavePairs = new HashSet<string>(StringComparer.Ordinal);

            for (var index = 0; index < biomes.Count; index++)
            {
                var biome = biomes[index];

                if (biome == null)
                {
                    problems.Add($"CampaignConfig '{campaignConfig.name}': биом {index} не задан.");
                    continue;
                }

                ValidateBiomeConfig(
                    biome,
                    campaignConfig,
                    guestCatalog,
                    idCheck,
                    seenBiomeIds,
                    seenDayIds,
                    seenScriptedIds,
                    validatedGuests,
                    validatedOrders,
                    validatedLeavePairs,
                    biomeIds,
                    guestSkins,
                    productIds,
                    problems);
            }
        }

        /// <summary>
        /// Проверяет один биом: ключ биома, пул рядовых гостей и все рабочие дни биома.
        /// </summary>
        private static void ValidateBiomeConfig(
            BiomeConfig biome,
            CampaignConfig campaignConfig,
            GuestCatalog guestCatalog,
            IdCheck idCheck,
            HashSet<string> seenBiomeIds,
            HashSet<string> seenDayIds,
            HashSet<string> seenScriptedIds,
            HashSet<GuestAsset> validatedGuests,
            HashSet<OrderAsset> validatedOrders,
            HashSet<string> validatedLeavePairs,
            HashSet<string> biomeIds,
            Dictionary<string, HashSet<string>> guestSkins,
            HashSet<string> productIds,
            List<string> problems)
        {
            if (string.IsNullOrWhiteSpace(biome.BiomeId))
            {
                problems.Add($"BiomeConfig '{biome.name}': пустой BiomeId.");
            }
            else
            {
                if (!seenBiomeIds.Add(biome.BiomeId))
                    problems.Add($"BiomeConfig '{biome.name}': дубликат BiomeId '{biome.BiomeId}' в кампании.");

                idCheck?.Check(IdFieldKind.Biome, biome.BiomeId, $"BiomeConfig '{biome.name}'._biomeId");
                biomeIds.Add(biome.BiomeId);
            }

            var days = biome.Days;
            var anyDayUsesRegular = false;

            if (days == null || days.Count == 0)
            {
                problems.Add($"BiomeConfig '{biome.name}': список дней биома пуст.");
            }
            else
            {
                for (var index = 0; index < days.Count; index++)
                {
                    var day = days[index];

                    if (day == null)
                    {
                        problems.Add($"BiomeConfig '{biome.name}': день {index} не задан.");
                        continue;
                    }

                    if (day.RegularMaxCount > 0)
                        anyDayUsesRegular = true;

                    ValidateDayConfig(
                        day,
                        campaignConfig,
                        guestCatalog,
                        idCheck,
                        seenDayIds,
                        seenScriptedIds,
                        validatedGuests,
                        validatedOrders,
                        validatedLeavePairs,
                        guestSkins,
                        productIds,
                        problems);
                }
            }

            ValidateBiomeRegularPool(
                biome,
                anyDayUsesRegular,
                campaignConfig,
                guestCatalog,
                idCheck,
                validatedGuests,
                validatedOrders,
                validatedLeavePairs,
                guestSkins,
                productIds,
                problems);
        }

        /// <summary>
        /// Проверяет пул рядовых типов гостей биома: только клиенты типа Regular, без пустых и дублей.
        /// </summary>
        private static void ValidateBiomeRegularPool(
            BiomeConfig biome,
            bool anyDayUsesRegular,
            CampaignConfig campaignConfig,
            GuestCatalog guestCatalog,
            IdCheck idCheck,
            HashSet<GuestAsset> validatedGuests,
            HashSet<OrderAsset> validatedOrders,
            HashSet<string> validatedLeavePairs,
            Dictionary<string, HashSet<string>> guestSkins,
            HashSet<string> productIds,
            List<string> problems)
        {
            var regularIds = biome.RegularGuestIds;
            var seenInBiome = new HashSet<string>(StringComparer.Ordinal);
            var validRegularCount = 0;

            for (var index = 0; index < regularIds.Count; index++)
            {
                var guestId = regularIds[index];

                if (string.IsNullOrWhiteSpace(guestId))
                {
                    problems.Add($"BiomeConfig '{biome.name}': пустой ключ в RegularGuestIds[{index}].");
                    continue;
                }

                if (!seenInBiome.Add(guestId))
                    problems.Add($"BiomeConfig '{biome.name}': дубликат рядового гостя '{guestId}' в RegularGuestIds.");

                idCheck?.Check(IdFieldKind.Guest, guestId, $"BiomeConfig '{biome.name}'._regularGuestIds[{index}]");

                var guest = guestCatalog != null ? guestCatalog.FindById(guestId) : null;

                if (guest == null)
                {
                    if (guestCatalog != null)
                        problems.Add($"BiomeConfig '{biome.name}': рядовой гость '{guestId}' не найден в GuestCatalog.");

                    continue;
                }

                if (guest.ClientType != GuestClientType.Regular)
                {
                    problems.Add(
                        $"BiomeConfig '{biome.name}': гость '{guestId}' имеет тип {guest.ClientType}, но в RegularGuestIds допускаются только Regular.");
                    continue;
                }

                validRegularCount++;

                if (validatedGuests.Add(guest))
                    RegisterParticipatingGuest(guest, guestSkins, problems);

                ValidateGuestAllowedOrders(
                    guest,
                    campaignConfig,
                    idCheck,
                    validatedOrders,
                    validatedLeavePairs,
                    productIds,
                    problems);
            }

            if (anyDayUsesRegular && validRegularCount == 0)
                problems.Add(
                    $"BiomeConfig '{biome.name}': пул RegularGuestIds пуст, хотя в днях биома заданы рядовые гости.");
        }

        /// <summary>
        /// Проверяет один рабочий день: ключ дня, диапазон рядовых, возможность нуля гостей и фиксированные визиты.
        /// </summary>
        private static void ValidateDayConfig(
            ShopDayConfig dayConfig,
            CampaignConfig campaignConfig,
            GuestCatalog guestCatalog,
            IdCheck idCheck,
            HashSet<string> seenDayIds,
            HashSet<string> seenScriptedIds,
            HashSet<GuestAsset> validatedGuests,
            HashSet<OrderAsset> validatedOrders,
            HashSet<string> validatedLeavePairs,
            Dictionary<string, HashSet<string>> guestSkins,
            HashSet<string> productIds,
            List<string> problems)
        {
            if (string.IsNullOrWhiteSpace(dayConfig.DayId))
            {
                problems.Add($"ShopDayConfig '{dayConfig.name}': пустой DayId.");
            }
            else
            {
                if (!seenDayIds.Add(dayConfig.DayId))
                    problems.Add($"ShopDayConfig '{dayConfig.name}': дубликат DayId '{dayConfig.DayId}' в кампании.");

                idCheck?.Check(IdFieldKind.Day, dayConfig.DayId, $"ShopDayConfig '{dayConfig.name}'._dayId");
            }

            if (dayConfig.RegularMinCount < 0)
                problems.Add($"ShopDayConfig '{dayConfig.name}': RegularMinCount не может быть отрицательным.");

            if (dayConfig.RegularMaxCount < dayConfig.RegularMinCount)
                problems.Add(
                    $"ShopDayConfig '{dayConfig.name}': RegularMaxCount ({dayConfig.RegularMaxCount}) меньше RegularMinCount ({dayConfig.RegularMinCount}).");

            var fixedVisits = dayConfig.FixedVisits;

            if (dayConfig.RegularMinCount == 0 && (fixedVisits == null || fixedVisits.Count == 0))
                problems.Add(
                    $"ShopDayConfig '{dayConfig.name}': возможен день с 0 гостей (RegularMinCount == 0 и FixedVisits пуст).");

            if (fixedVisits == null)
                return;

            for (var index = 0; index < fixedVisits.Count; index++)
            {
                ValidateFixedVisitSlot(
                    dayConfig,
                    fixedVisits[index],
                    index,
                    campaignConfig,
                    guestCatalog,
                    idCheck,
                    seenScriptedIds,
                    validatedGuests,
                    validatedOrders,
                    validatedLeavePairs,
                    guestSkins,
                    productIds,
                    problems);
            }
        }

        /// <summary>
        /// Проверяет один слот фиксированного визита (сюжетного или заскриптованного).
        /// </summary>
        private static void ValidateFixedVisitSlot(
            ShopDayConfig dayConfig,
            FixedVisitSlot slot,
            int index,
            CampaignConfig campaignConfig,
            GuestCatalog guestCatalog,
            IdCheck idCheck,
            HashSet<string> seenScriptedIds,
            HashSet<GuestAsset> validatedGuests,
            HashSet<OrderAsset> validatedOrders,
            HashSet<string> validatedLeavePairs,
            Dictionary<string, HashSet<string>> guestSkins,
            HashSet<string> productIds,
            List<string> problems)
        {
            var context = $"ShopDayConfig '{dayConfig.name}'._fixedVisits[{index}]";

            if (slot == null)
            {
                problems.Add($"{context}: слот не задан.");
                return;
            }

            if (slot.Placement == VisitQueuePlacement.AtIndex && slot.PlacementIndex < 1)
                problems.Add($"{context}: PlacementIndex должен быть не меньше 1.");

            if (string.IsNullOrWhiteSpace(slot.GuestId))
            {
                problems.Add($"{context}: пустой GuestId.");
                return;
            }

            idCheck?.Check(IdFieldKind.Guest, slot.GuestId, $"{context}._guestId");

            var guest = guestCatalog != null ? guestCatalog.FindById(slot.GuestId) : null;

            if (guest == null)
            {
                if (guestCatalog != null)
                    problems.Add($"{context}: гость '{slot.GuestId}' не найден в GuestCatalog.");

                return;
            }

            if (guest.ClientType == GuestClientType.Regular)
            {
                problems.Add(
                    $"{context}: рядовой гость '{slot.GuestId}' не допускается в FixedVisits (рядовые настраиваются пулом биома).");
                return;
            }

            if (validatedGuests.Add(guest))
                RegisterParticipatingGuest(guest, guestSkins, problems);

            if (guest.ClientType == GuestClientType.Scripted)
                ValidateScriptedSlotFields(slot, guest, context, idCheck, seenScriptedIds, problems);
            else if (!string.IsNullOrWhiteSpace(slot.FixedSkinId))
                ValidateFixedSkin(slot.FixedSkinId, guest, context, idCheck, problems);

            if (slot.FixedOrder != null)
            {
                ValidateOrderOnce(slot.FixedOrder, idCheck, validatedOrders, productIds, problems);
                ValidateLeaveSourceOnce(slot.FixedOrder, guest, campaignConfig, validatedLeavePairs, problems);
            }
            else if (guest.ClientType == GuestClientType.Story)
            {
                ValidateGuestAllowedOrders(
                    guest,
                    campaignConfig,
                    idCheck,
                    validatedOrders,
                    validatedLeavePairs,
                    productIds,
                    problems);
            }
        }

        /// <summary>
        /// Проверяет обязательные поля заскриптованного визита: уникальный ключ, заказ, скин и параметры переноса.
        /// </summary>
        private static void ValidateScriptedSlotFields(
            FixedVisitSlot slot,
            GuestAsset guest,
            string context,
            IdCheck idCheck,
            HashSet<string> seenScriptedIds,
            List<string> problems)
        {
            if (string.IsNullOrWhiteSpace(slot.ScriptedVisitId))
            {
                problems.Add($"{context}: для заскриптованного визита не задан ScriptedVisitId.");
            }
            else
            {
                if (!seenScriptedIds.Add(slot.ScriptedVisitId))
                    problems.Add($"{context}: дубликат ScriptedVisitId '{slot.ScriptedVisitId}' в кампании.");

                idCheck?.Check(IdFieldKind.ScriptedVisit, slot.ScriptedVisitId, $"{context}._scriptedVisitId");
            }

            if (slot.FixedOrder == null)
                problems.Add($"{context}: для заскриптованного визита обязателен FixedOrder.");

            if (string.IsNullOrWhiteSpace(slot.FixedSkinId))
                problems.Add($"{context}: для заскриптованного визита обязателен FixedSkinId.");
            else
                ValidateFixedSkin(slot.FixedSkinId, guest, context, idCheck, problems);

            if (slot.MaxRetries < 0)
                problems.Add($"{context}: MaxRetries не может быть отрицательным.");

            if (slot.RetryWindowDays < 0)
                problems.Add($"{context}: RetryWindowDays не может быть отрицательным.");
        }

        /// <summary>
        /// Проверяет фиксированный скин в каталоге ключей и списке скинов указанного гостя.
        /// </summary>
        private static void ValidateFixedSkin(
            string fixedSkinId,
            GuestAsset guest,
            string context,
            IdCheck idCheck,
            List<string> problems)
        {
            idCheck?.Check(IdFieldKind.GuestSkin, fixedSkinId, $"{context}._fixedSkinId");

            for (var index = 0; index < guest.SkinIds.Count; index++)
                if (string.Equals(guest.SkinIds[index], fixedSkinId, StringComparison.Ordinal))
                    return;

            problems.Add($"{context}: скин '{fixedSkinId}' не входит в SkinIds гостя '{guest.Id}'.");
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
        /// Проверяет пул допустимых заказов гостя при использовании случайного выбора заказа.
        /// </summary>
        private static void ValidateGuestAllowedOrders(
            GuestAsset guest,
            CampaignConfig campaignConfig,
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
                ValidateLeaveSourceOnce(order, guest, campaignConfig, validatedLeavePairs, problems);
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
            CampaignConfig campaignConfig,
            HashSet<string> validatedPairs,
            List<string> problems)
        {
            var pairKey = order.GetInstanceID() + ":" + guest.GetInstanceID();

            if (!validatedPairs.Add(pairKey))
                return;

            if (HasAnyNonEmpty(order.LeaveScenes)
                || HasAnyNonEmpty(guest.DefaultLeaveScenes)
                || HasAnyNonEmpty(campaignConfig.FallbackLeaveScenes)
                || HasAnyNonEmpty(guest.DefaultLeaveTextKeys)
                || HasAnyNonEmpty(campaignConfig.FallbackLeaveTextKeys))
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
