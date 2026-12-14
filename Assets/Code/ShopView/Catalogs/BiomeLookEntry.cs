using System;
using UnityEngine;

namespace Game.ShopView
{
    /// <summary>
    /// Запись внешнего вида одного биома: ключ названия для локализации и опциональный фон магазина.
    /// </summary>
    [Serializable]
    public sealed class BiomeLookEntry
    {
        /// <summary>
        /// Идентификатор биома из каталога ключей.
        /// </summary>
        [SerializeField, Tooltip("Идентификатор биома из каталога ключей.")]
        private string _biomeId;

        /// <summary>
        /// Ключ локализации отображаемого названия биома.
        /// </summary>
        [SerializeField, Tooltip("Ключ локализации названия биома в HUD.")]
        private string _displayNameKey;

        /// <summary>
        /// Опциональный спрайт фона магазина для этого биома (пусто — фон сцены по умолчанию).
        /// </summary>
        [SerializeField, Tooltip("Опциональный фон магазина для биома. Пусто — фон сцены по умолчанию.")]
        private Sprite _backgroundSprite;

        /// <summary>
        /// Создаёт пустую запись для сериализации Unity.
        /// </summary>
        public BiomeLookEntry()
        {
        }

        /// <summary>
        /// Создаёт запись вида биома (используется при программной сборке и в проверках).
        /// </summary>
        public BiomeLookEntry(string biomeId, string displayNameKey, Sprite backgroundSprite = null)
        {
            _biomeId = biomeId ?? string.Empty;
            _displayNameKey = displayNameKey ?? string.Empty;
            _backgroundSprite = backgroundSprite;
        }

        /// <summary>
        /// Идентификатор биома.
        /// </summary>
        public string BiomeId => _biomeId;

        /// <summary>
        /// Ключ локализации названия биома.
        /// </summary>
        public string DisplayNameKey => _displayNameKey;

        /// <summary>
        /// Опциональный спрайт фона магазина для этого биома.
        /// </summary>
        public Sprite BackgroundSprite => _backgroundSprite;
    }
}
