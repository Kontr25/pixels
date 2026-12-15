using System;
using System.Collections.Generic;

namespace Game.Economy
{
    /// <summary>
    /// Чистые правила доступности ингредиентов для покупки в магазине ресурсов
    /// с учётом цены, текущего биома и дня кампании, а также сюжетных открытий.
    /// </summary>
    public static class IngredientAvailabilityRules
    {
        /// <summary>
        /// Проверяет, доступен ли указанный ингредиент для покупки в магазине на текущей позиции кампании.
        /// Индексы биома и дня передаются 0-based (как в прогрессии) и переводятся в 1-based для сравнения с конфигом.
        /// </summary>
        public static bool IsAvailableInShop(
            IngredientDefinition definition,
            int currentBiomeIndex,
            int currentDayIndex,
            InventorySection inventory)
        {
            if (definition == null || string.IsNullOrWhiteSpace(definition.Id))
                return false;

            if (definition.CoinsCost < 0 || definition.LustCost < 0 || !definition.HasSellablePrice)
                return false;

            switch (definition.AvailabilityMode)
            {
                case IngredientAvailabilityMode.Always:
                    return true;

                case IngredientAvailabilityMode.FromBiomeDay:
                    var biomeNumber = Math.Max(0, currentBiomeIndex) + 1;
                    var dayNumber = Math.Max(0, currentDayIndex) + 1;
                    return biomeNumber > definition.UnlockBiomeNumber
                        || (biomeNumber == definition.UnlockBiomeNumber && dayNumber >= definition.UnlockDayNumber);

                case IngredientAvailabilityMode.StoryOnly:
                    return inventory != null && inventory.IsUnlockedForShop(definition.Id);

                default:
                    return false;
            }
        }

        /// <summary>
        /// Возвращает список ингредиентов из каталога, доступных для покупки на текущей позиции кампании.
        /// </summary>
        public static List<IngredientDefinition> GetAvailableIngredients(
            IngredientCatalog catalog,
            int currentBiomeIndex,
            int currentDayIndex,
            InventorySection inventory)
        {
            var available = new List<IngredientDefinition>();

            if (catalog == null)
                return available;

            var all = catalog.Ingredients;

            for (var index = 0; index < all.Count; index++)
            {
                var definition = all[index];

                if (IsAvailableInShop(definition, currentBiomeIndex, currentDayIndex, inventory))
                    available.Add(definition);
            }

            return available;
        }
    }
}
