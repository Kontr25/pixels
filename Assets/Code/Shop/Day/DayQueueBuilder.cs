using System;
using System.Collections.Generic;

namespace Game.Shop
{
    /// <summary>
    /// Строит очередь визитов рабочего дня из расписания, справочника гостей и колоды без повторов.
    /// </summary>
    public static class DayQueueBuilder
    {
        /// <summary>
        /// Формирует упорядоченный список визитов дня, выбирая заказы (при отсутствии фиксированного)
        /// и скины гостей через <see cref="ShopNoRepeatSection"/>.
        /// </summary>
        public static List<PlannedVisit> Build(
            ShopDayConfig dayConfig,
            GuestCatalog guestCatalog,
            ShopNoRepeatSection noRepeatSection,
            Random random)
        {
            if (dayConfig == null)
                throw new ArgumentNullException(nameof(dayConfig));

            if (guestCatalog == null)
                throw new ArgumentNullException(nameof(guestCatalog));

            if (noRepeatSection == null)
                throw new ArgumentNullException(nameof(noRepeatSection));

            if (random == null)
                throw new ArgumentNullException(nameof(random));

            var visits = new List<PlannedVisit>(dayConfig.Visits.Count);

            for (var index = 0; index < dayConfig.Visits.Count; index++)
            {
                var slot = dayConfig.Visits[index];
                var guest = guestCatalog.FindById(slot.GuestId)
                    ?? throw new InvalidOperationException($"Гость '{slot.GuestId}' не найден в каталоге гостей.");

                var order = slot.FixedOrder != null
                    ? slot.FixedOrder
                    : DrawOrder(guest, noRepeatSection, random);

                var skinId = noRepeatSection.Draw(
                    ShopNoRepeatSection.GuestSkinsPoolKey(guest.Id),
                    guest.SkinIds,
                    random);

                visits.Add(new PlannedVisit(guest, skinId, order));
            }

            return visits;
        }

        /// <summary>
        /// Вытягивает заказ из пула допустимых заказов гостя через колоду без повторов.
        /// </summary>
        private static OrderAsset DrawOrder(GuestAsset guest, ShopNoRepeatSection noRepeatSection, Random random)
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
    }
}
