using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.ShopView
{
    /// <summary>
    /// Набор визуальных вариаций скинов для одного типа гостя.
    /// </summary>
    [Serializable]
    public sealed class GuestLookEntry
    {
        /// <summary>
        /// Идентификатор типа гостя из каталога ключей.
        /// </summary>
        [SerializeField, Tooltip("Идентификатор типа гостя.")]
        private string _guestId;

        /// <summary>
        /// Список вариаций внешности и имён этого типа гостя.
        /// </summary>
        [SerializeField, Tooltip("Вариации внешности и имён этого типа гостя.")]
        private List<GuestSkinLook> _skins = new List<GuestSkinLook>();

        /// <summary>
        /// Создаёт пустую запись для сериализации Unity.
        /// </summary>
        public GuestLookEntry()
        {
        }

        /// <summary>
        /// Создаёт запись вариаций для указанного типа гостя.
        /// </summary>
        public GuestLookEntry(string guestId, IEnumerable<GuestSkinLook> skins)
        {
            _guestId = guestId;
            _skins = skins != null ? new List<GuestSkinLook>(skins) : new List<GuestSkinLook>();
        }

        /// <summary>
        /// Идентификатор типа гостя.
        /// </summary>
        public string GuestId => _guestId;

        /// <summary>
        /// Вариации внешности и имён гостя.
        /// </summary>
        public IReadOnlyList<GuestSkinLook> Skins => _skins.AsReadOnly();

        /// <summary>
        /// Ищет вариацию внешности по идентификатору скина.
        /// </summary>
        public bool TryGetSkin(string skinId, out GuestSkinLook skin)
        {
            skin = null;

            if (string.IsNullOrEmpty(skinId))
                return false;

            for (var index = 0; index < _skins.Count; index++)
            {
                var candidate = _skins[index];

                if (candidate != null && string.Equals(candidate.SkinId, skinId, StringComparison.Ordinal))
                {
                    skin = candidate;
                    return true;
                }
            }

            return false;
        }
    }
}
