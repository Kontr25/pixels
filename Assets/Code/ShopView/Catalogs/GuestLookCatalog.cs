using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.ShopView
{
    /// <summary>
    /// Каталог вариаций внешности и имён всех типов гостей магазина.
    /// Отделён от ассетов правил: связывается по паре идентификаторов (тип гостя, скин).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Shop/Guest Look Catalog", fileName = "GuestLookCatalog")]
    public sealed class GuestLookCatalog : ScriptableObject
    {
        /// <summary>
        /// Записи внешнего вида по типам гостей.
        /// </summary>
        [SerializeField, Tooltip("Записи вариаций внешности и имён по типам гостей.")]
        private List<GuestLookEntry> _guests = new List<GuestLookEntry>();

        /// <summary>
        /// Записи внешнего вида по типам гостей.
        /// </summary>
        public IReadOnlyList<GuestLookEntry> Guests => _guests.AsReadOnly();

        /// <summary>
        /// Ищет вариацию внешности и имени по идентификатору типа гостя и идентификатору скина.
        /// </summary>
        public bool TryGetSkin(string guestId, string skinId, out GuestSkinLook skin)
        {
            skin = null;

            if (string.IsNullOrEmpty(guestId) || string.IsNullOrEmpty(skinId))
                return false;

            for (var index = 0; index < _guests.Count; index++)
            {
                var entry = _guests[index];

                if (entry != null && string.Equals(entry.GuestId, guestId, StringComparison.Ordinal))
                    return entry.TryGetSkin(skinId, out skin);
            }

            return false;
        }

        /// <summary>
        /// Проверяет целостность всех записей каталога: пустые ссылки, дубли, отсутствие спрайта или ключа имени.
        /// </summary>
        public void CollectProblems(List<string> problems)
        {
            if (problems == null)
                throw new ArgumentNullException(nameof(problems));

            var seenGuests = new HashSet<string>(StringComparer.Ordinal);

            for (var index = 0; index < _guests.Count; index++)
            {
                var entry = _guests[index];

                if (entry == null)
                {
                    problems.Add($"GuestLookCatalog '{name}': запись {index} не задана.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(entry.GuestId))
                {
                    problems.Add($"GuestLookCatalog '{name}': у записи {index} пустой GuestId.");
                }
                else if (!seenGuests.Add(entry.GuestId))
                {
                    problems.Add($"GuestLookCatalog '{name}': дубликат GuestId '{entry.GuestId}'.");
                }

                ValidateSkins(entry, problems);
            }
        }

        /// <summary>
        /// Заполняет записи каталога программно (используется при создании ассета и в проверках).
        /// </summary>
        internal void Configure(IEnumerable<GuestLookEntry> guests)
        {
            _guests = guests != null ? new List<GuestLookEntry>(guests) : new List<GuestLookEntry>();
        }

        /// <summary>
        /// Проверяет список скинов внутри записи одного типа гостя.
        /// </summary>
        private void ValidateSkins(GuestLookEntry entry, List<string> problems)
        {
            var seenSkins = new HashSet<string>(StringComparer.Ordinal);
            var skins = entry.Skins;

            for (var index = 0; index < skins.Count; index++)
            {
                var skin = skins[index];

                if (skin == null)
                {
                    problems.Add($"GuestLookCatalog '{name}' / '{entry.GuestId}': скин {index} не задан.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(skin.SkinId))
                {
                    problems.Add($"GuestLookCatalog '{name}' / '{entry.GuestId}': у скина {index} пустой SkinId.");
                }
                else if (!seenSkins.Add(skin.SkinId))
                {
                    problems.Add($"GuestLookCatalog '{name}' / '{entry.GuestId}': дубликат SkinId '{skin.SkinId}'.");
                }

                if (skin.Sprite == null)
                    problems.Add($"GuestLookCatalog '{name}' / '{entry.GuestId}' / '{skin.SkinId}': не задан спрайт.");

                if (string.IsNullOrWhiteSpace(skin.NameKey))
                    problems.Add($"GuestLookCatalog '{name}' / '{entry.GuestId}' / '{skin.SkinId}': пустой NameKey.");
            }
        }
    }
}
