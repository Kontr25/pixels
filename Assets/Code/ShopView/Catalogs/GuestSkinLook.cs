using System;
using StarterKit.Localization;
using UnityEngine;

namespace Game.ShopView
{
    /// <summary>
    /// Вариация внешности и отображаемого имени одного скина гостя.
    /// </summary>
    [Serializable]
    public sealed class GuestSkinLook
    {
        /// <summary>
        /// Идентификатор скина из каталога ключей.
        /// </summary>
        [SerializeField, Tooltip("Идентификатор скина из каталога ключей.")]
        private string _skinId;

        /// <summary>
        /// Портрет или спрайт гостя для окна магазина.
        /// </summary>
        [SerializeField, Tooltip("Спрайт гостя в окне магазина.")]
        private Sprite _sprite;

        /// <summary>
        /// Ключ отображаемого имени этой вариации гостя в словаре локализации.
        /// </summary>
        [SerializeField, LocalizationKey, Tooltip("Ключ имени гостя в таблице локализации.")]
        private string _nameKey;

        /// <summary>
        /// Создаёт пустую запись скина для сериализации Unity.
        /// </summary>
        public GuestSkinLook()
        {
        }

        /// <summary>
        /// Создаёт запись внешнего вида скина с указанными полями.
        /// </summary>
        public GuestSkinLook(string skinId, Sprite sprite, string nameKey)
        {
            _skinId = skinId;
            _sprite = sprite;
            _nameKey = nameKey;
        }

        /// <summary>
        /// Идентификатор скина.
        /// </summary>
        public string SkinId => _skinId;

        /// <summary>
        /// Спрайт гостя в окне магазина.
        /// </summary>
        public Sprite Sprite => _sprite;

        /// <summary>
        /// Ключ локализации имени гостя.
        /// </summary>
        public string NameKey => _nameKey;
    }
}
