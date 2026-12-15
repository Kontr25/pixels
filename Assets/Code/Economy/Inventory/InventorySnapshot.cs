using System;
using System.Collections.Generic;

namespace Game.Economy
{
    /// <summary>
    /// Плоский снимок сохраняемой секции склада: остатки ингредиентов,
    /// сюжетно открытые для покупки ключи и признак открытости обмена валют.
    /// </summary>
    [Serializable]
    public sealed class InventorySnapshot
    {
        /// <summary>
        /// Текущие остатки ингредиентов на складе.
        /// </summary>
        public List<InventoryItemSnapshot> Items = new List<InventoryItemSnapshot>();

        /// <summary>
        /// Идентификаторы ингредиентов, открытых сюжетом для покупки в магазине.
        /// </summary>
        public List<string> ShopUnlockedIngredientIds = new List<string>();

        /// <summary>
        /// Открыт ли игроку обмен валют.
        /// </summary>
        public bool IsCurrencyExchangeUnlocked;
    }
}
