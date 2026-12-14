using System;

namespace Game.Shop
{
    /// <summary>
    /// Подготовленный визит очереди дня: тип гостя, выбранный скин и конкретный заказ.
    /// </summary>
    public sealed class PlannedVisit
    {
        /// <summary>
        /// Создаёт подготовленный визит дня.
        /// </summary>
        public PlannedVisit(GuestAsset guest, string skinId, OrderAsset order)
        {
            Guest = guest != null ? guest : throw new ArgumentNullException(nameof(guest));
            SkinId = !string.IsNullOrWhiteSpace(skinId)
                ? skinId
                : throw new ArgumentException("Идентификатор скина визита не может быть пустым.", nameof(skinId));
            Order = order != null ? order : throw new ArgumentNullException(nameof(order));
        }

        /// <summary>
        /// Тип гостя.
        /// </summary>
        public GuestAsset Guest { get; }

        /// <summary>
        /// Идентификатор выбранного скина гостя.
        /// </summary>
        public string SkinId { get; }

        /// <summary>
        /// Выбранный заказ для этого визита.
        /// </summary>
        public OrderAsset Order { get; }
    }
}
