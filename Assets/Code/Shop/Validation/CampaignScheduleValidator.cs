using System;
using System.Collections.Generic;
using Game.Ids;
using Game.Modifiers;

namespace Game.Shop
{
    /// <summary>Проверяет кампанию, биомы и расписание дней.</summary>
    internal static class CampaignScheduleValidator
    {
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
        /// Проверяет корневые правила кампании, список биомов, уникальность ключей и содержимое всех дней.
        /// </summary>
        internal static void ValidateCampaignConfig(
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

            VisitModifierValidator.ValidateModifiers(
                campaignConfig.DefaultGreenFlagModifiers,
                $"CampaignConfig '{campaignConfig.name}'.DefaultGreenFlagModifiers",
                state);
            VisitModifierValidator.ValidateModifiers(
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
                    GuestContentValidator.RegisterParticipatingGuest(guest, state);
                    GuestContentValidator.ValidateGuestAllowedOrdersOnce(guest, campaignConfig, state);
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
                GuestContentValidator.ValidateFixedVisitSlot(dayConfig, fixedVisits[index], index, campaignConfig, guestCatalog, state);
        }
    }
}
