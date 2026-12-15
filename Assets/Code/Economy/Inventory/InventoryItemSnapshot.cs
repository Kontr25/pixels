using System;

namespace Game.Economy
{
    /// <summary>
    /// Одна сохраняемая строка остатка ингредиента на складе игрока.
    /// Имена полей являются частью формата сохранения и не подлежат переименованию.
    /// </summary>
    [Serializable]
    public sealed class InventoryItemSnapshot
    {
        /// <summary>
        /// Идентификатор ингредиента.
        /// </summary>
        public string IngredientId;

        /// <summary>
        /// Количество штук на складе (не меньше нуля).
        /// </summary>
        public int Count;
    }
}
