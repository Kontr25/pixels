using System.Collections.Generic;
using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Конфиг одного биома кампании: идентификатор биома, общий пул рядовых типов гостей биома
    /// и упорядоченный список рабочих дней.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Shop/Biome Config", fileName = "BiomeConfig")]
    public sealed class BiomeConfig : ScriptableObject
    {
        /// <summary>
        /// Уникальный идентификатор биома из каталога ключей.
        /// </summary>
        [SerializeField, Tooltip("Уникальный ключ биома из каталога идентификаторов.")]
        private string _biomeId;

        /// <summary>
        /// Пул допустимых рядовых типов гостей этого биома.
        /// </summary>
        [SerializeField, Tooltip("Ключи рядовых типов гостей, приходящих в этом биоме.")]
        private List<string> _regularGuestIds = new List<string>();

        /// <summary>
        /// Упорядоченный список рабочих дней биома.
        /// </summary>
        [SerializeField, Tooltip("Упорядоченный список рабочих дней этого биома.")]
        private List<ShopDayConfig> _days = new List<ShopDayConfig>();

        /// <summary>
        /// Уникальный идентификатор биома.
        /// </summary>
        public string BiomeId => _biomeId;

        /// <summary>
        /// Пул допустимых рядовых типов гостей этого биома.
        /// </summary>
        public IReadOnlyList<string> RegularGuestIds => _regularGuestIds;

        /// <summary>
        /// Упорядоченный список рабочих дней биома.
        /// </summary>
        public IReadOnlyList<ShopDayConfig> Days => _days;

        /// <summary>
        /// Заполняет поля биома программно (используется при сборке контента и в автопроверках).
        /// </summary>
        public void Configure(
            string biomeId,
            IEnumerable<string> regularGuestIds,
            IEnumerable<ShopDayConfig> days)
        {
            _biomeId = biomeId ?? string.Empty;
            _regularGuestIds = regularGuestIds != null ? new List<string>(regularGuestIds) : new List<string>();
            _days = days != null ? new List<ShopDayConfig>(days) : new List<ShopDayConfig>();
        }
    }
}
