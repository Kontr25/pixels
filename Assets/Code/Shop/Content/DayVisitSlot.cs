using System;
using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Одна строка расписания дня: тип гостя по идентификатору и необязательный фиксированный заказ.
    /// </summary>
    [Serializable]
    public sealed class DayVisitSlot
    {
        /// <summary>
        /// Идентификатор типа гостя из каталога ключей.
        /// </summary>
        [SerializeField, Tooltip("Идентификатор типа гостя.")]
        private string _guestId;

        /// <summary>
        /// Необязательный фиксированный заказ. Если пуст, заказ выбирается колодой без повторов из пула гостя.
        /// </summary>
        [SerializeField, Tooltip("Фиксированный заказ. Если не задан — выбирается случайно без повторов из заказов гостя.")]
        private OrderAsset _fixedOrder;

        /// <summary>
        /// Создаёт пустой слот визита для сериализации Unity.
        /// </summary>
        public DayVisitSlot()
        {
        }

        /// <summary>
        /// Создаёт слот визита с указанным типом гостя и необязательным заказом.
        /// </summary>
        public DayVisitSlot(string guestId, OrderAsset fixedOrder = null)
        {
            _guestId = guestId;
            _fixedOrder = fixedOrder;
        }

        /// <summary>
        /// Идентификатор типа гостя.
        /// </summary>
        public string GuestId => _guestId;

        /// <summary>
        /// Необязательный фиксированный заказ.
        /// </summary>
        public OrderAsset FixedOrder => _fixedOrder;
    }
}
