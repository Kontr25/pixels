using System;
using System.Collections.Generic;

namespace Game.Economy
{
    /// <summary>
    /// Чистые правила проверки рецептов, предзаполнения и оплаты корзины,
    /// а также точного определения ресурсного тупика с учётом открытого обмена валют.
    /// </summary>
    public static class RecipeEconomyRules
    {
        /// <summary>
        /// Проверяет, достаточно ли на складе всех ингредиентов указанного рецепта.
        /// Пустой рецепт всегда обеспечен складом.
        /// </summary>
        public static bool HasIngredients(IReadOnlyList<IngredientAmount> recipe, InventorySection inventory)
        {
            if (recipe == null || recipe.Count == 0)
                return true;

            for (var index = 0; index < recipe.Count; index++)
            {
                var item = recipe[index];

                if (item == null || item.Amount <= 0)
                    continue;

                var inStock = inventory != null ? inventory.CountOf(item.IngredientId) : 0;

                if (inStock < item.Amount)
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Собирает список недостающих ингредиентов для указанного рецепта (только позиции с дефицитом больше нуля).
        /// </summary>
        public static List<IngredientAmount> CollectMissingIngredients(
            IReadOnlyList<IngredientAmount> recipe,
            InventorySection inventory)
        {
            var missing = new List<IngredientAmount>();

            if (recipe == null || recipe.Count == 0)
                return missing;

            for (var index = 0; index < recipe.Count; index++)
            {
                var item = recipe[index];

                if (item == null || item.Amount <= 0)
                    continue;

                var inStock = inventory != null ? inventory.CountOf(item.IngredientId) : 0;

                if (inStock < item.Amount)
                    missing.Add(new IngredientAmount(item.IngredientId, item.Amount - inStock));
            }

            return missing;
        }

        /// <summary>
        /// Проверяет возможность атомарной покупки всей корзины: корзина не пуста, все позиции доступны,
        /// валют хватает и итоговые остатки на складе не переполняют <see cref="int.MaxValue"/>.
        /// </summary>
        public static bool TryValidateCartPurchase(
            ShoppingCart cart,
            IngredientCatalog catalog,
            InventorySection inventory,
            int currentBiomeIndex,
            int currentDayIndex,
            int playerCoins,
            int playerLust,
            out int totalCoins,
            out int totalLust)
        {
            totalCoins = 0;
            totalLust = 0;

            if (cart == null || cart.IsEmpty || catalog == null || inventory == null)
                return false;

            if (playerCoins < 0 || playerLust < 0)
                return false;

            var items = cart.Items;

            for (var index = 0; index < items.Count; index++)
            {
                var item = items[index];

                if (item == null || item.Amount <= 0)
                    return false;

                if (!catalog.TryGetById(item.IngredientId, out var definition))
                    return false;

                if (!IngredientAvailabilityRules.IsAvailableInShop(definition, currentBiomeIndex, currentDayIndex, inventory))
                    return false;

                var inStock = inventory.CountOf(item.IngredientId);

                if ((long)inStock + item.Amount > int.MaxValue)
                    return false;
            }

            cart.ComputeTotals(catalog, out totalCoins, out totalLust, out var hasOverflow);

            if (hasOverflow)
                return false;

            return playerCoins >= totalCoins && playerLust >= totalLust;
        }

        /// <summary>
        /// Очищает корзину и предзаполняет её доступными к покупке недостающими ингредиентами для указанного рецепта.
        /// Возвращает список недостающих ингредиентов, которые закрыты или непродажны в магазине.
        /// </summary>
        public static List<IngredientAmount> PrefillCartForRecipe(
            ShoppingCart cart,
            IReadOnlyList<IngredientAmount> recipe,
            IngredientCatalog catalog,
            InventorySection inventory,
            int currentBiomeIndex,
            int currentDayIndex)
        {
            if (cart == null)
                throw new ArgumentNullException(nameof(cart));

            cart.Clear();
            var unavailableMissing = new List<IngredientAmount>();
            var missing = CollectMissingIngredients(recipe, inventory);

            for (var index = 0; index < missing.Count; index++)
            {
                var item = missing[index];
                var definition = catalog != null ? catalog.FindById(item.IngredientId) : null;
                var available = IngredientAvailabilityRules.IsAvailableInShop(
                    definition,
                    currentBiomeIndex,
                    currentDayIndex,
                    inventory);

                if (!available)
                {
                    unavailableMissing.Add(item);
                    continue;
                }

                cart.TrySetQuantity(
                    item.IngredientId,
                    item.Amount,
                    catalog,
                    inventory,
                    currentBiomeIndex,
                    currentDayIndex);
            }

            return unavailableMissing;
        }

        /// <summary>
        /// Определяет, находится ли игрок в ресурсном тупике на этапе выбора товара:
        /// ни один не отброшенный рецепт нельзя собрать со склада и ни для одного нельзя докупить недостающее
        /// за текущие валюты (с учётом открытости ингредиентов и открытого обмена валют).
        /// </summary>
        public static bool IsNoResourcesDeadlock(
            IReadOnlyList<IReadOnlyList<IngredientAmount>> nonRejectedRecipes,
            IngredientCatalog catalog,
            EconomyConfig config,
            InventorySection inventory,
            int currentBiomeIndex,
            int currentDayIndex,
            int playerCoins,
            int playerLust)
        {
            if (nonRejectedRecipes == null || nonRejectedRecipes.Count == 0)
                return false;

            for (var index = 0; index < nonRejectedRecipes.Count; index++)
            {
                if (CanCraftOrBuyRecipe(
                    nonRejectedRecipes[index],
                    catalog,
                    config,
                    inventory,
                    currentBiomeIndex,
                    currentDayIndex,
                    playerCoins,
                    playerLust))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Проверяет, достижим ли один рецепт со склада либо докупкой недостающих ингредиентов (с учётом открытого обмена).
        /// </summary>
        public static bool CanCraftOrBuyRecipe(
            IReadOnlyList<IngredientAmount> recipe,
            IngredientCatalog catalog,
            EconomyConfig config,
            InventorySection inventory,
            int currentBiomeIndex,
            int currentDayIndex,
            int playerCoins,
            int playerLust)
        {
            if (HasIngredients(recipe, inventory))
                return true;

            if (catalog == null || inventory == null || playerCoins < 0 || playerLust < 0)
                return false;

            var missing = CollectMissingIngredients(recipe, inventory);
            long needCoins = 0;
            long needLust = 0;

            for (var index = 0; index < missing.Count; index++)
            {
                var item = missing[index];

                if (!catalog.TryGetById(item.IngredientId, out var definition))
                    return false;

                if (!IngredientAvailabilityRules.IsAvailableInShop(definition, currentBiomeIndex, currentDayIndex, inventory))
                    return false;

                var inStock = inventory.CountOf(item.IngredientId);

                if ((long)inStock + item.Amount > int.MaxValue)
                    return false;

                needCoins += (long)definition.CoinsCost * item.Amount;
                needLust += (long)definition.LustCost * item.Amount;

                if (needCoins > int.MaxValue || needLust > int.MaxValue)
                    return false;
            }

            return CanAffordMissingWithExchange(needCoins, needLust, config, inventory, playerCoins, playerLust);
        }

        /// <summary>
        /// Проверяет, хватает ли игроку валют на покупку стоимостью <paramref name="needCoins"/> и <paramref name="needLust"/>
        /// напрямую или с использованием открытого обмена валют.
        /// </summary>
        public static bool CanAffordMissingWithExchange(
            long needCoins,
            long needLust,
            EconomyConfig config,
            InventorySection inventory,
            int playerCoins,
            int playerLust)
        {
            if (needCoins < 0 || needLust < 0 || needCoins > int.MaxValue || needLust > int.MaxValue)
                return false;

            if (playerCoins < 0 || playerLust < 0)
                return false;

            if (playerCoins >= needCoins && playerLust >= needLust)
                return true;

            if (config == null
                || inventory == null
                || !inventory.IsCurrencyExchangeUnlocked
                || !CurrencyExchangeRules.IsAntiArbitrageValid(config.BuyLustRate, config.SellLustRate))
            {
                return false;
            }

            if (playerCoins >= needCoins && playerLust < needLust)
                return CanCoverDeficit(
                    needLust - playerLust,
                    playerCoins - needCoins,
                    playerLust,
                    config.BuyLustRate);

            if (playerLust >= needLust && playerCoins < needCoins)
                return CanCoverDeficit(
                    needCoins - playerCoins,
                    playerLust - needLust,
                    playerCoins,
                    config.SellLustRate);

            return false;
        }

        /// <summary>
        /// Проверяет, можно ли покрыть нехватку целевой валюты за счёт свободного остатка исходной валюты по курсу.
        /// </summary>
        private static bool CanCoverDeficit(
            long targetDeficit,
            long spareSource,
            int currentTarget,
            CurrencyExchangeRate rate)
        {
            if (!rate.IsValid || targetDeficit <= 0 || spareSource <= 0)
                return false;

            var portions = (targetDeficit + rate.ReceiveAmount - 1L) / rate.ReceiveAmount;
            var giveTotal = portions * rate.GiveAmount;
            var receiveTotal = portions * rate.ReceiveAmount;

            if (giveTotal > spareSource || giveTotal > int.MaxValue || receiveTotal > int.MaxValue)
                return false;

            return (long)currentTarget + receiveTotal <= int.MaxValue;
        }
    }
}
