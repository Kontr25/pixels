using System;
using System.Collections.Generic;
using Game.Modifiers;
using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Привязка списка модификаторов визита к конкретному особому скину гостя внутри <see cref="GuestAsset"/>.
    /// </summary>
    [Serializable]
    public sealed class GuestSkinModifierRule
    {
        /// <summary>
        /// Ключ скина гостя из списка скинов этого <see cref="GuestAsset"/>.
        /// </summary>
        [SerializeField, Tooltip("Ключ особого скина данного гостя (должен входить в SkinIds этого гостя).")]
        private string _skinId;

        /// <summary>
        /// Модификаторы параметров визита, действующие при выпадении этого скина гостя.
        /// </summary>
        [SerializeField, Tooltip("Модификаторы параметров визита, действующие при выпадении этого скина.")]
        private List<ModifierEntry> _modifiers = new List<ModifierEntry>();

        /// <summary>
        /// Создаёт пустое правило модификаторов скина для сериализации Unity.
        /// </summary>
        public GuestSkinModifierRule()
        {
        }

        /// <summary>
        /// Создаёт настроенное правило модификаторов особого скина гостя.
        /// </summary>
        public GuestSkinModifierRule(string skinId, IEnumerable<ModifierEntry> modifiers = null)
        {
            _skinId = skinId ?? string.Empty;
            _modifiers = modifiers != null
                ? new List<ModifierEntry>(modifiers)
                : new List<ModifierEntry>();
        }

        /// <summary>
        /// Ключ скина гостя.
        /// </summary>
        public string SkinId => _skinId ?? string.Empty;

        /// <summary>Доступ к коллекции Modifiers без команд изменения.</summary>
        private ReadOnlyListCache<ModifierEntry> _modifiersView;

        /// <summary>
        /// Модификаторы визита для этого скина гостя.
        /// </summary>
        public IReadOnlyList<ModifierEntry> Modifiers => _modifiersView.Read(_modifiers);
    }
}
