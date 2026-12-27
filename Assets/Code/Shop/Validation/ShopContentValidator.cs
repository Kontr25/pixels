using System;
using System.Collections.Generic;
using Game.Ids;
using Game.Modifiers;

namespace Game.Shop
{
    /// <summary>
    /// Валидатор готовности контента кампании: собирает все ошибки конфигурации до старта игры
    /// (справочник ключей, кампания, биомы, дни, пулы рядовых, сюжетные и заскриптованные визиты,
    /// гости, заказы, гипотезы, товары, рецепты, варианты товаров и источники реплик ухода).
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
        /// задействованных идентификаторов для сверки с каталогами вида и экономики.
        /// </summary>
        public static ShopContentValidationResult Validate(
            IdCatalog idCatalog,
            GuestCatalog guestCatalog,
            CampaignConfig campaignConfig)
        {
            return Validate(idCatalog, guestCatalog, campaignConfig, sharedIdCheck: null);
        }

        /// <summary>
        /// Выполняет полную проверку контента кампании с возможностью переиспользовать общий <see cref="IdCheck"/>
        /// без повторной индексации <see cref="IdCatalog"/>. Если <paramref name="sharedIdCheck"/> передан извне,
        /// его ошибки выгружает вызывающий.
        /// </summary>
        public static ShopContentValidationResult Validate(
            IdCatalog idCatalog,
            GuestCatalog guestCatalog,
            CampaignConfig campaignConfig,
            IdCheck sharedIdCheck)
        {
            var state = new ValidationState();
            var ownsIdCheck = sharedIdCheck == null;

            if (idCatalog == null)
            {
                state.Problems.Add("Не задан каталог идентификаторов (IdCatalog).");
            }
            else
            {
                var catalogProblems = new List<string>();
                idCatalog.CollectProblems(catalogProblems);

                for (var index = 0; index < catalogProblems.Count; index++)
                    state.Problems.Add($"IdCatalog '{idCatalog.name}': {catalogProblems[index]}");

                state.IdCheck = sharedIdCheck ?? new IdCheck(idCatalog);
            }

            if (guestCatalog == null)
                state.Problems.Add("Не задан каталог гостей (GuestCatalog).");

            if (campaignConfig == null)
                state.Problems.Add("Не задан конфиг кампании (CampaignConfig).");

            if (guestCatalog != null)
                ValidateGuestCatalog(guestCatalog, state);

            if (campaignConfig != null)
                ValidateCampaignConfig(campaignConfig, guestCatalog, state);

            if (ownsIdCheck && state.IdCheck != null && state.IdCheck.HasProblems)
            {
                for (var index = 0; index < state.IdCheck.Problems.Count; index++)
                    state.Problems.Add($"Неизвестный ключ: {state.IdCheck.Problems[index]}");
            }

            return new ShopContentValidationResult(
                state.Problems,
                state.BiomeIds,
                state.GuestSkins,
                state.ProductIds,
                state.VariantIds,
                state.IngredientIds,
                state.HorneySkinIds,
                state.HorneyOutfitIds);
        }

        /// <summary>
        /// Проверяет реестр гостей на пустые ссылки, пустые и повторяющиеся ключи гостей и скинов.
        /// </summary>
        private static void ValidateGuestCatalog(GuestCatalog guestCatalog, ValidationState state)
        {
            var seenGuestIds = new HashSet<string>(StringComparer.Ordinal);
            var guests = guestCatalog.Guests;

            for (var index = 0; index < guests.Count; index++)
            {
                var guest = guests[index];

                if (guest == null)
                {
                    state.Problems.Add($"GuestCatalog '{guestCatalog.name}': строка {index} не задана.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(guest.Id))
                {
                    state.Problems.Add($"GuestAsset '{guest.name}': пустой идентификатор гостя.");
                }
                else
                {
                    if (!seenGuestIds.Add(guest.Id))
                        state.Problems.Add($"GuestCatalog '{guestCatalog.name}': дубликат гостя '{guest.Id}'.");

                    state.IdCheck?.Check(IdFieldKind.Guest, guest.Id, $"GuestAsset '{guest.name}'._id");
                }

                ValidateGuestSkins(guest, state);
                ValidateGuestSkinModifiers(guest, state);
                ValidateAppearancePreferences(
                    guest.AppearancePreferences,
                    $"GuestAsset '{guest.name}'.AppearancePreferences",
                    state);
            }
        }

        /// <summary>
        /// Проверяет правила модификаторов особых скинов гостя: принадлежность скина гостю, отсутствие дублей и валидность записей.
        /// </summary>
        private static void ValidateGuestSkinModifiers(GuestAsset guest, ValidationState state)
        {
            var rules = guest.SkinModifiers;

            if (rules == null || rules.Count == 0)
                return;

            var validSkins = new HashSet<string>(StringComparer.Ordinal);

            for (var index = 0; index < guest.SkinIds.Count; index++)
            {
                if (!string.IsNullOrWhiteSpace(guest.SkinIds[index]))
                    validSkins.Add(guest.SkinIds[index]);
            }

            var seenRuleSkins = new HashSet<string>(StringComparer.Ordinal);

            for (var index = 0; index < rules.Count; index++)
            {
                var rule = rules[index];
                var context = $"GuestAsset '{guest.name}'.SkinModifiers[{index}]";

                if (rule == null)
                {
                    state.Problems.Add($"{context}: правило не задано.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(rule.SkinId))
                {
                    state.Problems.Add($"{context}: пустой SkinId.");
                }
                else
                {
                    state.IdCheck?.Check(IdFieldKind.GuestSkin, rule.SkinId, $"{context}._skinId");

                    if (!validSkins.Contains(rule.SkinId))
                        state.Problems.Add($"{context}: скин '{rule.SkinId}' отсутствует в SkinIds гостя '{guest.name}'.");

                    if (!seenRuleSkins.Add(rule.SkinId))
                        state.Problems.Add($"{context}: дубликат правила модификаторов для скина '{rule.SkinId}'.");
                }

                ValidateModifiers(rule.Modifiers, $"{context}.Modifiers", state);
            }
        }

        /// <summary>
        /// Проверяет список предпочтений внешности Хорни (грин- и ред-флагов): ровно одна заполненная цель,
        /// валидность вида, ключей и индивидуальных модификаторов.
        /// </summary>
        private static void ValidateAppearancePreferences(
            IReadOnlyList<GuestAppearancePreference> preferences,
            string context,
            ValidationState state)
        {
            if (preferences == null || preferences.Count == 0)
                return;

            for (var index = 0; index < preferences.Count; index++)
            {
                var rule = preferences[index];
                var ruleContext = $"{context}[{index}]";

                if (rule == null)
                {
                    state.Problems.Add($"{ruleContext}: правило предпочтения не задано.");
                    continue;
                }

                if (!Enum.IsDefined(typeof(AppearancePreferenceKind), rule.Kind))
                    state.Problems.Add($"{ruleContext}: недопустимый вид предпочтения ({rule.Kind}).");

                var hasSkin = !string.IsNullOrWhiteSpace(rule.HorneySkinId);
                var hasOutfit = !string.IsNullOrWhiteSpace(rule.HorneyOutfitId);

                if (!hasSkin && !hasOutfit)
                {
                    state.Problems.Add($"{ruleContext}: не заданы ни HorneySkinId, ни HorneyOutfitId (должно быть заполнено ровно одно поле).");
                }
                else if (hasSkin && hasOutfit)
                {
                    state.Problems.Add($"{ruleContext}: заполнены одновременно HorneySkinId ('{rule.HorneySkinId}') и HorneyOutfitId ('{rule.HorneyOutfitId}') — допустимо ровно одно поле.");
                }

                if (hasSkin)
                {
                    state.IdCheck?.Check(IdFieldKind.HorneySkin, rule.HorneySkinId, $"{ruleContext}._horneySkinId");
                    state.HorneySkinIds.Add(rule.HorneySkinId);
                }

                if (hasOutfit)
                {
                    state.IdCheck?.Check(IdFieldKind.HorneyOutfit, rule.HorneyOutfitId, $"{ruleContext}._horneyOutfitId");
                    state.HorneyOutfitIds.Add(rule.HorneyOutfitId);
                }

                ValidateModifiers(rule.CustomModifiers, $"{ruleContext}.CustomModifiers", state);
            }
        }

        /// <summary>
        /// Проверяет уникальность непустых имён переменных Naninovel, заданных в конфиге кампании.
        /// </summary>
        private static void ValidateCampaignSceneVariableNames(CampaignConfig campaignConfig, ValidationState state)
        {
            var seenNames = new Dictionary<string, string>(StringComparer.Ordinal);
            CheckSceneVariableName(campaignConfig.name, "RefuseVariableName", campaignConfig.RefuseVariableName, seenNames, state);
            CheckSceneVariableName(campaignConfig.name, "HorneySkinVariableName", campaignConfig.HorneySkinVariableName, seenNames, state);
            CheckSceneVariableName(campaignConfig.name, "HorneyOutfitVariableName", campaignConfig.HorneyOutfitVariableName, seenNames, state);
            CheckSceneVariableName(campaignConfig.name, "GuestGreenFlagVariableName", campaignConfig.GuestGreenFlagVariableName, seenNames, state);
            CheckSceneVariableName(campaignConfig.name, "GuestRedFlagVariableName", campaignConfig.GuestRedFlagVariableName, seenNames, state);
        }

        /// <summary>
        /// Проверяет одно непустое имя переменной Naninovel на конфликт с уже зарегистрированными именами кампании.
        /// </summary>
        private static void CheckSceneVariableName(
            string configName,
            string fieldLabel,
            string variableName,
            Dictionary<string, string> seenNames,
            ValidationState state)
        {
            if (string.IsNullOrWhiteSpace(variableName))
                return;

            if (seenNames.TryGetValue(variableName, out var existingField))
                state.Problems.Add(
                    $"CampaignConfig '{configName}': имя переменной Naninovel '{variableName}' дублируется в полях {existingField} и {fieldLabel}.");
            else
                seenNames[variableName] = fieldLabel;
        }

        /// <summary>
        /// Проверяет ключи скинов одного типа гостя на пустоту, дубли и присутствие в каталоге.
        /// </summary>
        private static void ValidateGuestSkins(GuestAsset guest, ValidationState state)
        {
            var seenSkins = new HashSet<string>(StringComparer.Ordinal);
            var skins = guest.SkinIds;

            for (var index = 0; index < skins.Count; index++)
            {
                var skinId = skins[index];

                if (string.IsNullOrWhiteSpace(skinId))
                {
                    state.Problems.Add($"GuestAsset '{guest.name}': пустой SkinId в позиции {index}.");
                    continue;
                }

                if (!seenSkins.Add(skinId))
                    state.Problems.Add($"GuestAsset '{guest.name}': дубликат SkinId '{skinId}'.");

                state.IdCheck?.Check(IdFieldKind.GuestSkin, skinId, $"GuestAsset '{guest.name}'._skinIds[{index}]");
            }
        }

        /// <summary>
        /// Проверяет корневые правила кампании, список биомов, уникальность ключей и содержимое всех дней.
        /// </summary>
        private static void ValidateCampaignConfig(
            CampaignConfig campaignConfig,
            GuestCatalog guestCatalog,
            ValidationState state)
        {
            if (string.IsNullOrWhiteSpace(campaignConfig.RefuseVariableName))
                state.Problems.Add($"CampaignConfig '{campaignConfig.name}': не задано имя переменной отказа (RefuseVariableName).");

            if (campaignConfig.MoodMax < 1)
                state.Problems.Add($"CampaignConfig '{campaignConfig.name}': MoodMax должен быть не меньше 1.");

            if (campaignConfig.WrongChoiceMoodPenalty < 1)
                state.Problems.Add($"CampaignConfig '{campaignConfig.name}': WrongChoiceMoodPenalty должен быть не меньше 1.");

            if (float.IsNaN(campaignConfig.PriorityRewardMultiplier)
                || float.IsInfinity(campaignConfig.PriorityRewardMultiplier)
                || campaignConfig.PriorityRewardMultiplier < 1f)
                state.Problems.Add($"CampaignConfig '{campaignConfig.name}': PriorityRewardMultiplier должен быть не меньше 1.");

            if (float.IsNaN(campaignConfig.MinServiceTimeSeconds)
                || float.IsInfinity(campaignConfig.MinServiceTimeSeconds)
                || campaignConfig.MinServiceTimeSeconds < 1f)
                state.Problems.Add($"CampaignConfig '{campaignConfig.name}': MinServiceTimeSeconds должен быть конечным числом не меньше 1.");

            if (float.IsNaN(campaignConfig.MaxTimerTickDeltaSeconds)
                || float.IsInfinity(campaignConfig.MaxTimerTickDeltaSeconds)
                || campaignConfig.MaxTimerTickDeltaSeconds <= 0f)
                state.Problems.Add($"CampaignConfig '{campaignConfig.name}': MaxTimerTickDeltaSeconds должен быть конечным числом больше 0.");

            ValidateModifiers(
                campaignConfig.DefaultGreenFlagModifiers,
                $"CampaignConfig '{campaignConfig.name}'.DefaultGreenFlagModifiers",
                state);
            ValidateModifiers(
                campaignConfig.DefaultRedFlagModifiers,
                $"CampaignConfig '{campaignConfig.name}'.DefaultRedFlagModifiers",
                state);
            ValidateCampaignSceneVariableNames(campaignConfig, state);

            var biomes = campaignConfig.Biomes;

            if (biomes == null || biomes.Count == 0)
            {
                state.Problems.Add($"CampaignConfig '{campaignConfig.name}': список биомов кампании пуст.");
                return;
            }

            for (var index = 0; index < biomes.Count; index++)
            {
                var biome = biomes[index];

                if (biome == null)
                {
                    state.Problems.Add($"CampaignConfig '{campaignConfig.name}': биом {index} не задан.");
                    continue;
                }

                ValidateBiomeConfig(biome, campaignConfig, guestCatalog, state);
            }
        }

        /// <summary>
        /// Проверяет один биом: ключ биома, пул рядовых гостей и все рабочие дни биома.
        /// </summary>
        private static void ValidateBiomeConfig(
            BiomeConfig biome,
            CampaignConfig campaignConfig,
            GuestCatalog guestCatalog,
            ValidationState state)
        {
            if (string.IsNullOrWhiteSpace(biome.BiomeId))
            {
                state.Problems.Add($"BiomeConfig '{biome.name}': пустой BiomeId.");
            }
            else
            {
                if (!state.BiomeIds.Add(biome.BiomeId))
                    state.Problems.Add($"BiomeConfig '{biome.name}': дубликат BiomeId '{biome.BiomeId}' в кампании.");

                state.IdCheck?.Check(IdFieldKind.Biome, biome.BiomeId, $"BiomeConfig '{biome.name}'._biomeId");
            }

            if (float.IsNaN(biome.ServiceTimeSeconds)
                || float.IsInfinity(biome.ServiceTimeSeconds)
                || biome.ServiceTimeSeconds < 0f)
            {
                state.Problems.Add($"BiomeConfig '{biome.name}': ServiceTimeSeconds должен быть конечным числом не меньше 0.");
            }

            var days = biome.Days;
            var anyDayUsesRegular = false;

            if (days == null || days.Count == 0)
            {
                state.Problems.Add($"BiomeConfig '{biome.name}': список дней биома пуст.");
            }
            else
            {
                for (var index = 0; index < days.Count; index++)
                {
                    var day = days[index];

                    if (day == null)
                    {
                        state.Problems.Add($"BiomeConfig '{biome.name}': день {index} не задан.");
                        continue;
                    }

                    if (day.RegularMaxCount > 0)
                        anyDayUsesRegular = true;

                    ValidateDayConfig(day, campaignConfig, guestCatalog, state);
                }
            }

            ValidateBiomeRegularPool(biome, anyDayUsesRegular, campaignConfig, guestCatalog, state);
        }

        /// <summary>
        /// Проверяет пул рядовых типов гостей биома: только клиенты типа Regular, без пустых и дублей.
        /// </summary>
        private static void ValidateBiomeRegularPool(
            BiomeConfig biome,
            bool anyDayUsesRegular,
            CampaignConfig campaignConfig,
            GuestCatalog guestCatalog,
            ValidationState state)
        {
            var regularIds = biome.RegularGuestIds;
            var seenInBiome = new HashSet<string>(StringComparer.Ordinal);
            var validRegularCount = 0;

            for (var index = 0; index < regularIds.Count; index++)
            {
                var guestId = regularIds[index];

                if (string.IsNullOrWhiteSpace(guestId))
                {
                    state.Problems.Add($"BiomeConfig '{biome.name}': пустой ключ в RegularGuestIds[{index}].");
                    continue;
                }

                if (!seenInBiome.Add(guestId))
                    state.Problems.Add($"BiomeConfig '{biome.name}': дубликат рядового гостя '{guestId}' в RegularGuestIds.");

                state.IdCheck?.Check(IdFieldKind.Guest, guestId, $"BiomeConfig '{biome.name}'._regularGuestIds[{index}]");

                var guest = guestCatalog != null ? guestCatalog.FindById(guestId) : null;

                if (guest == null)
                {
                    if (guestCatalog != null)
                        state.Problems.Add($"BiomeConfig '{biome.name}': рядовой гость '{guestId}' не найден в GuestCatalog.");

                    continue;
                }

                if (guest.ClientType != GuestClientType.Regular)
                {
                    state.Problems.Add(
                        $"BiomeConfig '{biome.name}': гость '{guestId}' имеет тип {guest.ClientType}, но в RegularGuestIds допускаются только Regular.");
                    continue;
                }

                validRegularCount++;

                if (state.ValidatedGuests.Add(guest))
                {
                    RegisterParticipatingGuest(guest, state);
                    ValidateGuestAllowedOrdersOnce(guest, campaignConfig, state);
                }
            }

            if (anyDayUsesRegular && guestCatalog != null && validRegularCount == 0)
                state.Problems.Add(
                    $"BiomeConfig '{biome.name}': пул RegularGuestIds пуст, хотя в днях биома заданы рядовые гости.");
        }

        /// <summary>
        /// Проверяет один рабочий день: ключ дня, диапазон рядовых, возможность нуля гостей и фиксированные визиты.
        /// </summary>
        private static void ValidateDayConfig(
            ShopDayConfig dayConfig,
            CampaignConfig campaignConfig,
            GuestCatalog guestCatalog,
            ValidationState state)
        {
            if (string.IsNullOrWhiteSpace(dayConfig.DayId))
            {
                state.Problems.Add($"ShopDayConfig '{dayConfig.name}': пустой DayId.");
            }
            else
            {
                if (!state.SeenDayIds.Add(dayConfig.DayId))
                    state.Problems.Add($"ShopDayConfig '{dayConfig.name}': дубликат DayId '{dayConfig.DayId}' в кампании.");

                state.IdCheck?.Check(IdFieldKind.Day, dayConfig.DayId, $"ShopDayConfig '{dayConfig.name}'._dayId");
            }

            if (dayConfig.RegularMinCount < 0)
                state.Problems.Add($"ShopDayConfig '{dayConfig.name}': RegularMinCount не может быть отрицательным.");

            if (dayConfig.RegularMaxCount < dayConfig.RegularMinCount)
                state.Problems.Add(
                    $"ShopDayConfig '{dayConfig.name}': RegularMaxCount ({dayConfig.RegularMaxCount}) меньше RegularMinCount ({dayConfig.RegularMinCount}).");

            var fixedVisits = dayConfig.FixedVisits;

            if (dayConfig.RegularMinCount == 0 && (fixedVisits == null || fixedVisits.Count == 0))
                state.Problems.Add(
                    $"ShopDayConfig '{dayConfig.name}': возможен день с 0 гостей (RegularMinCount == 0 и FixedVisits пуст).");

            if (fixedVisits == null)
                return;

            for (var index = 0; index < fixedVisits.Count; index++)
                ValidateFixedVisitSlot(dayConfig, fixedVisits[index], index, campaignConfig, guestCatalog, state);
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
            ValidationState state)
        {
            var context = $"ShopDayConfig '{dayConfig.name}'._fixedVisits[{index}]";

            if (slot == null)
            {
                state.Problems.Add($"{context}: слот не задан.");
                return;
            }

            if (slot.Placement == VisitQueuePlacement.AtIndex && slot.PlacementIndex < 1)
                state.Problems.Add($"{context}: PlacementIndex должен быть не меньше 1.");

            ValidateModifiers(slot.VisitModifiers, $"{context}.VisitModifiers", state);

            if (string.IsNullOrWhiteSpace(slot.GuestId))
            {
                state.Problems.Add($"{context}: пустой GuestId.");
                return;
            }

            state.IdCheck?.Check(IdFieldKind.Guest, slot.GuestId, $"{context}._guestId");

            var guest = guestCatalog != null ? guestCatalog.FindById(slot.GuestId) : null;

            if (guest == null)
            {
                if (guestCatalog != null)
                    state.Problems.Add($"{context}: гость '{slot.GuestId}' не найден в GuestCatalog.");

                return;
            }

            if (guest.ClientType == GuestClientType.Regular)
            {
                state.Problems.Add(
                    $"{context}: рядовой гость '{slot.GuestId}' не допускается в FixedVisits (рядовые настраиваются пулом биома).");
                return;
            }

            if (state.ValidatedGuests.Add(guest))
                RegisterParticipatingGuest(guest, state);

            if (guest.ClientType == GuestClientType.Scripted)
                ValidateScriptedSlotFields(slot, guest, context, state);
            else if (!string.IsNullOrWhiteSpace(slot.FixedSkinId))
                ValidateFixedSkin(slot.FixedSkinId, guest, context, state);

            if (slot.FixedOrder != null)
            {
                ValidateOrderOnce(slot.FixedOrder, state);
                ValidateLeaveSourceOnce(slot.FixedOrder, guest, campaignConfig, state);
            }
            else if (guest.ClientType == GuestClientType.Story)
            {
                ValidateGuestAllowedOrdersOnce(guest, campaignConfig, state);
            }
        }

        /// <summary>
        /// Проверяет обязательные поля заскриптованного визита: уникальный ключ, заказ, скин и параметры переноса.
        /// </summary>
        private static void ValidateScriptedSlotFields(
            FixedVisitSlot slot,
            GuestAsset guest,
            string context,
            ValidationState state)
        {
            if (string.IsNullOrWhiteSpace(slot.ScriptedVisitId))
            {
                state.Problems.Add($"{context}: для заскриптованного визита не задан ScriptedVisitId.");
            }
            else
            {
                if (!state.SeenScriptedIds.Add(slot.ScriptedVisitId))
                    state.Problems.Add($"{context}: дубликат ScriptedVisitId '{slot.ScriptedVisitId}' в кампании.");

                state.IdCheck?.Check(IdFieldKind.ScriptedVisit, slot.ScriptedVisitId, $"{context}._scriptedVisitId");
            }

            if (slot.FixedOrder == null)
                state.Problems.Add($"{context}: для заскриптованного визита обязателен FixedOrder.");

            if (string.IsNullOrWhiteSpace(slot.FixedSkinId))
                state.Problems.Add($"{context}: для заскриптованного визита обязателен FixedSkinId.");
            else
                ValidateFixedSkin(slot.FixedSkinId, guest, context, state);

            if (slot.MaxRetries < 0)
                state.Problems.Add($"{context}: MaxRetries не может быть отрицательным.");

            if (slot.RetryWindowDays < 0)
                state.Problems.Add($"{context}: RetryWindowDays не может быть отрицательным.");
        }

        /// <summary>
        /// Проверяет фиксированный скин в каталоге ключей и списке скинов указанного гостя.
        /// </summary>
        private static void ValidateFixedSkin(
            string fixedSkinId,
            GuestAsset guest,
            string context,
            ValidationState state)
        {
            state.IdCheck?.Check(IdFieldKind.GuestSkin, fixedSkinId, $"{context}._fixedSkinId");

            for (var index = 0; index < guest.SkinIds.Count; index++)
                if (string.Equals(guest.SkinIds[index], fixedSkinId, StringComparison.Ordinal))
                    return;

            state.Problems.Add($"{context}: скин '{fixedSkinId}' не входит в SkinIds гостя '{guest.Id}'.");
        }

        /// <summary>
        /// Проверяет, что у участвующего гостя есть хотя бы один скин, и регистрирует его скины для сверки вида.
        /// </summary>
        private static void RegisterParticipatingGuest(GuestAsset guest, ValidationState state)
        {
            if (guest.SkinIds.Count == 0)
                state.Problems.Add($"GuestAsset '{guest.name}': список SkinIds пуст.");

            if (string.IsNullOrWhiteSpace(guest.Id))
                return;

            if (!state.GuestSkins.TryGetValue(guest.Id, out var skins))
            {
                skins = new HashSet<string>(StringComparer.Ordinal);
                state.GuestSkins[guest.Id] = skins;
            }

            for (var index = 0; index < guest.SkinIds.Count; index++)
                if (!string.IsNullOrWhiteSpace(guest.SkinIds[index]))
                    skins.Add(guest.SkinIds[index]);
        }

        /// <summary>
        /// Проверяет допустимые заказы гостя не более одного раза за проход валидации.
        /// </summary>
        private static void ValidateGuestAllowedOrdersOnce(
            GuestAsset guest,
            CampaignConfig campaignConfig,
            ValidationState state)
        {
            if (!state.ValidatedGuestOrders.Add(guest))
                return;

            ValidateGuestAllowedOrders(guest, campaignConfig, state);
        }

        /// <summary>
        /// Проверяет пул допустимых заказов гостя при использовании случайного выбора заказа.
        /// </summary>
        private static void ValidateGuestAllowedOrders(
            GuestAsset guest,
            CampaignConfig campaignConfig,
            ValidationState state)
        {
            var allowed = guest.AllowedOrders;

            if (allowed.Count == 0)
            {
                state.Problems.Add($"GuestAsset '{guest.name}': список AllowedOrders пуст при отсутствии FixedOrder.");
                return;
            }

            var seenOrderIds = new HashSet<string>(StringComparer.Ordinal);

            for (var index = 0; index < allowed.Count; index++)
            {
                var order = allowed[index];

                if (order == null)
                {
                    state.Problems.Add($"GuestAsset '{guest.name}': пустая ссылка в AllowedOrders[{index}].");
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(order.Id) && !seenOrderIds.Add(order.Id))
                    state.Problems.Add($"GuestAsset '{guest.name}': дубликат заказа '{order.Id}' в AllowedOrders.");

                ValidateOrderOnce(order, state);
                ValidateLeaveSourceOnce(order, guest, campaignConfig, state);
            }
        }

        /// <summary>
        /// Проверяет структуру одного заказа (один раз за проход валидации) и уникальность его ID в кампании.
        /// </summary>
        private static void ValidateOrderOnce(OrderAsset order, ValidationState state)
        {
            if (!state.ValidatedOrders.Add(order))
                return;

            if (string.IsNullOrWhiteSpace(order.Id))
            {
                state.Problems.Add($"OrderAsset '{order.name}': пустой идентификатор заказа.");
            }
            else
            {
                if (state.SeenOrderById.TryGetValue(order.Id, out var existingOrder) && existingOrder != order)
                    state.Problems.Add(
                        $"OrderAsset '{order.name}': дубликат идентификатора заказа '{order.Id}' в кампании (уже используется в '{existingOrder.name}').");
                else
                    state.SeenOrderById[order.Id] = order;

                state.IdCheck?.Check(IdFieldKind.Order, order.Id, $"OrderAsset '{order.name}'._id");
            }

            var hypotheses = order.Hypotheses;

            if (hypotheses.Count < MinHypotheses || hypotheses.Count > MaxHypotheses)
                state.Problems.Add(
                    $"OrderAsset '{order.name}': число гипотез должно быть от {MinHypotheses} до {MaxHypotheses} (сейчас {hypotheses.Count}).");

            var hasValidHypothesis = false;
            var defaultListValidated = false;

            for (var index = 0; index < hypotheses.Count; index++)
            {
                var hypothesis = hypotheses[index];

                if (hypothesis == null)
                {
                    state.Problems.Add($"OrderAsset '{order.name}': гипотеза {index} не задана.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(hypothesis.TextKey))
                    state.Problems.Add($"OrderAsset '{order.name}': у гипотезы {index} пустой TextKey.");

                if (hypothesis.Role == DeductionOptionRole.Wrong)
                    continue;

                hasValidHypothesis = true;
                var usesOwnProducts = hypothesis.Products != null && hypothesis.Products.Count > 0;

                if (usesOwnProducts)
                {
                    ValidateProductList(hypothesis.Products, $"OrderAsset '{order.name}', гипотеза {index}", state);
                }
                else if (!defaultListValidated)
                {
                    defaultListValidated = true;
                    ValidateProductList(order.DefaultProducts, $"OrderAsset '{order.name}', общий список товаров", state);
                }
            }

            if (hypotheses.Count > 0 && !hasValidHypothesis)
                state.Problems.Add($"OrderAsset '{order.name}': нет ни одной допустимой или приоритетной гипотезы.");

            ValidateModifiers(order.VisitModifiers, $"OrderAsset '{order.name}'.VisitModifiers", state);
            ValidateAppearancePreferences(
                order.AppearancePreferences,
                $"OrderAsset '{order.name}'.AppearancePreferences",
                state);
        }

        /// <summary>
        /// Проверяет список модификаторов конфига на пустые записи, корректные перечисления, конечные числа
        /// и запрет операции Percent для цели FreeIngredientChance.
        /// </summary>
        private static void ValidateModifiers(
            IReadOnlyList<ModifierEntry> modifiers,
            string context,
            ValidationState state)
        {
            if (modifiers == null || modifiers.Count == 0)
                return;

            for (var index = 0; index < modifiers.Count; index++)
            {
                var entry = modifiers[index];
                var entryContext = $"{context}[{index}]";

                if (entry == null)
                {
                    state.Problems.Add($"{entryContext}: запись модификатора не задана.");
                    continue;
                }

                if (!Enum.IsDefined(typeof(ModifierTarget), entry.Target))
                    state.Problems.Add($"{entryContext}: недопустимая цель модификатора ({entry.Target}).");

                if (!Enum.IsDefined(typeof(ModifierOperation), entry.Operation))
                    state.Problems.Add($"{entryContext}: недопустимая операция модификатора ({entry.Operation}).");

                if (float.IsNaN(entry.Value) || float.IsInfinity(entry.Value))
                    state.Problems.Add($"{entryContext}: значение модификатора должно быть конечным числом.");

                if (entry.Target == ModifierTarget.FreeIngredientChance && entry.Operation == ModifierOperation.Percent)
                    state.Problems.Add(
                        $"{entryContext}: для цели FreeIngredientChance запрещена операция Percent (задавайте шанс экономии плоскими процентными пунктами Flat).");
            }
        }

        /// <summary>
        /// Проверяет список вариантов товаров (от 1 до 6, уникальность пар (ProductId, VariantId), минимум один верный товар)
        /// и валидирует участвующие товары, их рецепты и варианты.
        /// </summary>
        private static void ValidateProductList(
            IReadOnlyList<OrderProductOption> options,
            string context,
            ValidationState state)
        {
            if (options == null || options.Count < MinProducts || options.Count > MaxProducts)
            {
                var count = options != null ? options.Count : 0;
                state.Problems.Add($"{context}: число товаров должно быть от {MinProducts} до {MaxProducts} (сейчас {count}).");

                if (options == null || options.Count == 0)
                    return;
            }

            var hasValidProduct = false;
            var seenOptionKeys = new HashSet<(string, string)>();

            for (var index = 0; index < options.Count; index++)
            {
                var option = options[index];

                if (option == null)
                {
                    state.Problems.Add($"{context}: вариант товара {index} не задан.");
                    continue;
                }

                if (option.Role != DeductionOptionRole.Wrong)
                    hasValidProduct = true;

                var product = option.Product;

                if (product == null)
                {
                    state.Problems.Add($"{context}: в варианте {index} не задан ProductAsset.");
                    continue;
                }

                ValidateProductAssetOnce(product, state);

                var variantId = option.VariantId;
                var normalizedVariantId = string.IsNullOrWhiteSpace(variantId) ? string.Empty : variantId.Trim();

                if (!string.IsNullOrEmpty(variantId) && string.IsNullOrWhiteSpace(variantId))
                {
                    state.Problems.Add($"{context}: в варианте {index} указан пробельный VariantId.");
                }
                else if (normalizedVariantId.Length > 0)
                {
                    if (!string.Equals(variantId, normalizedVariantId, StringComparison.Ordinal))
                        state.Problems.Add(
                            $"{context}: в варианте {index} указан VariantId '{variantId}' с лишними пробелами по краям.");

                    state.IdCheck?.Check(IdFieldKind.ProductVariant, normalizedVariantId, $"{context}[{index}]._variantId");
                    state.VariantIds.Add(normalizedVariantId);

                    if (product.FindVariant(normalizedVariantId) == null)
                        state.Problems.Add(
                            $"{context}: вариант '{normalizedVariantId}' не найден в списке Variants товара '{product.name}'.");
                }

                if (!string.IsNullOrWhiteSpace(product.Id))
                {
                    var pairKey = (product.Id, normalizedVariantId);

                    if (!seenOptionKeys.Add(pairKey))
                    {
                        var label = string.IsNullOrEmpty(normalizedVariantId)
                            ? $"'{product.Id}'"
                            : $"('{product.Id}', '{normalizedVariantId}')";
                        state.Problems.Add($"{context}: дубликат товара {label} в одном списке выбора.");
                    }
                }
            }

            if (!hasValidProduct)
                state.Problems.Add($"{context}: нет ни одного допустимого или приоритетного товара.");
        }

        /// <summary>
        /// Проверяет ассет товара один раз за проход валидации: уникальный ID, базовый рецепт и все варианты.
        /// </summary>
        private static void ValidateProductAssetOnce(ProductAsset product, ValidationState state)
        {
            if (!state.ValidatedProducts.Add(product))
                return;

            if (string.IsNullOrWhiteSpace(product.Id))
            {
                state.Problems.Add($"ProductAsset '{product.name}': пустой идентификатор товара.");
            }
            else
            {
                if (state.SeenProductById.TryGetValue(product.Id, out var existingProduct) && existingProduct != product)
                {
                    state.Problems.Add(
                        $"ProductAsset '{product.name}': дубликат идентификатора товара '{product.Id}' в кампании (уже используется в '{existingProduct.name}').");
                }
                else
                {
                    state.SeenProductById[product.Id] = product;
                }

                state.IdCheck?.Check(IdFieldKind.Product, product.Id, $"ProductAsset '{product.name}'._id");
                state.ProductIds.Add(product.Id);
            }

            var baseAmounts = ValidateRecipeList(
                product.BaseRecipe,
                $"ProductAsset '{product.name}'.BaseRecipe",
                state);

            ValidateProductVariants(product, baseAmounts, state);
        }

        /// <summary>
        /// Проверяет список строк рецепта на пустые ключи, дубликаты и положительное количество ингредиентов.
        /// Возвращает словарь сумм по ключам для проверки переполнения при сложении с вариантами.
        /// </summary>
        private static Dictionary<string, int> ValidateRecipeList(
            IReadOnlyList<RecipeIngredient> recipe,
            string context,
            ValidationState state)
        {
            var amounts = new Dictionary<string, int>(StringComparer.Ordinal);

            if (recipe == null)
                return amounts;

            for (var index = 0; index < recipe.Count; index++)
            {
                var item = recipe[index];
                var itemContext = $"{context}[{index}]";

                if (item == null)
                {
                    state.Problems.Add($"{itemContext}: строка рецепта не задана.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(item.IngredientId))
                {
                    state.Problems.Add($"{itemContext}: пустой IngredientId.");
                    continue;
                }

                if (item.Amount < 1)
                    state.Problems.Add($"{itemContext}: количество '{item.IngredientId}' должно быть не меньше 1 (сейчас {item.Amount}).");

                if (!amounts.TryAdd(item.IngredientId, item.Amount))
                    state.Problems.Add($"{itemContext}: дубликат ингредиента '{item.IngredientId}' в одном рецепте.");

                state.IdCheck?.Check(IdFieldKind.Ingredient, item.IngredientId, $"{itemContext}._ingredientId");
                state.IngredientIds.Add(item.IngredientId);
            }

            return amounts;
        }

        /// <summary>
        /// Проверяет все визуальные варианты товара: уникальность ключей, корректность режима рецепта и переполнение сумм.
        /// </summary>
        private static void ValidateProductVariants(
            ProductAsset product,
            Dictionary<string, int> baseAmounts,
            ValidationState state)
        {
            var variants = product.Variants;

            if (variants == null)
                return;

            var seenLocalVariants = new HashSet<string>(StringComparer.Ordinal);

            for (var index = 0; index < variants.Count; index++)
            {
                var variant = variants[index];
                var context = $"ProductAsset '{product.name}'.Variants[{index}]";

                if (variant == null)
                {
                    state.Problems.Add($"{context}: вариант не задан.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(variant.VariantId))
                {
                    state.Problems.Add($"{context}: пустой VariantId.");
                }
                else
                {
                    if (!seenLocalVariants.Add(variant.VariantId))
                        state.Problems.Add($"{context}: дубликат VariantId '{variant.VariantId}' внутри товара '{product.name}'.");
                    else if (state.SeenVariantOwner.TryGetValue(variant.VariantId, out var owner) && owner != product)
                        state.Problems.Add(
                            $"{context}: дубликат VariantId '{variant.VariantId}' в кампании (уже используется в '{owner.name}').");
                    else
                        state.SeenVariantOwner[variant.VariantId] = product;

                    state.IdCheck?.Check(IdFieldKind.ProductVariant, variant.VariantId, $"{context}._variantId");
                    state.VariantIds.Add(variant.VariantId);
                }

                if (variant.RecipeMode == ProductVariantRecipeMode.UseBase
                    && variant.RecipeIngredients != null
                    && variant.RecipeIngredients.Count > 0)
                {
                    state.Problems.Add(
                        $"{context} ('{variant.VariantId}'): при режиме UseBase список RecipeIngredients должен быть пуст.");
                }

                var variantAmounts = ValidateRecipeList(
                    variant.RecipeIngredients,
                    $"{context} ('{variant.VariantId}').RecipeIngredients",
                    state);

                if (variant.RecipeMode == ProductVariantRecipeMode.AddToBase)
                {
                    foreach (var pair in variantAmounts)
                    {
                        if (baseAmounts.TryGetValue(pair.Key, out var baseAmount)
                            && (long)baseAmount + pair.Value > int.MaxValue)
                        {
                            state.Problems.Add(
                                $"{context} ('{variant.VariantId}'): суммарное количество ингредиента '{pair.Key}' в режиме AddToBase переполняет int.MaxValue.");
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Проверяет, что для пары (заказ, гость) задан хотя бы один источник сцены или реплики ухода.
        /// </summary>
        private static void ValidateLeaveSourceOnce(
            OrderAsset order,
            GuestAsset guest,
            CampaignConfig campaignConfig,
            ValidationState state)
        {
            var pairKey = (order, guest);

            if (!state.ValidatedLeavePairs.Add(pairKey))
                return;

            if (HasAnyNonEmpty(order.LeaveScenes)
                || HasAnyNonEmpty(guest.DefaultLeaveScenes)
                || HasAnyNonEmpty(campaignConfig.FallbackLeaveScenes)
                || HasAnyNonEmpty(guest.DefaultLeaveTextKeys)
                || HasAnyNonEmpty(campaignConfig.FallbackLeaveTextKeys))
                return;

            state.Problems.Add(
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

        /// <summary>
        /// Накопитель промежуточных множеств и списка проблем одного прохода валидации кампании.
        /// </summary>
        private sealed class ValidationState
        {
            /// <summary>
            /// Найденные ошибки настройки контента.
            /// </summary>
            public readonly List<string> Problems = new List<string>();

            /// <summary>
            /// Задействованные идентификаторы биомов.
            /// </summary>
            public readonly HashSet<string> BiomeIds = new HashSet<string>(StringComparer.Ordinal);

            /// <summary>
            /// Задействованные типы гостей и их ключи скинов.
            /// </summary>
            public readonly Dictionary<string, HashSet<string>> GuestSkins =
                new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

            /// <summary>
            /// Задействованные идентификаторы базовых товаров.
            /// </summary>
            public readonly HashSet<string> ProductIds = new HashSet<string>(StringComparer.Ordinal);

            /// <summary>
            /// Задействованные идентификаторы визуальных вариантов товаров.
            /// </summary>
            public readonly HashSet<string> VariantIds = new HashSet<string>(StringComparer.Ordinal);

            /// <summary>
            /// Задействованные в рецептах идентификаторы ингредиентов.
            /// </summary>
            public readonly HashSet<string> IngredientIds = new HashSet<string>(StringComparer.Ordinal);

            /// <summary>
            /// Задействованные в предпочтениях идентификаторы скинов Хорни.
            /// </summary>
            public readonly HashSet<string> HorneySkinIds = new HashSet<string>(StringComparer.Ordinal);

            /// <summary>
            /// Задействованные в предпочтениях идентификаторы аутфитов Хорни.
            /// </summary>
            public readonly HashSet<string> HorneyOutfitIds = new HashSet<string>(StringComparer.Ordinal);

            /// <summary>
            /// Проверенные ключи дней для контроля дубликатов.
            /// </summary>
            public readonly HashSet<string> SeenDayIds = new HashSet<string>(StringComparer.Ordinal);

            /// <summary>
            /// Проверенные ключи заскриптованных визитов для контроля дубликатов.
            /// </summary>
            public readonly HashSet<string> SeenScriptedIds = new HashSet<string>(StringComparer.Ordinal);

            /// <summary>
            /// Заказы по идентификатору для контроля глобальной уникальности.
            /// </summary>
            public readonly Dictionary<string, OrderAsset> SeenOrderById =
                new Dictionary<string, OrderAsset>(StringComparer.Ordinal);

            /// <summary>
            /// Товары по идентификатору для контроля глобальной уникальности.
            /// </summary>
            public readonly Dictionary<string, ProductAsset> SeenProductById =
                new Dictionary<string, ProductAsset>(StringComparer.Ordinal);

            /// <summary>
            /// Владельцы вариантов товаров по идентификатору для контроля глобальной уникальности вариантов.
            /// </summary>
            public readonly Dictionary<string, ProductAsset> SeenVariantOwner =
                new Dictionary<string, ProductAsset>(StringComparer.Ordinal);

            /// <summary>
            /// Гости, для которых уже проверен список допустимых заказов.
            /// </summary>
            public readonly HashSet<GuestAsset> ValidatedGuestOrders = new HashSet<GuestAsset>();

            /// <summary>
            /// Проверенные ассеты гостей.
            /// </summary>
            public readonly HashSet<GuestAsset> ValidatedGuests = new HashSet<GuestAsset>();

            /// <summary>
            /// Проверенные ассеты заказов.
            /// </summary>
            public readonly HashSet<OrderAsset> ValidatedOrders = new HashSet<OrderAsset>();

            /// <summary>
            /// Проверенные ассеты товаров.
            /// </summary>
            public readonly HashSet<ProductAsset> ValidatedProducts = new HashSet<ProductAsset>();

            /// <summary>
            /// Проверенные пары (заказ, гость) на наличие источника ухода.
            /// </summary>
            public readonly HashSet<(OrderAsset, GuestAsset)> ValidatedLeavePairs = new HashSet<(OrderAsset, GuestAsset)>();

            /// <summary>
            /// Проверка ключей по справочнику идентификаторов (может быть пустой, если каталог не задан).
            /// </summary>
            public IdCheck IdCheck;
        }
    }
}
