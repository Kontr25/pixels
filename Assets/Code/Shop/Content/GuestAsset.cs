using System.Collections.Generic;
using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Описание одного типа гостя в правилах магазина без визуальных ресурсов:
    /// тип клиента, допустимые заказы, доступные ключи скинов и запасные реплики/сцены ухода.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Shop/Guest", fileName = "Guest")]
    public sealed class GuestAsset : ScriptableObject
    {
        /// <summary>
        /// Уникальный идентификатор типа гостя из каталога ключей.
        /// </summary>
        [SerializeField, Tooltip("Уникальный идентификатор типа гостя из каталога ключей.")]
        private string _id;

        /// <summary>
        /// Тип клиента (рядовой, заскриптованный или сюжетный).
        /// </summary>
        [SerializeField, Tooltip("Тип клиента.")]
        private GuestClientType _clientType;

        /// <summary>
        /// Пул допустимых заказов этого типа гостя для колоды без повторов.
        /// </summary>
        [SerializeField, Tooltip("Пул заказов, доступных этому типу гостя.")]
        private List<OrderAsset> _allowedOrders = new List<OrderAsset>();

        /// <summary>
        /// Список доступных ключей скинов этого типа гостя для колоды без повторов.
        /// </summary>
        [SerializeField, Tooltip("Ключи вариаций скинов этого типа гостя.")]
        private List<string> _skinIds = new List<string>();

        /// <summary>
        /// Запасные сцены ухода этого гостя при провале обслуживания.
        /// </summary>
        [SerializeField, Tooltip("Запасные .nani-сцены ухода гостя при провале.")]
        private List<string> _defaultLeaveScenes = new List<string>();

        /// <summary>
        /// Ключи недовольных реплик ухода для панели-заглушки.
        /// </summary>
        [SerializeField, Tooltip("Ключи локализации недовольных реплик ухода для панели-заглушки.")]
        private List<string> _defaultLeaveTextKeys = new List<string>();

        /// <summary>
        /// Опциональные правила модификаторов визита для особых скинов этого гостя.
        /// </summary>
        [SerializeField, Tooltip("Опциональные модификаторы визита для особых скинов этого гостя.")]
        private List<GuestSkinModifierRule> _skinModifiers = new List<GuestSkinModifierRule>();

        /// <summary>
        /// Опциональные предпочтения внешности Хорни (грин-флаги и ред-флаги) на уровне типа гостя.
        /// </summary>
        [SerializeField, Tooltip("Опциональные предпочтения внешности Хорни (грин-флаги и ред-флаги) для этого типа гостя.")]
        private List<GuestAppearancePreference> _appearancePreferences = new List<GuestAppearancePreference>();

        /// <summary>
        /// Уникальный идентификатор типа гостя.
        /// </summary>
        public string Id => _id;

        /// <summary>
        /// Тип клиента.
        /// </summary>
        public GuestClientType ClientType => _clientType;

        /// <summary>Доступ к коллекции AllowedOrders без команд изменения.</summary>
        private ReadOnlyListCache<OrderAsset> _allowedOrdersView;

        /// <summary>Доступ к коллекции SkinIds без команд изменения.</summary>
        private ReadOnlyListCache<string> _skinIdsView;

        /// <summary>Доступ к коллекции DefaultLeaveScenes без команд изменения.</summary>
        private ReadOnlyListCache<string> _defaultLeaveScenesView;

        /// <summary>Доступ к коллекции DefaultLeaveTextKeys без команд изменения.</summary>
        private ReadOnlyListCache<string> _defaultLeaveTextKeysView;

        /// <summary>Доступ к коллекции SkinModifiers без команд изменения.</summary>
        private ReadOnlyListCache<GuestSkinModifierRule> _skinModifiersView;

        /// <summary>
        /// Пул допустимых заказов этого типа гостя.
        /// </summary>
        public IReadOnlyList<OrderAsset> AllowedOrders => _allowedOrdersView.Read(_allowedOrders);

        /// <summary>Доступ к коллекции AppearancePreferences без команд изменения.</summary>
        private ReadOnlyListCache<GuestAppearancePreference> _appearancePreferencesView;

        /// <summary>
        /// Список доступных ключей скинов этого типа гостя.
        /// </summary>
        public IReadOnlyList<string> SkinIds => _skinIdsView.Read(_skinIds);

        /// <summary>
        /// Запасные сцены ухода.
        /// </summary>
        public IReadOnlyList<string> DefaultLeaveScenes => _defaultLeaveScenesView.Read(_defaultLeaveScenes);

        /// <summary>
        /// Ключи локализации реплик ухода для заглушки.
        /// </summary>
        public IReadOnlyList<string> DefaultLeaveTextKeys => _defaultLeaveTextKeysView.Read(_defaultLeaveTextKeys);

        /// <summary>
        /// Опциональные правила модификаторов особых скинов этого гостя.
        /// </summary>
        public IReadOnlyList<GuestSkinModifierRule> SkinModifiers => _skinModifiersView.Read(_skinModifiers);

        /// <summary>
        /// Опциональные предпочтения внешности Хорни (грин-флаги и ред-флаги) этого типа гостя.
        /// </summary>
        public IReadOnlyList<GuestAppearancePreference> AppearancePreferences => _appearancePreferencesView.Read(_appearancePreferences);

        /// <summary>
        /// Заполняет поля гостя программно (используется при создании ассетов и в проверках).
        /// </summary>
        internal void Configure(
            string id,
            GuestClientType clientType,
            IEnumerable<OrderAsset> allowedOrders,
            IEnumerable<string> skinIds,
            IEnumerable<string> defaultLeaveScenes = null,
            IEnumerable<string> defaultLeaveTextKeys = null,
            IEnumerable<GuestSkinModifierRule> skinModifiers = null,
            IEnumerable<GuestAppearancePreference> appearancePreferences = null)
        {
            _id = id;
            _clientType = clientType;
            _allowedOrders = allowedOrders != null ? new List<OrderAsset>(allowedOrders) : new List<OrderAsset>();
            _skinIds = skinIds != null ? new List<string>(skinIds) : new List<string>();
            _defaultLeaveScenes = defaultLeaveScenes != null
                ? new List<string>(defaultLeaveScenes)
                : new List<string>();
            _defaultLeaveTextKeys = defaultLeaveTextKeys != null
                ? new List<string>(defaultLeaveTextKeys)
                : new List<string>();
            _skinModifiers = skinModifiers != null
                ? new List<GuestSkinModifierRule>(skinModifiers)
                : new List<GuestSkinModifierRule>();
            _appearancePreferences = appearancePreferences != null
                ? new List<GuestAppearancePreference>(appearancePreferences)
                : new List<GuestAppearancePreference>();
        }
    }
}
