using System;
using System.Collections.Generic;
using Game.Ids;
using Game.Modifiers;

namespace Game.Shop
{
    /// <summary>Проверяет гостей, допустимые заказы и фиксированные визиты.</summary>
    internal static class GuestContentValidator
    {
        /// <summary>
        /// Проверяет реестр гостей на пустые ссылки, пустые и повторяющиеся ключи гостей и скинов.
        /// </summary>
        internal static void ValidateGuestCatalog(GuestCatalog guestCatalog, ValidationState state)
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
                VisitModifierValidator.ValidateGuestSkinModifiers(guest, state);
                VisitModifierValidator.ValidateAppearancePreferences(
                    guest.AppearancePreferences,
                    $"GuestAsset '{guest.name}'.AppearancePreferences",
                    state);
            }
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
        /// Проверяет один слот фиксированного визита (сюжетного или заскриптованного).
        /// </summary>
        internal static void ValidateFixedVisitSlot(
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

            VisitModifierValidator.ValidateModifiers(slot.VisitModifiers, $"{context}.VisitModifiers", state);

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
                OrderContentValidator.ValidateOrderOnce(slot.FixedOrder, state);
                OrderContentValidator.ValidateLeaveSourceOnce(slot.FixedOrder, guest, campaignConfig, state);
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
        internal static void RegisterParticipatingGuest(GuestAsset guest, ValidationState state)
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
        internal static void ValidateGuestAllowedOrdersOnce(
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

                OrderContentValidator.ValidateOrderOnce(order, state);
                OrderContentValidator.ValidateLeaveSourceOnce(order, guest, campaignConfig, state);
            }
        }
    }
}
