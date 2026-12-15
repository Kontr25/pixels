using System;
using System.Collections.Generic;

namespace Game.Economy
{
    /// <summary>
    /// Временная корзина покупок текущей открытой сессии окна магазина ресурсов (не сохраняется).
    /// Хранит выбранные количества без дубликатов и вычисляет итоговую стоимость с защитой от переполнения.
    /// </summary>
    public sealed class ShoppingCart
    {
        /// <summary>
        /// Текущие строки корзины с положительным количеством.
        /// </summary>
        private readonly List<IngredientAmount> _items = new List<IngredientAmount>();

        /// <summary>
        /// Текущие строки корзины (только чтение).
        /// </summary>
        public IReadOnlyList<IngredientAmount> Items => _items;

        /// <summary>
        /// Пуста ли корзина.
        /// </summary>
        public bool IsEmpty => _items.Count == 0;

        /// <summary>
        /// Возвращает количество указанного ингредиента в корзине (ноль, если его нет).
        /// </summary>
        public int QuantityOf(string ingredientId)
        {
            var index = IndexOf(ingredientId);
            return index < 0 ? 0 : _items[index].Amount;
        }

        /// <summary>
        /// Полностью очищает корзину.
        /// </summary>
        public void Clear()
        {
            _items.Clear();
        }

        /// <summary>
        /// Увеличивает количество доступного ингредиента в корзине на единицу с проверкой доступности
        /// и отсутствия переполнения суммы корзины и итогового остатка на складе.
        /// </summary>
        public bool TryIncrement(
            string ingredientId,
            IngredientCatalog catalog,
            InventorySection inventory,
            int currentBiomeIndex,
            int currentDayIndex)
        {
            var current = QuantityOf(ingredientId);

            if (current == int.MaxValue)
                return false;

            return TrySetQuantity(ingredientId, current + 1, catalog, inventory, currentBiomeIndex, currentDayIndex);
        }

        /// <summary>
        /// Уменьшает количество указанного ингредиента в корзине на единицу; при достижении нуля удаляет строку.
        /// </summary>
        public bool TryDecrement(string ingredientId)
        {
            var index = IndexOf(ingredientId);

            if (index < 0)
                return false;

            var next = _items[index].Amount - 1;

            if (next <= 0)
                _items.RemoveAt(index);
            else
                _items[index] = new IngredientAmount(ingredientId, next);

            return true;
        }

        /// <summary>
        /// Задаёт точное количество ингредиента в корзине; ноль удаляет строку.
        /// При недоступности ингредиента или переполнении суммы/остатка возвращает ложь и не меняет корзину.
        /// </summary>
        public bool TrySetQuantity(
            string ingredientId,
            int quantity,
            IngredientCatalog catalog,
            InventorySection inventory,
            int currentBiomeIndex,
            int currentDayIndex)
        {
            if (string.IsNullOrWhiteSpace(ingredientId) || quantity < 0)
                return false;

            var index = IndexOf(ingredientId);

            if (quantity == 0)
            {
                if (index >= 0)
                    _items.RemoveAt(index);

                return true;
            }

            if (catalog == null || !catalog.TryGetById(ingredientId, out var definition))
                return false;

            if (!IngredientAvailabilityRules.IsAvailableInShop(definition, currentBiomeIndex, currentDayIndex, inventory))
                return false;

            var inStock = inventory != null ? inventory.CountOf(ingredientId) : 0;

            if ((long)inStock + quantity > int.MaxValue)
                return false;

            var previous = index >= 0 ? _items[index] : null;

            if (index >= 0)
                _items[index] = new IngredientAmount(ingredientId, quantity);
            else
                _items.Add(new IngredientAmount(ingredientId, quantity));

            ComputeTotals(catalog, out _, out _, out var hasOverflow);

            if (!hasOverflow)
                return true;

            if (index >= 0)
                _items[index] = previous;
            else
                _items.RemoveAt(_items.Count - 1);

            return false;
        }

        /// <summary>
        /// Проверяет, можно ли добавить ещё одну единицу указанного ингредиента в корзину без переполнения.
        /// </summary>
        public bool CanIncrement(
            string ingredientId,
            IngredientCatalog catalog,
            InventorySection inventory,
            int currentBiomeIndex,
            int currentDayIndex)
        {
            if (string.IsNullOrWhiteSpace(ingredientId) || catalog == null)
                return false;

            if (!catalog.TryGetById(ingredientId, out var definition))
                return false;

            if (!IngredientAvailabilityRules.IsAvailableInShop(definition, currentBiomeIndex, currentDayIndex, inventory))
                return false;

            var current = QuantityOf(ingredientId);

            if (current == int.MaxValue)
                return false;

            var inStock = inventory != null ? inventory.CountOf(ingredientId) : 0;

            if ((long)inStock + current + 1L > int.MaxValue)
                return false;

            ComputeTotals(catalog, out var totalCoins, out var totalLust, out var hasOverflow);

            if (hasOverflow)
                return false;

            return (long)totalCoins + definition.CoinsCost <= int.MaxValue
                && (long)totalLust + definition.LustCost <= int.MaxValue;
        }

        /// <summary>
        /// Вычисляет итоговую стоимость корзины в монетах и похоти через <see cref="long"/> с флагом переполнения.
        /// </summary>
        public void ComputeTotals(
            IngredientCatalog catalog,
            out int totalCoins,
            out int totalLust,
            out bool hasOverflow)
        {
            totalCoins = 0;
            totalLust = 0;
            hasOverflow = false;

            if (catalog == null || _items.Count == 0)
                return;

            long coinsSum = 0;
            long lustSum = 0;

            for (var index = 0; index < _items.Count; index++)
            {
                var item = _items[index];

                if (item == null || item.Amount <= 0)
                    continue;

                if (!catalog.TryGetById(item.IngredientId, out var definition))
                    continue;

                var lineCoins = (long)definition.CoinsCost * item.Amount;
                var lineLust = (long)definition.LustCost * item.Amount;

                if (lineCoins > int.MaxValue
                    || lineLust > int.MaxValue
                    || coinsSum + lineCoins > int.MaxValue
                    || lustSum + lineLust > int.MaxValue)
                {
                    hasOverflow = true;
                    totalCoins = int.MaxValue;
                    totalLust = int.MaxValue;
                    return;
                }

                coinsSum += lineCoins;
                lustSum += lineLust;
            }

            totalCoins = (int)coinsSum;
            totalLust = (int)lustSum;
        }

        /// <summary>
        /// Ищет индекс строки ингредиента в корзине.
        /// </summary>
        private int IndexOf(string ingredientId)
        {
            if (string.IsNullOrEmpty(ingredientId))
                return -1;

            for (var index = 0; index < _items.Count; index++)
                if (string.Equals(_items[index].IngredientId, ingredientId, StringComparison.Ordinal))
                    return index;

            return -1;
        }
    }
}
