using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Строит очередь визитов рабочего дня из пула рядовых гостей биома, фиксированных визитов дня
    /// (сюжетных и заскриптованных) и отложенных переносов заскриптованных гостей, а также восстанавливает
    /// или безопасно пересобирает остаток очереди при загрузке сохранения.
    /// </summary>
    public static class DayQueueBuilder
    {
        /// <summary>
        /// Формирует очередь визитов рабочего дня с приоритетной расстановкой:
        /// сюжетные → заскриптованные этого дня → перенесённые заскриптованные,
        /// а свободные слоты заполняет рядовыми гостями из пула биома через общую колоду без повторов.
        /// </summary>
        public static List<PlannedVisit> Build(
            BiomeConfig biomeConfig,
            ShopDayConfig dayConfig,
            int currentDayIndex,
            GuestCatalog guestCatalog,
            ShopNoRepeatSection noRepeatSection,
            IReadOnlyList<PendingScriptedRetry> dueRetries,
            System.Random random)
        {
            if (biomeConfig == null)
                throw new ArgumentNullException(nameof(biomeConfig));

            if (dayConfig == null)
                throw new ArgumentNullException(nameof(dayConfig));

            if (guestCatalog == null)
                throw new ArgumentNullException(nameof(guestCatalog));

            if (noRepeatSection == null)
                throw new ArgumentNullException(nameof(noRepeatSection));

            if (random == null)
                throw new ArgumentNullException(nameof(random));

            var minRegular = Math.Max(0, dayConfig.RegularMinCount);
            var maxRegular = Math.Max(minRegular, dayConfig.RegularMaxCount);
            var regularCount = random.Next(minRegular, maxRegular + 1);

            var storyItems = new List<PlacedVisitItem>();
            var scriptedItems = new List<PlacedVisitItem>();
            var retryItems = new List<PlacedVisitItem>();

            CollectFixedVisits(
                biomeConfig,
                dayConfig,
                currentDayIndex,
                guestCatalog,
                noRepeatSection,
                random,
                storyItems,
                scriptedItems);
            CollectRetryVisits(biomeConfig, guestCatalog, dueRetries, retryItems);

            var totalCount = regularCount + storyItems.Count + scriptedItems.Count + retryItems.Count;

            if (totalCount == 0)
                throw new InvalidOperationException(
                    $"Для дня '{dayConfig.DayId}' биома '{biomeConfig.BiomeId}' не удалось собрать ни одного визита.");

            var slots = new PlannedVisit[totalCount];
            PlaceGroup(slots, storyItems, random);
            PlaceGroup(slots, scriptedItems, random);
            PlaceGroup(slots, retryItems, random);
            FillRegularSlots(slots, biomeConfig, guestCatalog, noRepeatSection, random);

            return new List<PlannedVisit>(slots);
        }

        /// <summary>
        /// Восстанавливает оставшиеся визиты дня из сохранённых снимков (начиная с <paramref name="startIndex"/>).
        /// Возвращает ложь, если хотя бы один оставшийся визит ссылается на удалённого гостя, скин или заказ.
        /// </summary>
        public static bool TryRestoreVisits(
            IReadOnlyList<PlannedVisitSnapshot> snapshots,
            int startIndex,
            CampaignConfig campaignConfig,
            GuestCatalog guestCatalog,
            out List<PlannedVisit> remainingVisits)
        {
            remainingVisits = null;

            if (snapshots == null || campaignConfig == null || guestCatalog == null)
                return false;

            if (startIndex < 0 || startIndex > snapshots.Count)
                return false;

            var restored = new List<PlannedVisit>(snapshots.Count - startIndex);

            for (var index = startIndex; index < snapshots.Count; index++)
            {
                var item = snapshots[index];

                if (item == null)
                    return false;

                var guest = guestCatalog.FindById(item.GuestId);

                if (guest == null || !ContainsSkin(guest, item.SkinId))
                    return false;

                var order = FindOrderInCampaign(guest, campaignConfig, item.OrderId);

                if (order == null)
                    return false;

                var placement = Enum.IsDefined(typeof(VisitQueuePlacement), item.RetryPlacement)
                    ? (VisitQueuePlacement)item.RetryPlacement
                    : VisitQueuePlacement.Random;

                restored.Add(new PlannedVisit(
                    guest,
                    item.SkinId,
                    order,
                    item.ScriptedVisitId,
                    item.PostServiceInteractiveId,
                    item.IsRetry,
                    item.RetriesRemainingOnFail,
                    item.LastValidDayIndex,
                    placement,
                    item.RetryPlacementIndex,
                    item.DisableTimer,
                    item.VisitModifiers));
            }

            remainingVisits = restored;
            return true;
        }

        /// <summary>
        /// Пересобирает заданное число оставшихся визитов дня из актуальных конфигов при удалённых ссылках (Inv-5).
        /// </summary>
        public static List<PlannedVisit> BuildFallbackVisits(
            BiomeConfig biomeConfig,
            ShopDayConfig dayConfig,
            int count,
            GuestCatalog guestCatalog,
            ShopNoRepeatSection noRepeatSection,
            System.Random random)
        {
            if (biomeConfig == null)
                throw new ArgumentNullException(nameof(biomeConfig));

            if (dayConfig == null)
                throw new ArgumentNullException(nameof(dayConfig));

            if (guestCatalog == null)
                throw new ArgumentNullException(nameof(guestCatalog));

            if (noRepeatSection == null)
                throw new ArgumentNullException(nameof(noRepeatSection));

            if (random == null)
                throw new ArgumentNullException(nameof(random));

            var visits = new List<PlannedVisit>(Math.Max(0, count));

            if (count <= 0)
                return visits;

            if (biomeConfig.RegularGuestIds.Count > 0)
            {
                for (var index = 0; index < count; index++)
                    visits.Add(DrawRegularVisit(biomeConfig, guestCatalog, noRepeatSection, random));

                return visits;
            }

            if (dayConfig.FixedVisits.Count > 0)
            {
                var currentDayIndex = ResolveDayIndex(biomeConfig, dayConfig);
                var lastBiomeDay = Math.Max(0, biomeConfig.Days.Count - 1);

                for (var index = 0; index < count; index++)
                {
                    var slot = dayConfig.FixedVisits[index % dayConfig.FixedVisits.Count];
                    var guest = guestCatalog.FindById(slot.GuestId)
                        ?? throw new InvalidOperationException($"Гость '{slot.GuestId}' не найден в каталоге гостей.");
                    var order = slot.FixedOrder != null
                        ? slot.FixedOrder
                        : DrawOrder(guest, noRepeatSection, random);
                    var skinId = !string.IsNullOrWhiteSpace(slot.FixedSkinId)
                        ? slot.FixedSkinId
                        : DrawSkin(guest, noRepeatSection, random);
                    visits.Add(CreateVisitFromFixedSlot(slot, guest, skinId, order, currentDayIndex, lastBiomeDay));
                }

                return visits;
            }

            throw new InvalidOperationException(
                $"Не удалось пересобрать остаток дня '{dayConfig.DayId}': пул рядовых и фиксированные визиты пусты.");
        }

        /// <summary>
        /// Разделяет фиксированные визиты дня на группы сюжетных и заскриптованных визитов.
        /// </summary>
        private static void CollectFixedVisits(
            BiomeConfig biomeConfig,
            ShopDayConfig dayConfig,
            int currentDayIndex,
            GuestCatalog guestCatalog,
            ShopNoRepeatSection noRepeatSection,
            System.Random random,
            List<PlacedVisitItem> storyItems,
            List<PlacedVisitItem> scriptedItems)
        {
            var lastBiomeDay = Math.Max(0, biomeConfig.Days.Count - 1);

            for (var index = 0; index < dayConfig.FixedVisits.Count; index++)
            {
                var slot = dayConfig.FixedVisits[index];
                var guest = guestCatalog.FindById(slot.GuestId)
                    ?? throw new InvalidOperationException($"Гость '{slot.GuestId}' не найден в каталоге гостей.");

                var order = slot.FixedOrder != null
                    ? slot.FixedOrder
                    : DrawOrder(guest, noRepeatSection, random);
                var skinId = !string.IsNullOrWhiteSpace(slot.FixedSkinId)
                    ? slot.FixedSkinId
                    : DrawSkin(guest, noRepeatSection, random);

                if (guest.ClientType == GuestClientType.Story)
                {
                    var visit = new PlannedVisit(
                        guest,
                        skinId,
                        order,
                        postServiceInteractiveId: slot.PostServiceInteractiveId,
                        disableTimer: slot.DisableTimer,
                        visitModifiers: slot.VisitModifiers);
                    storyItems.Add(new PlacedVisitItem(visit, slot.Placement, slot.PlacementIndex));
                }
                else if (guest.ClientType == GuestClientType.Scripted)
                {
                    var lastValidDay = slot.RetryWindowDays == 0
                        ? lastBiomeDay
                        : Math.Min(lastBiomeDay, currentDayIndex + slot.RetryWindowDays);
                    var visit = new PlannedVisit(
                        guest,
                        skinId,
                        order,
                        slot.ScriptedVisitId,
                        slot.PostServiceInteractiveId,
                        isRetry: false,
                        retriesRemainingOnFail: slot.MaxRetries,
                        lastValidDayIndex: lastValidDay,
                        retryPlacement: slot.Placement,
                        retryPlacementIndex: slot.PlacementIndex,
                        disableTimer: slot.DisableTimer,
                        visitModifiers: slot.VisitModifiers);
                    scriptedItems.Add(new PlacedVisitItem(visit, slot.Placement, slot.PlacementIndex));
                }
                else
                {
                    throw new InvalidOperationException(
                        $"Рядовой гость '{guest.Id}' не может находиться в FixedVisits дня '{dayConfig.DayId}'.");
                }
            }
        }

        /// <summary>
        /// Преобразует запланированные на текущий день переносы заскриптованных гостей в элементы очереди.
        /// </summary>
        private static void CollectRetryVisits(
            BiomeConfig biomeConfig,
            GuestCatalog guestCatalog,
            IReadOnlyList<PendingScriptedRetry> dueRetries,
            List<PlacedVisitItem> retryItems)
        {
            if (dueRetries == null)
                return;

            var lastBiomeDay = Math.Max(0, biomeConfig.Days.Count - 1);

            for (var index = 0; index < dueRetries.Count; index++)
            {
                var retry = dueRetries[index];

                if (retry == null)
                    continue;

                var guest = guestCatalog.FindById(retry.GuestId);

                if (guest == null || !ContainsSkin(guest, retry.SkinId))
                {
                    Debug.LogWarning(
                        $"Перенос '{retry.ScriptedVisitId}' пропущен: гость '{retry.GuestId}' или скин '{retry.SkinId}' не найдены.");
                    continue;
                }

                var order = FindOrderInBiome(guest, biomeConfig, retry.OrderId);

                if (order == null)
                {
                    Debug.LogWarning(
                        $"Перенос '{retry.ScriptedVisitId}' пропущен: заказ '{retry.OrderId}' не найден в конфигах.");
                    continue;
                }

                var visit = new PlannedVisit(
                    guest,
                    retry.SkinId,
                    order,
                    retry.ScriptedVisitId,
                    retry.PostServiceInteractiveId,
                    isRetry: true,
                    retriesRemainingOnFail: Math.Max(0, retry.RetriesRemaining - 1),
                    lastValidDayIndex: Math.Min(lastBiomeDay, retry.LastValidDayIndex),
                    retryPlacement: retry.Placement,
                    retryPlacementIndex: retry.PlacementIndex,
                    disableTimer: retry.DisableTimer,
                    visitModifiers: retry.VisitModifiers);

                retryItems.Add(new PlacedVisitItem(visit, retry.Placement, retry.PlacementIndex));
            }
        }

        /// <summary>
        /// Размещает группу визитов в массиве слотов: сначала элементы с фиксированной позицией,
        /// затем случайные, чтобы случайный слот не сдвигал явные <see cref="VisitQueuePlacement.First"/> и <see cref="VisitQueuePlacement.AtIndex"/>.
        /// </summary>
        private static void PlaceGroup(
            PlannedVisit[] slots,
            List<PlacedVisitItem> items,
            System.Random random)
        {
            for (var index = 0; index < items.Count; index++)
            {
                var item = items[index];

                if (item.Placement == VisitQueuePlacement.Random)
                    continue;

                var target = ResolveSlotIndex(slots, item.Placement, item.PlacementIndex, random);
                slots[target] = item.Visit;
            }

            for (var index = 0; index < items.Count; index++)
            {
                var item = items[index];

                if (item.Placement != VisitQueuePlacement.Random)
                    continue;

                var target = ResolveSlotIndex(slots, item.Placement, item.PlacementIndex, random);
                slots[target] = item.Visit;
            }
        }

        /// <summary>
        /// Собирает <see cref="PlannedVisit"/> из слота фиксированного визита с сохранением всех метаданных.
        /// </summary>
        private static PlannedVisit CreateVisitFromFixedSlot(
            FixedVisitSlot slot,
            GuestAsset guest,
            string skinId,
            OrderAsset order,
            int currentDayIndex,
            int lastBiomeDay)
        {
            if (guest.ClientType == GuestClientType.Scripted)
            {
                var lastValidDay = slot.RetryWindowDays == 0
                    ? lastBiomeDay
                    : Math.Min(lastBiomeDay, currentDayIndex + slot.RetryWindowDays);
                return new PlannedVisit(
                    guest,
                    skinId,
                    order,
                    slot.ScriptedVisitId,
                    slot.PostServiceInteractiveId,
                    isRetry: false,
                    retriesRemainingOnFail: slot.MaxRetries,
                    lastValidDayIndex: lastValidDay,
                    retryPlacement: slot.Placement,
                    retryPlacementIndex: slot.PlacementIndex,
                    disableTimer: slot.DisableTimer,
                    visitModifiers: slot.VisitModifiers);
            }

            return new PlannedVisit(
                guest,
                skinId,
                order,
                postServiceInteractiveId: slot.PostServiceInteractiveId,
                disableTimer: slot.DisableTimer,
                visitModifiers: slot.VisitModifiers);
        }

        /// <summary>
        /// Находит индекс рабочего дня внутри биома для вычисления окна переноса при резервной пересборке.
        /// </summary>
        private static int ResolveDayIndex(BiomeConfig biomeConfig, ShopDayConfig dayConfig)
        {
            for (var index = 0; index < biomeConfig.Days.Count; index++)
                if (biomeConfig.Days[index] == dayConfig)
                    return index;

            return 0;
        }

        /// <summary>
        /// Вычисляет свободный индекс слота согласно правилу расстановки и сдвигу при коллизии.
        /// </summary>
        private static int ResolveSlotIndex(
            PlannedVisit[] slots,
            VisitQueuePlacement placement,
            int placementIndex,
            System.Random random)
        {
            var total = slots.Length;

            if (placement == VisitQueuePlacement.Random)
            {
                var free = new List<int>(total);

                for (var index = 0; index < total; index++)
                    if (slots[index] == null)
                        free.Add(index);

                return free[random.Next(free.Count)];
            }

            int preferred;

            switch (placement)
            {
                case VisitQueuePlacement.First:
                    preferred = 0;
                    break;
                case VisitQueuePlacement.Last:
                    preferred = total - 1;
                    break;
                default:
                    preferred = Math.Min(Math.Max(0, placementIndex - 1), total - 1);
                    break;
            }

            for (var offset = 0; offset < total; offset++)
            {
                var candidate = (preferred + offset) % total;

                if (slots[candidate] == null)
                    return candidate;
            }

            throw new InvalidOperationException("В массиве слотов очереди дня не осталось свободных мест.");
        }

        /// <summary>
        /// Заполняет оставшиеся пустые слоты очереди рядовыми гостями из пула биома.
        /// </summary>
        private static void FillRegularSlots(
            PlannedVisit[] slots,
            BiomeConfig biomeConfig,
            GuestCatalog guestCatalog,
            ShopNoRepeatSection noRepeatSection,
            System.Random random)
        {
            for (var index = 0; index < slots.Length; index++)
            {
                if (slots[index] != null)
                    continue;

                slots[index] = DrawRegularVisit(biomeConfig, guestCatalog, noRepeatSection, random);
            }
        }

        /// <summary>
        /// Вытягивает одного рядового гостя из общей колоды биома вместе с его заказом и скином без повторов.
        /// </summary>
        private static PlannedVisit DrawRegularVisit(
            BiomeConfig biomeConfig,
            GuestCatalog guestCatalog,
            ShopNoRepeatSection noRepeatSection,
            System.Random random)
        {
            var guestId = noRepeatSection.Draw(
                ShopNoRepeatSection.RegularGuestsPoolKey,
                biomeConfig.RegularGuestIds,
                random);
            var guest = guestCatalog.FindById(guestId)
                ?? throw new InvalidOperationException($"Рядовой гость '{guestId}' не найден в каталоге гостей.");
            var order = DrawOrder(guest, noRepeatSection, random);
            var skinId = DrawSkin(guest, noRepeatSection, random);
            return new PlannedVisit(guest, skinId, order);
        }

        /// <summary>
        /// Вытягивает заказ из пула допустимых заказов гостя через колоду без повторов.
        /// </summary>
        private static OrderAsset DrawOrder(GuestAsset guest, ShopNoRepeatSection noRepeatSection, System.Random random)
        {
            var allowed = guest.AllowedOrders;
            var ids = new List<string>(allowed.Count);

            for (var index = 0; index < allowed.Count; index++)
                ids.Add(allowed[index].Id);

            var pickedId = noRepeatSection.Draw(
                ShopNoRepeatSection.GuestOrdersPoolKey(guest.Id),
                ids,
                random);

            for (var index = 0; index < allowed.Count; index++)
                if (string.Equals(allowed[index].Id, pickedId, StringComparison.Ordinal))
                    return allowed[index];

            throw new InvalidOperationException(
                $"Заказ '{pickedId}' не найден в списке допустимых заказов гостя '{guest.Id}'.");
        }

        /// <summary>
        /// Вытягивает скин из списка скинов гостя через колоду без повторов.
        /// </summary>
        private static string DrawSkin(GuestAsset guest, ShopNoRepeatSection noRepeatSection, System.Random random)
        {
            return noRepeatSection.Draw(
                ShopNoRepeatSection.GuestSkinsPoolKey(guest.Id),
                guest.SkinIds,
                random);
        }

        /// <summary>
        /// Ищет заказ по идентификатору среди допустимых заказов гостя и фиксированных визитов всей кампании.
        /// </summary>
        private static OrderAsset FindOrderInCampaign(GuestAsset guest, CampaignConfig campaign, string orderId)
        {
            var fromGuest = FindOrderInAllowed(guest, orderId);

            if (fromGuest != null)
                return fromGuest;

            for (var biomeIndex = 0; biomeIndex < campaign.Biomes.Count; biomeIndex++)
            {
                var biome = campaign.Biomes[biomeIndex];

                if (biome == null)
                    continue;

                var fromBiome = FindOrderInBiomeFixedVisits(biome, orderId);

                if (fromBiome != null)
                    return fromBiome;
            }

            return null;
        }

        /// <summary>
        /// Ищет заказ по идентификатору среди допустимых заказов гостя и фиксированных визитов одного биома.
        /// </summary>
        private static OrderAsset FindOrderInBiome(GuestAsset guest, BiomeConfig biome, string orderId)
        {
            var fromGuest = FindOrderInAllowed(guest, orderId);
            return fromGuest != null ? fromGuest : FindOrderInBiomeFixedVisits(biome, orderId);
        }

        /// <summary>
        /// Ищет заказ по идентификатору в списке допустимых заказов гостя.
        /// </summary>
        private static OrderAsset FindOrderInAllowed(GuestAsset guest, string orderId)
        {
            for (var index = 0; index < guest.AllowedOrders.Count; index++)
            {
                var order = guest.AllowedOrders[index];

                if (order != null && string.Equals(order.Id, orderId, StringComparison.Ordinal))
                    return order;
            }

            return null;
        }

        /// <summary>
        /// Ищет заказ по идентификатору среди фиксированных визитов всех дней биома.
        /// </summary>
        private static OrderAsset FindOrderInBiomeFixedVisits(BiomeConfig biome, string orderId)
        {
            for (var dayIndex = 0; dayIndex < biome.Days.Count; dayIndex++)
            {
                var day = biome.Days[dayIndex];

                if (day == null)
                    continue;

                for (var slotIndex = 0; slotIndex < day.FixedVisits.Count; slotIndex++)
                {
                    var order = day.FixedVisits[slotIndex]?.FixedOrder;

                    if (order != null && string.Equals(order.Id, orderId, StringComparison.Ordinal))
                        return order;
                }
            }

            return null;
        }

        /// <summary>
        /// Проверяет, принадлежит ли указанный скин списку доступных скинов гостя.
        /// </summary>
        private static bool ContainsSkin(GuestAsset guest, string skinId)
        {
            if (string.IsNullOrWhiteSpace(skinId))
                return false;

            for (var index = 0; index < guest.SkinIds.Count; index++)
                if (string.Equals(guest.SkinIds[index], skinId, StringComparison.Ordinal))
                    return true;

            return false;
        }

        /// <summary>
        /// Внутренняя пара визита и желаемого правила его расстановки на время сборки очереди.
        /// </summary>
        private readonly struct PlacedVisitItem
        {
            /// <summary>
            /// Создаёт элемент для расстановки в массиве слотов.
            /// </summary>
            public PlacedVisitItem(PlannedVisit visit, VisitQueuePlacement placement, int placementIndex)
            {
                Visit = visit;
                Placement = placement;
                PlacementIndex = placementIndex;
            }

            /// <summary>
            /// Подготовленный визит.
            /// </summary>
            public PlannedVisit Visit { get; }

            /// <summary>
            /// Правило расстановки в очереди.
            /// </summary>
            public VisitQueuePlacement Placement { get; }

            /// <summary>
            /// Желаемая 1-based позиция в очереди.
            /// </summary>
            public int PlacementIndex { get; }
        }
    }
}
