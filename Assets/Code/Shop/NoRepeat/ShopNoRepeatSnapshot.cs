using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Вспомогательная обёртка списка колод для сериализации через <see cref="JsonUtility"/>.
    /// </summary>
    [Serializable]
    internal sealed class ShopNoRepeatSnapshot
    {
        /// <summary>
        /// Сериализуемый список состояний колод.
        /// </summary>
        public List<NoRepeatPoolState> Pools = new List<NoRepeatPoolState>();
    }
}
