using System.Collections.Generic;
using System.Text.RegularExpressions;
using Game.Economy;
using Game.Entry;
using Game.Host;
using Game.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Node03.Tests
{
    /// <summary>
    /// Временные EditMode-проверки Узла 03 для склада, корзины, доступности ингредиентов,
    /// программного API, точки экономии ресурса и инвариантов Inv-1, Inv-3, Inv-4, Inv-5, Inv-8.
    /// </summary>
    public sealed class EconomyInventoryAndCartTests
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
        /// Проверяет Inv-1: неотрицательность остатков, отклонение отрицательных операций и зажим к int.MaxValue.
        /// </summary>
        [Test]
        public void InventorySection_Inv1_ClampsAndRejectsNegativeOperations()
        {
            var inventory = new InventorySection();
            Assert.IsTrue(inventory.TryAdd("ing_leather", 3));
            Assert.AreEqual(3, inventory.CountOf("ing_leather"));

            LogAssert.Expect(LogType.Warning, new Regex("отрицательное"));
            Assert.IsFalse(inventory.TryAdd("ing_leather", -5));
            Assert.AreEqual(3, inventory.CountOf("ing_leather"));

            LogAssert.Expect(LogType.Warning, new Regex("отрицательное"));
            Assert.IsFalse(inventory.TryTake("ing_leather", -1));
            Assert.AreEqual(3, inventory.CountOf("ing_leather"));

            Assert.IsFalse(inventory.TryTake("ing_leather", 4));
            Assert.AreEqual(3, inventory.CountOf("ing_leather"));

            LogAssert.Expect(LogType.Warning, new Regex("переполнение"));
            Assert.IsFalse(inventory.TryAdd("ing_leather", int.MaxValue));
            Assert.AreEqual(3, inventory.CountOf("ing_leather"));

            LogAssert.Expect(LogType.Warning, new Regex("зажат к int.MaxValue"));
            var added = inventory.AddClamped("ing_leather", int.MaxValue);
            Assert.AreEqual(int.MaxValue - 3, added);
            Assert.AreEqual(int.MaxValue, inventory.CountOf("ing_leather"));
        }

        /// <summary>
        /// Проверяет Inv-3 и режимы доступности: Always, FromBiomeDay, StoryOnly и непродажность StoryOnly с ценой 0.
        /// </summary>
        [Test]
        public void AvailabilityRules_Inv3_RespectsModesBiomeDayAndZeroPriceStoryOnly()
        {
            var catalog = CreateCatalog(
                new IngredientDefinition("ing_basic", 10, 0, IngredientAvailabilityMode.Always),
                new IngredientDefinition("ing_biome2", 15, 1, IngredientAvailabilityMode.FromBiomeDay, 2, 2),
                new IngredientDefinition("ing_story_paid", 0, 5, IngredientAvailabilityMode.StoryOnly),
                new IngredientDefinition("ing_story_free", 0, 0, IngredientAvailabilityMode.StoryOnly),
                new IngredientDefinition("ing_bad_zero", 0, 0, IngredientAvailabilityMode.Always));

            var problems = new List<string>();
            catalog.CollectProblems(null, problems);
            Assert.AreEqual(1, problems.Count);
            Assert.IsTrue(problems[0].Contains("ing_bad_zero"));

            var inventory = new InventorySection();
            Assert.IsTrue(IngredientAvailabilityRules.IsAvailableInShop(catalog.FindById("ing_basic"), 0, 0, inventory));
            Assert.IsFalse(IngredientAvailabilityRules.IsAvailableInShop(catalog.FindById("ing_biome2"), 1, 0, inventory));
            Assert.IsTrue(IngredientAvailabilityRules.IsAvailableInShop(catalog.FindById("ing_biome2"), 1, 1, inventory));
            Assert.IsTrue(IngredientAvailabilityRules.IsAvailableInShop(catalog.FindById("ing_biome2"), 2, 0, inventory));

            Assert.IsFalse(IngredientAvailabilityRules.IsAvailableInShop(catalog.FindById("ing_story_paid"), 0, 0, inventory));
            inventory.UnlockIngredientForShop("ing_story_paid");
            Assert.IsTrue(IngredientAvailabilityRules.IsAvailableInShop(catalog.FindById("ing_story_paid"), 0, 0, inventory));

            inventory.UnlockIngredientForShop("ing_story_free");
            Assert.IsFalse(IngredientAvailabilityRules.IsAvailableInShop(catalog.FindById("ing_story_free"), 0, 0, inventory));
        }

        /// <summary>
        /// Проверяет Inv-4: атомарность покупки корзины, автосохранение и защиту от переполнения int в корзине.
        /// </summary>
        [Test]
        public void ShoppingCartAndPurchase_Inv4_AtomicAndOverflowProtected()
        {
            var catalog = CreateCatalog(
                new IngredientDefinition("ing_a", 10, 2, IngredientAvailabilityMode.Always),
                new IngredientDefinition("ing_huge", int.MaxValue / 2 + 10, 0, IngredientAvailabilityMode.Always));
            var config = CreateEconomyConfig(null, false, new CurrencyExchangeRate(10, 1), new CurrencyExchangeRate(1, 5));
            var host = CreateHost(50, 10, config, out var storage);
            var controller = new ResourceShopController(host, catalog, config);

            try
            {
                var inventory = host.ReadSection<InventorySection, InventorySection>(s => s);
                Assert.IsTrue(controller.Cart.TrySetQuantity("ing_huge", 1, catalog, inventory, 0, 0));
                Assert.IsFalse(controller.Cart.TryIncrement("ing_huge", catalog, inventory, 0, 0));
                Assert.AreEqual(1, controller.Cart.QuantityOf("ing_huge"));

                controller.Cart.Clear();
                Assert.IsTrue(controller.Cart.TrySetQuantity("ing_a", 6, catalog, inventory, 0, 0));
                Assert.IsFalse(controller.TryPurchaseCart());
                Assert.AreEqual(50, host.Coins);
                Assert.AreEqual(10, host.Lust);
                Assert.AreEqual(0, inventory.CountOf("ing_a"));
                Assert.AreEqual(0, storage.AutosaveWriteCount);

                Assert.IsTrue(controller.Cart.TrySetQuantity("ing_a", 3, catalog, inventory, 0, 0));
                Assert.IsTrue(controller.TryPurchaseCart());
                Assert.AreEqual(20, host.Coins);
                Assert.AreEqual(4, host.Lust);
                Assert.AreEqual(3, inventory.CountOf("ing_a"));
                Assert.IsTrue(controller.Cart.IsEmpty);
                Assert.AreEqual(1, storage.AutosaveWriteCount);
            }
            finally
            {
                controller.Dispose();
            }
        }

        /// <summary>
        /// Проверяет Inv-5: списание TakeUpTo при нехватке внутри GameHost.ChangeTogether списывает до 0 с предупреждением
        /// и не выставляет SavesBlocked = true.
        /// </summary>
        [Test]
        public void InventoryTakeUpTo_Inv5_ClampsToZeroWithoutExceptionOrSavesBlocked()
        {
            var config = CreateEconomyConfig(
                new[] { new IngredientAmount("ing_a", 1) },
                false,
                new CurrencyExchangeRate(10, 1),
                new CurrencyExchangeRate(1, 5));
            var host = CreateHost(100, 10, config, out _);

            LogAssert.Expect(LogType.Warning, new Regex("остаток списан до 0"));
            var taken = 0;
            host.ChangeTogether(() =>
            {
                taken = host.ChangeSection<InventorySection, int>(section => section.TakeUpTo("ing_a", 5));
            });

            Assert.AreEqual(1, taken);
            Assert.AreEqual(0, host.ReadSection<InventorySection, int>(section => section.CountOf("ing_a")));
            Assert.IsFalse(host.SavesBlocked);
        }

        /// <summary>
        /// Проверяет Inv-8: старый сейв без секции economy_inventory, сохранение неизвестных ключей
        /// и восстановление битого снимка с предупреждениями.
        /// </summary>
        [Test]
        public void InventorySection_Inv8_HandlesOldSaveUnknownKeysAndCorruptedPayload()
        {
            var starting = CreateAsset<PlayerStartingDataAsset>();
            starting.Configure(100, 10);
            var config = CreateEconomyConfig(
                new[] { new IngredientAmount("ing_start", 4) },
                true,
                new CurrencyExchangeRate(10, 1),
                new CurrencyExchangeRate(1, 5));
            var state = new PlayerState(starting);
            var section = new InventorySection(config.CreateStartingSnapshot());
            state.Attach(section);

            var oldSaveSnapshot = new PlayerStateSnapshot { Coins = 77, Lust = 3 };
            state.Restore(oldSaveSnapshot);
            Assert.AreEqual(4, section.CountOf("ing_start"));
            Assert.IsTrue(section.IsCurrencyExchangeUnlocked);

            var corrupted = new InventorySnapshot
            {
                IsCurrencyExchangeUnlocked = false,
                Items = new List<InventoryItemSnapshot>
                {
                    new InventoryItemSnapshot { IngredientId = "", Count = 5 },
                    new InventoryItemSnapshot { IngredientId = "ing_legacy_removed", Count = 7 },
                    new InventoryItemSnapshot { IngredientId = "ing_legacy_removed", Count = 99 },
                    new InventoryItemSnapshot { IngredientId = "ing_neg", Count = -12 }
                },
                ShopUnlockedIngredientIds = new List<string> { "", "ing_secret", "ing_secret" }
            };

            LogAssert.Expect(LogType.Warning, new Regex("пустой ключ"));
            LogAssert.Expect(LogType.Warning, new Regex("дубликат"));
            LogAssert.Expect(LogType.Warning, new Regex("отрицательное"));
            LogAssert.Expect(LogType.Warning, new Regex("пустой ключ сюжетного"));
            LogAssert.Expect(LogType.Warning, new Regex("повторный ключ сюжетного"));
            section.ReadPayload(JsonUtility.ToJson(corrupted));

            Assert.AreEqual(7, section.CountOf("ing_legacy_removed"));
            Assert.AreEqual(0, section.CountOf("ing_neg"));
            Assert.IsTrue(section.IsUnlockedForShop("ing_secret"));
            Assert.IsFalse(section.IsCurrencyExchangeUnlocked);

            var roundTrip = new InventorySection(config.CreateStartingSnapshot());
            roundTrip.ReadPayload(section.WritePayload());
            Assert.AreEqual(7, roundTrip.CountOf("ing_legacy_removed"));
            Assert.IsTrue(roundTrip.IsUnlockedForShop("ing_secret"));
        }

        /// <summary>
        /// Проверяет независимость программного API выдачи на склад и открытия в магазине,
        /// а также точку модификатора экономии ресурса.
        /// </summary>
        [Test]
        public void ProgrammaticApiAndConsumptionCalculator_WorkIndependentlyAndWithRounding()
        {
            var catalog = CreateCatalog(
                new IngredientDefinition("ing_secret", 0, 4, IngredientAvailabilityMode.StoryOnly));
            var config = CreateEconomyConfig(null, false, new CurrencyExchangeRate(10, 1), new CurrencyExchangeRate(1, 5));
            var host = CreateHost(50, 10, config, out _);
            var controller = new ResourceShopController(host, catalog, config);

            try
            {
                var inventory = host.ReadSection<InventorySection, InventorySection>(s => s);
                Assert.IsTrue(controller.GrantIngredient("ing_secret", 2));
                Assert.AreEqual(2, inventory.CountOf("ing_secret"));
                Assert.IsFalse(inventory.IsUnlockedForShop("ing_secret"));

                Assert.IsTrue(controller.UnlockIngredientForShop("ing_secret"));
                Assert.IsTrue(inventory.IsUnlockedForShop("ing_secret"));
                Assert.AreEqual(2, inventory.CountOf("ing_secret"));

                Assert.IsTrue(controller.SetCurrencyExchangeUnlocked(true));
                Assert.IsTrue(inventory.IsCurrencyExchangeUnlocked);

                var recipe = new[] { new IngredientAmount("ing_secret", 3) };
                var full = ResourceConsumptionCalculator.CalculateConsumption(recipe, 1f);
                var halfUp = ResourceConsumptionCalculator.CalculateConsumption(recipe, 0.5f, ResourceRoundingMode.RoundUp);
                var halfDown = ResourceConsumptionCalculator.CalculateConsumption(recipe, 0.5f, ResourceRoundingMode.RoundDown);
                var zero = ResourceConsumptionCalculator.CalculateConsumption(recipe, 0f);

                Assert.AreEqual(3, full[0].Amount);
                Assert.AreEqual(2, halfUp[0].Amount);
                Assert.AreEqual(1, halfDown[0].Amount);
                Assert.AreEqual(0, zero.Count);
            }
            finally
            {
                controller.Dispose();
            }
        }

        /// <summary>
        /// Создаёт временный каталог ингредиентов.
        /// </summary>
        private IngredientCatalog CreateCatalog(params IngredientDefinition[] definitions)
        {
            var catalog = CreateAsset<IngredientCatalog>();
            catalog.Configure(definitions);
            return catalog;
        }

        /// <summary>
        /// Создаёт временный конфиг экономики.
        /// </summary>
        private EconomyConfig CreateEconomyConfig(
            IEnumerable<IngredientAmount> starting,
            bool exchangeDefault,
            CurrencyExchangeRate buyLust,
            CurrencyExchangeRate sellLust,
            bool consumeOnFail = false)
        {
            var config = CreateAsset<EconomyConfig>();
            config.Configure(starting, exchangeDefault, buyLust, sellLust, consumeOnFail);
            return config;
        }

        /// <summary>
        /// Создаёт хозяина в стадии рабочего дня с подключённой секцией склада.
        /// </summary>
        private GameHost CreateHost(
            int coins,
            int lust,
            EconomyConfig config,
            out Node03MemoryStorage storage)
        {
            var starting = CreateAsset<PlayerStartingDataAsset>();
            starting.Configure(coins, lust);
            storage = new Node03MemoryStorage();
            var host = new GameHost(new Node03FakeScenePlayer(), starting, storage);
            host.AttachSection(new InventorySection(config.CreateStartingSnapshot()));
            host.StartNewGame();
            host.EnterShopDay();
            return host;
        }

        /// <summary>
        /// Создаёт временный ScriptableObject и ставит его на удаление в TearDown.
        /// </summary>
        private T CreateAsset<T>() where T : ScriptableObject
        {
            var instance = ScriptableObject.CreateInstance<T>();
            _created.Add(instance);
            return instance;
        }
    }
}
