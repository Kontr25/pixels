using System.Collections.Generic;
using Game.Economy;
using Game.Entry;
using Game.Host;
using Game.Player;
using NUnit.Framework;
using UnityEngine;

namespace Game.Node03.Tests
{
    /// <summary>
    /// Временные EditMode-проверки Узла 03 для обмена валют, анти-арбитража, расчёта тупика
    /// и предзаполнения корзины (Inv-2, Inv-4, Inv-7).
    /// </summary>
    public sealed class CurrencyExchangeAndDeadlockTests
    {
        /// <summary>
        /// Временные ScriptableObject для освобождения после каждого теста.
        /// </summary>
        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        /// <summary>
        /// Освобождает временные объекты после каждого теста.
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            for (var index = 0; index < _created.Count; index++)
                if (_created[index] != null)
                    UnityEngine.Object.DestroyImmediate(_created[index]);

            _created.Clear();
        }

        /// <summary>
        /// Проверяет Inv-2: отклонение арбитражного курса и пропуск безубыточного или с комиссией.
        /// </summary>
        [Test]
        public void CurrencyExchange_Inv2_RejectsArbitrageAndAcceptsValidRates()
        {
            var buyArbitrage = new CurrencyExchangeRate(5, 1);
            var sellArbitrage = new CurrencyExchangeRate(1, 6);
            Assert.IsFalse(CurrencyExchangeRules.IsAntiArbitrageValid(buyArbitrage, sellArbitrage));

            var badConfig = CreateAsset<EconomyConfig>();
            badConfig.Configure(null, true, buyArbitrage, sellArbitrage, false);
            var problems = new List<string>();
            badConfig.CollectProblems(null, null, problems);
            Assert.IsTrue(problems.Count >= 1);
            Assert.IsTrue(problems[0].Contains("арбитраж"));

            Assert.IsTrue(CurrencyExchangeRules.IsAntiArbitrageValid(
                new CurrencyExchangeRate(10, 1),
                new CurrencyExchangeRate(1, 10)));
            Assert.IsTrue(CurrencyExchangeRules.IsAntiArbitrageValid(
                new CurrencyExchangeRate(10, 1),
                new CurrencyExchangeRate(1, 5)));
            Assert.IsFalse(CurrencyExchangeRules.IsAntiArbitrageValid(
                new CurrencyExchangeRate(0, 1),
                new CurrencyExchangeRate(1, 5)));
        }

        /// <summary>
        /// Проверяет Inv-4 для обмена валют: проверка открытости, нехватки, переполнения int и автосохранения.
        /// </summary>
        [Test]
        public void CurrencyExchange_Inv4_AtomicOverflowSafeAndWritesAutosave()
        {
            var config = CreateAsset<EconomyConfig>();
            config.Configure(null, false, new CurrencyExchangeRate(10, 1), new CurrencyExchangeRate(1, 5), false);
            var catalog = CreateAsset<IngredientCatalog>();
            catalog.Configure(null);

            var starting = CreateAsset<PlayerStartingDataAsset>();
            starting.Configure(25, 2);
            var storage = new Node03MemoryStorage();
            var host = new GameHost(new Node03FakeScenePlayer(), starting, storage);
            host.AttachSection(new InventorySection(config.CreateStartingSnapshot()));
            host.StartNewGame();
            host.EnterShopDay();

            var inventory = host.ReadSection<InventorySection, InventorySection>(s => s);
            Assert.IsFalse(CurrencyExchangeRules.TryCalculateExchange(
                config, inventory, CurrencyExchangeDirection.CoinsToLust, 1, 25, 2, out _, out _));

            var controller = new ResourceShopController(host, catalog, config);

            try
            {
                controller.SetCurrencyExchangeUnlocked(true, writeAutosave: false);
                Assert.IsFalse(CurrencyExchangeRules.TryCalculateExchange(
                    config, inventory, CurrencyExchangeDirection.CoinsToLust, 3, 25, 2, out _, out _));
                Assert.IsFalse(CurrencyExchangeRules.TryCalculateExchange(
                    config, inventory, CurrencyExchangeDirection.CoinsToLust, 1, 25, int.MaxValue, out _, out _));

                Assert.IsTrue(controller.TryPerformExchange());
                Assert.AreEqual(15, host.Coins);
                Assert.AreEqual(3, host.Lust);
                Assert.AreEqual(1, storage.AutosaveWriteCount);
            }
            finally
            {
                controller.Dispose();
            }
        }

        /// <summary>
        /// Проверяет Inv-7: точный расчёт тупика с учётом закрытого/открытого обмена, целых порций и закрытых ингредиентов.
        /// </summary>
        [Test]
        public void Deadlock_Inv7_RespectsExchangeFlagWholePortionsAndLockedIngredients()
        {
            var catalog = CreateAsset<IngredientCatalog>();
            catalog.Configure(new[]
            {
                new IngredientDefinition("ing_coin", 10, 0, IngredientAvailabilityMode.Always),
                new IngredientDefinition("ing_lust", 0, 2, IngredientAvailabilityMode.Always),
                new IngredientDefinition("ing_locked", 5, 0, IngredientAvailabilityMode.StoryOnly)
            });

            var config = CreateAsset<EconomyConfig>();
            config.Configure(null, false, new CurrencyExchangeRate(10, 1), new CurrencyExchangeRate(1, 5), false);

            var inventory = new InventorySection(config.CreateStartingSnapshot());
            var lustRecipe = new IReadOnlyList<IngredientAmount>[]
            {
                new[] { new IngredientAmount("ing_lust", 1) }
            };

            Assert.IsTrue(RecipeEconomyRules.IsNoResourcesDeadlock(
                lustRecipe, catalog, config, inventory, 0, 0, playerCoins: 20, playerLust: 0));

            inventory.SetCurrencyExchangeUnlocked(true);
            Assert.IsFalse(RecipeEconomyRules.IsNoResourcesDeadlock(
                lustRecipe, catalog, config, inventory, 0, 0, playerCoins: 20, playerLust: 0));

            Assert.IsTrue(RecipeEconomyRules.IsNoResourcesDeadlock(
                lustRecipe, catalog, config, inventory, 0, 0, playerCoins: 19, playerLust: 0));

            var lockedRecipe = new IReadOnlyList<IngredientAmount>[]
            {
                new[] { new IngredientAmount("ing_locked", 1) }
            };
            Assert.IsTrue(RecipeEconomyRules.IsNoResourcesDeadlock(
                lockedRecipe, catalog, config, inventory, 0, 0, playerCoins: 1000, playerLust: 100));

            inventory.AddClamped("ing_locked", 1);
            Assert.IsFalse(RecipeEconomyRules.IsNoResourcesDeadlock(
                lockedRecipe, catalog, config, inventory, 0, 0, playerCoins: 0, playerLust: 0));
        }

        /// <summary>
        /// Проверяет предзаполнение корзины: доступные недостающие кладутся в корзину,
        /// а закрытые/непродажные пропускаются и возвращаются в списке недоступных.
        /// </summary>
        [Test]
        public void PrefillCartForRecipe_AddsAvailableMissingAndSkipsLockedIngredients()
        {
            var catalog = CreateAsset<IngredientCatalog>();
            catalog.Configure(new[]
            {
                new IngredientDefinition("ing_open", 10, 0, IngredientAvailabilityMode.Always),
                new IngredientDefinition("ing_story", 0, 3, IngredientAvailabilityMode.StoryOnly),
                new IngredientDefinition("ing_future", 5, 0, IngredientAvailabilityMode.FromBiomeDay, 2, 1)
            });
            var inventory = new InventorySection();
            inventory.TryAdd("ing_open", 1);

            var recipe = new[]
            {
                new IngredientAmount("ing_open", 3),
                new IngredientAmount("ing_story", 2),
                new IngredientAmount("ing_future", 1)
            };
            var cart = new ShoppingCart();
            var unavailable = RecipeEconomyRules.PrefillCartForRecipe(cart, recipe, catalog, inventory, 0, 0);

            Assert.AreEqual(2, cart.QuantityOf("ing_open"));
            Assert.AreEqual(0, cart.QuantityOf("ing_story"));
            Assert.AreEqual(0, cart.QuantityOf("ing_future"));
            Assert.AreEqual(2, unavailable.Count);
            Assert.AreEqual("ing_story", unavailable[0].IngredientId);
            Assert.AreEqual(2, unavailable[0].Amount);
            Assert.AreEqual("ing_future", unavailable[1].IngredientId);
            Assert.AreEqual(1, unavailable[1].Amount);
        }

        /// <summary>
        /// Создаёт временный ScriptableObject и регистрирует его на удаление в TearDown.
        /// </summary>
        private T CreateAsset<T>() where T : ScriptableObject
        {
            var instance = ScriptableObject.CreateInstance<T>();
            _created.Add(instance);
            return instance;
        }
    }
}
