using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Реестр всех типов гостей магазина для поиска по строковому идентификатору и контроля уникальности.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Shop/Guest Catalog", fileName = "GuestCatalog")]
    public sealed class GuestCatalog : ScriptableObject
    {
        /// <summary>
        /// Все зарегистрированные ассеты типов гостей.
        /// </summary>
        [SerializeField, Tooltip("Список всех ассетов типов гостей магазина.")]
        private List<GuestAsset> _guests = new List<GuestAsset>();

        /// <summary>Доступ к коллекции Guests без команд изменения.</summary>
        private ReadOnlyListCache<GuestAsset> _guestsView;

        /// <summary>
        /// Все зарегистрированные ассеты типов гостей.
        /// </summary>
        public IReadOnlyList<GuestAsset> Guests => _guestsView.Read(_guests);

        /// <summary>
        /// Ищет ассет гостя по идентификатору. Возвращает пусто, если гость не найден.
        /// </summary>
        public GuestAsset FindById(string guestId)
        {
            if (string.IsNullOrEmpty(guestId))
                return null;

            for (var index = 0; index < _guests.Count; index++)
            {
                var guest = _guests[index];

                if (guest != null && string.Equals(guest.Id, guestId, StringComparison.Ordinal))
                    return guest;
            }

            return null;
        }

        /// <summary>
        /// Заполняет список гостей программно (используется при создании ассета и в проверках).
        /// </summary>
        internal void Configure(IEnumerable<GuestAsset> guests)
        {
            _guests = guests != null ? new List<GuestAsset>(guests) : new List<GuestAsset>();
        }
    }
}
