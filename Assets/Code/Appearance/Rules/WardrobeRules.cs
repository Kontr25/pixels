using System;
using UnityEngine;

namespace Game.Appearance
{
    /// <summary>
    /// Чистые правила гардероба Хорни: оценка доступности и статуса скинов, аутфитов и базового вида,
    /// проверка возможности покупки и переодевания с памятью последнего аутфита и безопасная нормализация
    /// состояния гардероба относительно актуального каталога.
    /// </summary>
    public static class WardrobeRules
    {
        /// <summary>
        /// Вычисляет состояние, платёжеспособность и цену одного скина Хорни в текущей точке кампании.
        /// </summary>
        public static WardrobeItemStatus EvaluateSkin(
            HorneySkinDefinition skin,
            WardrobeSection section,
            int currentBiomeIndex,
            int currentDayIndex,
            int playerCoins,
            int playerLust)
        {
            if (skin == null || string.IsNullOrWhiteSpace(skin.Id) || section == null)
                return new WardrobeItemStatus(WardrobeItemState.Locked, false, 0, 0);

            if (string.Equals(section.EquippedSkinId, skin.Id, StringComparison.Ordinal))
                return new WardrobeItemStatus(WardrobeItemState.Equipped, false, skin.CoinsCost, skin.LustCost);

            if (section.HasOwnedSkin(skin.Id))
                return new WardrobeItemStatus(WardrobeItemState.Owned, false, skin.CoinsCost, skin.LustCost);

            if (skin.CoinsCost < 0 || skin.LustCost < 0)
                return new WardrobeItemStatus(WardrobeItemState.Locked, false, 0, 0);

            var availabilitySatisfied = IsAvailabilitySatisfied(
                skin.AvailabilityMode,
                skin.UnlockBiomeNumber,
                skin.UnlockDayNumber,
                currentBiomeIndex,
                currentDayIndex,
                section.IsSkinStoryUnlocked(skin.Id));

            var requiredSatisfied = string.IsNullOrEmpty(skin.RequiredSkinId)
                || section.HasOwnedSkin(skin.RequiredSkinId);

            if (!availabilitySatisfied || !requiredSatisfied)
                return new WardrobeItemStatus(WardrobeItemState.Locked, false, skin.CoinsCost, skin.LustCost);

            var canAfford = playerCoins >= skin.CoinsCost && playerLust >= skin.LustCost;
            return new WardrobeItemStatus(WardrobeItemState.Available, canAfford, skin.CoinsCost, skin.LustCost);
        }

        /// <summary>
        /// Вычисляет состояние, платёжеспособность и цену одного аутфита Хорни в текущей точке кампании.
        /// </summary>
        public static WardrobeItemStatus EvaluateOutfit(
            HorneySkinDefinition parentSkin,
            HorneyOutfitDefinition outfit,
            WardrobeSection section,
            int currentBiomeIndex,
            int currentDayIndex,
            int playerCoins,
            int playerLust)
        {
            if (parentSkin == null
                || outfit == null
                || string.IsNullOrWhiteSpace(parentSkin.Id)
                || string.IsNullOrWhiteSpace(outfit.Id)
                || section == null)
            {
                return new WardrobeItemStatus(WardrobeItemState.Locked, false, 0, 0);
            }

            if (string.Equals(section.EquippedSkinId, parentSkin.Id, StringComparison.Ordinal)
                && string.Equals(section.EquippedOutfitId, outfit.Id, StringComparison.Ordinal))
            {
                return new WardrobeItemStatus(WardrobeItemState.Equipped, false, outfit.CoinsCost, outfit.LustCost);
            }

            if (section.HasOwnedOutfit(outfit.Id))
            {
                var ownedState = section.HasOwnedSkin(parentSkin.Id)
                    ? WardrobeItemState.Owned
                    : WardrobeItemState.Locked;
                return new WardrobeItemStatus(ownedState, false, outfit.CoinsCost, outfit.LustCost);
            }

            if (outfit.CoinsCost < 0 || outfit.LustCost < 0)
                return new WardrobeItemStatus(WardrobeItemState.Locked, false, 0, 0);

            if (!section.HasOwnedSkin(parentSkin.Id))
                return new WardrobeItemStatus(WardrobeItemState.Locked, false, outfit.CoinsCost, outfit.LustCost);

            var availabilitySatisfied = IsAvailabilitySatisfied(
                outfit.AvailabilityMode,
                outfit.UnlockBiomeNumber,
                outfit.UnlockDayNumber,
                currentBiomeIndex,
                currentDayIndex,
                section.IsOutfitStoryUnlocked(outfit.Id));

            if (!availabilitySatisfied)
                return new WardrobeItemStatus(WardrobeItemState.Locked, false, outfit.CoinsCost, outfit.LustCost);

            var canAfford = playerCoins >= outfit.CoinsCost && playerLust >= outfit.LustCost;
            return new WardrobeItemStatus(WardrobeItemState.Available, canAfford, outfit.CoinsCost, outfit.LustCost);
        }

        /// <summary>
        /// Вычисляет состояние карточки «Базовый вид» для указанного скина Хорни.
        /// </summary>
        public static WardrobeItemState EvaluateBaseLook(HorneySkinDefinition skin, WardrobeSection section)
        {
            if (skin == null || string.IsNullOrWhiteSpace(skin.Id) || section == null)
                return WardrobeItemState.Locked;

            if (!section.HasOwnedSkin(skin.Id))
                return WardrobeItemState.Locked;

            if (string.Equals(section.EquippedSkinId, skin.Id, StringComparison.Ordinal)
                && string.IsNullOrEmpty(section.EquippedOutfitId))
            {
                return WardrobeItemState.Equipped;
            }

            return WardrobeItemState.Owned;
        }

        /// <summary>
        /// Проверяет, может ли игрок купить или получить указанный скин Хорни прямо сейчас.
        /// </summary>
        public static bool CanPurchaseSkin(
            HorneyAppearanceCatalog catalog,
            string skinId,
            WardrobeSection section,
            int currentBiomeIndex,
            int currentDayIndex,
            int playerCoins,
            int playerLust,
            out HorneySkinDefinition skin)
        {
            skin = null;

            if (catalog == null || !catalog.TryGetSkin(skinId, out skin))
                return false;

            var status = EvaluateSkin(skin, section, currentBiomeIndex, currentDayIndex, playerCoins, playerLust);
            return status.State == WardrobeItemState.Available && status.CanAfford;
        }

        /// <summary>
        /// Проверяет, может ли игрок купить или получить указанный аутфит Хорни прямо сейчас.
        /// </summary>
        public static bool CanPurchaseOutfit(
            HorneyAppearanceCatalog catalog,
            string outfitId,
            WardrobeSection section,
            int currentBiomeIndex,
            int currentDayIndex,
            int playerCoins,
            int playerLust,
            out HorneySkinDefinition parentSkin,
            out HorneyOutfitDefinition outfit)
        {
            parentSkin = null;
            outfit = null;

            if (catalog == null || !catalog.TryGetOutfit(outfitId, out parentSkin, out outfit))
                return false;

            var status = EvaluateOutfit(
                parentSkin,
                outfit,
                section,
                currentBiomeIndex,
                currentDayIndex,
                playerCoins,
                playerLust);
            return status.State == WardrobeItemState.Available && status.CanAfford;
        }

        /// <summary>
        /// Проверяет возможность надеть скин и определяет целевой аутфит по памяти последнего выбора
        /// (или пустую строку для базового вида, если сохранённый аутфит отсутствует или невалиден).
        /// </summary>
        public static bool TryResolveEquipSkin(
            HorneyAppearanceCatalog catalog,
            string skinId,
            WardrobeSection section,
            out string resolvedOutfitId)
        {
            resolvedOutfitId = string.Empty;

            if (catalog == null
                || section == null
                || !catalog.TryGetSkin(skinId, out var skin)
                || !section.HasOwnedSkin(skin.Id))
            {
                return false;
            }

            var remembered = section.GetLastOutfitForSkin(skin.Id);

            if (!string.IsNullOrEmpty(remembered)
                && skin.TryGetOutfit(remembered, out _)
                && section.HasOwnedOutfit(remembered))
            {
                resolvedOutfitId = remembered;
            }

            return true;
        }

        /// <summary>
        /// Проверяет, допустимо ли надеть указанную пару «скин + аутфит» (пустой аутфит означает базовый вид скина).
        /// </summary>
        public static bool CanEquipOutfit(
            HorneyAppearanceCatalog catalog,
            string skinId,
            string outfitId,
            WardrobeSection section)
        {
            if (catalog == null
                || section == null
                || !catalog.TryGetSkin(skinId, out var skin)
                || !section.HasOwnedSkin(skin.Id))
            {
                return false;
            }

            if (string.IsNullOrEmpty(outfitId))
                return true;

            return skin.TryGetOutfit(outfitId, out _) && section.HasOwnedOutfit(outfitId);
        }

        /// <summary>
        /// Нормализует надетый облик и обязательный стартовый скин относительно актуального каталога
        /// без удаления неизвестных ключей из <see cref="WardrobeSection.OwnedSkinIds"/>,
        /// <see cref="WardrobeSection.OwnedOutfitIds"/> и списков сюжетных открытий (Inv-1, Inv-8).
        /// Возвращает истину, если состояние секции было изменено.
        /// </summary>
        public static bool NormalizeToCatalog(HorneyAppearanceCatalog catalog, WardrobeSection section)
        {
            if (catalog == null || section == null)
                return false;

            var changed = false;
            var startingSkinId = catalog.StartingSkinId;

            if (!string.IsNullOrWhiteSpace(startingSkinId)
                && catalog.TryGetSkin(startingSkinId, out _)
                && !section.HasOwnedSkin(startingSkinId))
            {
                section.AddOwnedSkin(startingSkinId);
                changed = true;
                Debug.LogWarning(
                    $"Раздел '{WardrobeSection.SectionKey}': стартовый скин '{startingSkinId}' отсутствовал в OwnedSkinIds и был восстановлен.");
            }

            var currentSkinId = section.EquippedSkinId;
            var resolvedSkinId = currentSkinId;

            if (string.IsNullOrEmpty(resolvedSkinId)
                || !catalog.TryGetSkin(resolvedSkinId, out var activeSkin)
                || !section.HasOwnedSkin(resolvedSkinId))
            {
                resolvedSkinId = FindFallbackSkinId(catalog, section);
                catalog.TryGetSkin(resolvedSkinId, out activeSkin);
                Debug.LogWarning(
                    $"Раздел '{WardrobeSection.SectionKey}': надетый скин '{currentSkinId}' недоступен в актуальном каталоге; выполнен откат к '{resolvedSkinId}'.");
            }

            var currentOutfitId = section.EquippedOutfitId;
            var resolvedOutfitId = currentOutfitId;

            if (!string.IsNullOrEmpty(resolvedOutfitId)
                && (activeSkin == null
                    || !activeSkin.TryGetOutfit(resolvedOutfitId, out _)
                    || !section.HasOwnedOutfit(resolvedOutfitId)))
            {
                resolvedOutfitId = string.Empty;
                Debug.LogWarning(
                    $"Раздел '{WardrobeSection.SectionKey}': надетый аутфит '{currentOutfitId}' недоступен для скина '{resolvedSkinId}'; выполнен сброс на базовый вид.");
            }

            if (!string.Equals(resolvedSkinId, currentSkinId, StringComparison.Ordinal)
                || !string.Equals(resolvedOutfitId, currentOutfitId, StringComparison.Ordinal))
            {
                section.SetEquipped(resolvedSkinId, resolvedOutfitId);
                changed = true;
            }

            return changed;
        }

        /// <summary>
        /// Проверяет выполнение условия режима доступности позиции в текущей точке кампании.
        /// </summary>
        private static bool IsAvailabilitySatisfied(
            AppearanceAvailabilityMode mode,
            int unlockBiomeNumber,
            int unlockDayNumber,
            int currentBiomeIndex,
            int currentDayIndex,
            bool isStoryUnlocked)
        {
            switch (mode)
            {
                case AppearanceAvailabilityMode.Always:
                    return true;

                case AppearanceAvailabilityMode.FromBiomeDay:
                    if (isStoryUnlocked)
                        return true;

                    var biomeNumber = Math.Max(0, currentBiomeIndex) + 1;
                    var dayNumber = Math.Max(0, currentDayIndex) + 1;
                    return biomeNumber > unlockBiomeNumber
                        || (biomeNumber == unlockBiomeNumber && dayNumber >= unlockDayNumber);

                case AppearanceAvailabilityMode.StoryOnly:
                    return isStoryUnlocked;

                default:
                    return false;
            }
        }

        /// <summary>
        /// Подбирает ближайший существующий открытый скин из сохранения или стартовый скин каталога.
        /// </summary>
        private static string FindFallbackSkinId(HorneyAppearanceCatalog catalog, WardrobeSection section)
        {
            var owned = section.OwnedSkinIds;

            for (var index = 0; index < owned.Count; index++)
            {
                var candidate = owned[index];

                if (catalog.TryGetSkin(candidate, out _))
                    return candidate;
            }

            if (!string.IsNullOrWhiteSpace(catalog.StartingSkinId) && catalog.TryGetSkin(catalog.StartingSkinId, out _))
            {
                section.AddOwnedSkin(catalog.StartingSkinId);
                return catalog.StartingSkinId;
            }

            var skins = catalog.Skins;

            for (var index = 0; index < skins.Count; index++)
            {
                var skin = skins[index];

                if (skin != null && !string.IsNullOrWhiteSpace(skin.Id))
                {
                    section.AddOwnedSkin(skin.Id);
                    return skin.Id;
                }
            }

            return string.Empty;
        }
    }
}
