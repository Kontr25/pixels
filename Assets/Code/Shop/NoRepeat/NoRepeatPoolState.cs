using System;
using System.Collections.Generic;

namespace Game.Shop
{
    /// <summary>
    /// Сериализуемое состояние одной колоды без повторов: ключ колоды, уже выпавшие в текущем круге ключи
    /// и последний выданный ключ для запрета повтора на стыке кругов.
    /// </summary>
    [Serializable]
    public sealed class NoRepeatPoolState
    {
        /// <summary>
        /// Уникальный составной ключ колоды (например, <c>guest_orders:orc</c>).
        /// </summary>
        public string PoolKey;

        /// <summary>
        /// Идентификаторы, уже выпадавшие в текущем незавершённом круге.
        /// </summary>
        public List<string> UsedIds = new List<string>();

        /// <summary>
        /// Последний выданный идентификатор для исключения повторения на стыке кругов.
        /// </summary>
        public string LastPickedId;
    }
}
