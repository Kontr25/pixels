using System;
using System.Collections.Generic;
using Game.Ids;
using Game.Modifiers;

namespace Game.Shop
{
    /// <summary>
    /// Накопитель промежуточных множеств и списка проблем одного прохода валидации кампании.
    /// </summary>
    internal sealed class ValidationState
    {
        /// <summary>
        /// Найденные ошибки настройки контента.
        /// </summary>
        public readonly List<string> Problems = new List<string>();

        /// <summary>
        /// Задействованные идентификаторы биомов.
        /// </summary>
        public readonly HashSet<string> BiomeIds = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Задействованные типы гостей и их ключи скинов.
        /// </summary>
        public readonly Dictionary<string, HashSet<string>> GuestSkins =
            new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        /// <summary>
        /// Задействованные идентификаторы базовых товаров.
        /// </summary>
        public readonly HashSet<string> ProductIds = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Задействованные идентификаторы визуальных вариантов товаров.
        /// </summary>
        public readonly HashSet<string> VariantIds = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Задействованные в рецептах идентификаторы ингредиентов.
        /// </summary>
        public readonly HashSet<string> IngredientIds = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Задействованные в предпочтениях идентификаторы скинов Хорни.
        /// </summary>
        public readonly HashSet<string> HorneySkinIds = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Задействованные в предпочтениях идентификаторы аутфитов Хорни.
        /// </summary>
        public readonly HashSet<string> HorneyOutfitIds = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Проверенные ключи дней для контроля дубликатов.
        /// </summary>
        public readonly HashSet<string> SeenDayIds = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Проверенные ключи заскриптованных визитов для контроля дубликатов.
        /// </summary>
        public readonly HashSet<string> SeenScriptedIds = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Заказы по идентификатору для контроля глобальной уникальности.
        /// </summary>
        public readonly Dictionary<string, OrderAsset> SeenOrderById =
            new Dictionary<string, OrderAsset>(StringComparer.Ordinal);

        /// <summary>
        /// Товары по идентификатору для контроля глобальной уникальности.
        /// </summary>
        public readonly Dictionary<string, ProductAsset> SeenProductById =
            new Dictionary<string, ProductAsset>(StringComparer.Ordinal);

        /// <summary>
        /// Владельцы вариантов товаров по идентификатору для контроля глобальной уникальности вариантов.
        /// </summary>
        public readonly Dictionary<string, ProductAsset> SeenVariantOwner =
            new Dictionary<string, ProductAsset>(StringComparer.Ordinal);

        /// <summary>
        /// Гости, для которых уже проверен список допустимых заказов.
        /// </summary>
        public readonly HashSet<GuestAsset> ValidatedGuestOrders = new HashSet<GuestAsset>();

        /// <summary>
        /// Проверенные ассеты гостей.
        /// </summary>
        public readonly HashSet<GuestAsset> ValidatedGuests = new HashSet<GuestAsset>();

        /// <summary>
        /// Проверенные ассеты заказов.
        /// </summary>
        public readonly HashSet<OrderAsset> ValidatedOrders = new HashSet<OrderAsset>();

        /// <summary>
        /// Проверенные ассеты товаров.
        /// </summary>
        public readonly HashSet<ProductAsset> ValidatedProducts = new HashSet<ProductAsset>();

        /// <summary>
        /// Проверенные пары (заказ, гость) на наличие источника ухода.
        /// </summary>
        public readonly HashSet<(OrderAsset, GuestAsset)> ValidatedLeavePairs = new HashSet<(OrderAsset, GuestAsset)>();

        /// <summary>
        /// Проверка ключей по справочнику идентификаторов (может быть пустой, если каталог не задан).
        /// </summary>
        public IdCheck IdCheck;
    }
}
