using System;
using System.Collections.Generic;
using Game.Player;
using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Раздел состояния игрока, хранящий историю всех колод без повторов магазина
    /// (заказы по типу гостя, скины по типу гостя и будущие колоды).
    /// </summary>
    public sealed class ShopNoRepeatSection : IPlayerStateSection
    {
        /// <summary>
        /// Постоянный ключ раздела в сохранении игрока.
        /// </summary>
        public const string SectionKey = "shop_no_repeat";

        /// <summary>
        /// Единый ключ колоды типов рядовых гостей кампании.
        /// </summary>
        public const string RegularGuestsPoolKey = "regular_guests";

        /// <summary>
        /// Стартовое плоское состояние раздела для новой игры.
        /// </summary>
        private static readonly string EmptyPayload = JsonUtility.ToJson(new PayloadData());

        /// <summary>
        /// Префикс ключа колоды заказов конкретного типа гостя.
        /// </summary>
        private const string GuestOrdersPrefix = "guest_orders:";

        /// <summary>
        /// Префикс ключа колоды скинов конкретного типа гостя.
        /// </summary>
        private const string GuestSkinsPrefix = "guest_skins:";

        /// <summary>
        /// Состояния всех активных колод по их составному ключу.
        /// </summary>
        private readonly List<NoRepeatPoolState> _pools = new List<NoRepeatPoolState>();

        /// <summary>
        /// Постоянный ключ раздела в сохранении.
        /// </summary>
        public string Key => SectionKey;

        /// <summary>Тип снимка для проверки полей до восстановления раздела.</summary>
        public System.Type PayloadType => typeof(PayloadData);

        /// <summary>
        /// Стартовое состояние раздела для новой игры (пустой набор колод).
        /// </summary>
        public string StartingPayload => EmptyPayload;

        /// <summary>
        /// Текущие состояния колод (только для чтения).
        /// </summary>
        public IReadOnlyList<NoRepeatPoolState> Pools => _pools;

        /// <summary>
        /// Формирует составной ключ колоды заказов для указанного типа гостя.
        /// </summary>
        public static string GuestOrdersPoolKey(string guestId)
        {
            return GuestOrdersPrefix + guestId;
        }

        /// <summary>
        /// Формирует составной ключ колоды скинов для указанного типа гостя.
        /// </summary>
        public static string GuestSkinsPoolKey(string guestId)
        {
            return GuestSkinsPrefix + guestId;
        }

        /// <summary>
        /// Вытягивает следующий идентификатор из указанной колоды без повторов.
        /// Новая колода добавляется в раздел только после успешного выбора.
        /// </summary>
        public string Draw(string poolKey, IReadOnlyList<string> activeCandidates, System.Random random)
        {
            if (string.IsNullOrWhiteSpace(poolKey))
                throw new ArgumentException("Ключ колоды без повторов не может быть пустым.", nameof(poolKey));

            var existing = FindPool(poolKey);

            if (existing != null)
                return NoRepeatPool.Draw(existing, activeCandidates, random);

            var created = new NoRepeatPoolState
            {
                PoolKey = poolKey,
                UsedIds = new List<string>(),
                LastPickedId = string.Empty
            };

            var picked = NoRepeatPool.Draw(created, activeCandidates, random);
            _pools.Add(created);
            return picked;
        }

        /// <summary>Собирает очередь на копиях колод и принимает выборку только после успешной сборки.</summary>
        internal void WithDraft(Action<ShopNoRepeatSection> build)
        {
            var draft = new ShopNoRepeatSection();
            foreach (var pool in _pools)
                draft._pools.Add(CopyPool(pool));

            build(draft);
            _pools.Clear();
            _pools.AddRange(draft._pools);
        }

        /// <summary>Отделяет историю выборки от изменяемого списка исходной колоды.</summary>
        private static NoRepeatPoolState CopyPool(NoRepeatPoolState pool)
        {
            return new NoRepeatPoolState
            {
                PoolKey = pool.PoolKey,
                UsedIds = pool.UsedIds != null ? new List<string>(pool.UsedIds) : new List<string>(),
                LastPickedId = pool.LastPickedId ?? string.Empty
            };
        }

        /// <summary>
        /// Сериализует состояния всех колод в плоскую строку JSON.
        /// </summary>
        public string WritePayload()
        {
            var data = new PayloadData { Pools = _pools };
            return JsonUtility.ToJson(data);
        }

        /// <summary>
        /// Восстанавливает состояния всех колод из плоской строки JSON.
        /// Пустая или повреждённая строка очищает колоды без падения.
        /// </summary>
        public void ReadPayload(string payload)
        {
            _pools.Clear();

            if (string.IsNullOrWhiteSpace(payload))
                return;

            try
            {
                var data = JsonUtility.FromJson<PayloadData>(payload);

                if (data?.Pools == null)
                    return;

                for (var index = 0; index < data.Pools.Count; index++)
                {
                    var pool = data.Pools[index];

                    if (pool == null || string.IsNullOrWhiteSpace(pool.PoolKey) || FindPool(pool.PoolKey) != null)
                        continue;

                    _pools.Add(CopyPool(pool));
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Раздел '{SectionKey}': не удалось прочитать данные колод ({exception.Message}).");
            }
        }

        /// <summary>
        /// Ищет состояние колоды по ключу.
        /// </summary>
        private NoRepeatPoolState FindPool(string poolKey)
        {
            for (var index = 0; index < _pools.Count; index++)
                if (string.Equals(_pools[index].PoolKey, poolKey, StringComparison.Ordinal))
                    return _pools[index];

            return null;
        }

        /// <summary>
        /// Вспомогательная обёртка списка колод для сериализации через <see cref="JsonUtility"/>.
        /// </summary>
        [Serializable]
        private sealed class PayloadData
        {
            /// <summary>
            /// Сериализуемый список состояний колод.
            /// </summary>
            public List<NoRepeatPoolState> Pools = new List<NoRepeatPoolState>();
        }
    }
}
