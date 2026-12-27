using System;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Game.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Node06.Tests
{
    /// <summary>Проверки прямой привязки и независимости записи от отображения.</summary>
    public sealed class ShopCurrencyTests
    {
        /// <summary>Снаружи видны только две цифры и событие.</summary>
        [Test]
        public void ReadOnlySurface()
        {
            var type = typeof(PlayerCurrencies);
            Assert.IsTrue(type.IsSealed);
            Assert.IsEmpty(type.GetConstructors());
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
            CollectionAssert.AreEquivalent(new[] { "Coins", "Lust" }, type.GetProperties(flags).Select(p => p.Name));
            Assert.IsTrue(type.GetProperties(flags).All(p => !p.CanWrite && p.PropertyType == typeof(int)));
            Assert.IsEmpty(type.GetFields(flags));
            Assert.AreEqual(typeof(Action<int, int>), type.GetEvents(flags).Single().EventHandlerType);
            CollectionAssert.AreEquivalent(new[] { "get_Coins", "get_Lust", "add_CurrenciesChanged",
                "remove_CurrenciesChanged" }, type.GetMethods(flags).Select(m => m.Name));
        }

        /// <summary>Проверяет отрисовку, сброс, восстановление, замену игрока и отписку до Prepare.</summary>
        [Test]
        public void RebindResetRestoreAndDestroy()
        {
            using var r = new ShopDayRig();
            var first = new PlayerState(r.Data.StartingData);
            var second = new PlayerState(r.Data.StartingData);
            first.ApplyCurrenciesDelta(5, 6);
            var snapshot = first.TakeSnapshot();
            r.Hud.BindCurrencies(first.Currencies);
            Check(r, 105, 26);
            r.Coins.text = "";
            r.Hud.BindCurrencies(first.Currencies);
            Check(r, 105, 26);
            Assert.AreEqual(1, Count(first));
            first.StartNewGame();
            Check(r, 100, 20);
            first.Restore(snapshot);
            Check(r, 105, 26);
            second.ApplyCurrenciesDelta(-100, -20);
            r.Hud.BindCurrencies(second.Currencies);
            Assert.Zero(Count(first));
            first.ApplyCurrenciesDelta(1, 1);
            Check(r, 0, 0);
            var updates = 0;
            void Observe(int coins, int lust) => updates++;
            second.Currencies.CurrenciesChanged += Observe;
            second.ApplyCurrenciesDelta(3, 5);
            Check(r, 3, 5);
            r.Hud.DisposeView();
            r.Hud.DisposeView();
            second.ApplyCurrenciesDelta(1, 1);
            Check(r, 3, 5);
            Assert.AreEqual(2, updates);
            second.Currencies.CurrenciesChanged -= Observe;
            Assert.Zero(Count(second));
            r.Hud.runInEditMode = true;
            r.Hud.BindCurrencies(second.Currencies);
            UnityEngine.Object.DestroyImmediate(r.Hud);
            Assert.Zero(Count(second));
        }

        /// <summary>Сопоставляет изменение валют, склад, отчёт и автосохранение двух одинаковых визитов.</summary>
        [Test]
        public void PurchaseExchangeWardrobeAndVisitWithAndWithoutHud()
        {
            using var visible = new ShopDayRig(3);
            using var hidden = new ShopDayRig(3, false);
            foreach (var r in new[] { visible, hidden })
            {
                r.Connect();
                r.Host.StartNewGame();
                r.Click("MorningContinueClicked");
                r.Click("ResourceShopClicked");
                var shop = r.Controller.ResourceShop;
                Assert.IsTrue(shop.Cart.TryIncrement("ing_oil", r.Data.IngredientCatalog, r.Inventory, 0, 0));
                Assert.IsTrue(shop.TryPurchaseCart());
                if (r == visible)
                    Check(r, 90, 20);
                shop.SetCurrencyExchangeUnlocked(true);
                Assert.IsTrue(shop.TryPerformExchange());
                r.Click("WardrobeClicked");
                Assert.IsFalse(shop.IsOpen);
                Assert.IsTrue(r.Controller.Wardrobe.TryPurchaseOutfit("h_out_1"));
                Assert.AreEqual(-50, r.Progress.TotalCoinsDelta);
                Assert.AreEqual(1, r.Progress.TotalLustDelta);
                var writes = r.Storage.AutoAttempts;
                r.Serve();
                Assert.IsFalse(r.Controller.Wardrobe.IsOpen);
                Assert.AreEqual(writes + 1, r.Storage.AutoAttempts);
                Assert.AreEqual(1, r.Progress.NextVisitIndex);
                Assert.AreEqual(1, r.Progress.ServedCount);
                Assert.AreEqual(5, r.Inventory.CountOf("ing_oil"));
                Assert.AreEqual(r.Host.Coins - 100, r.Progress.TotalCoinsDelta);
                Assert.AreEqual(r.Host.Lust - 20, r.Progress.TotalLustDelta);
            }

            Check(visible, visible.Host.Coins, visible.Host.Lust);
            Assert.AreEqual(visible.Host.Coins, hidden.Host.Coins);
            Assert.AreEqual(visible.Host.Lust, hidden.Host.Lust);
            Assert.AreEqual(visible.Storage.AutosaveJson, hidden.Storage.AutosaveJson);
        }

        /// <summary>Исключение метки диагностируется, но изменение и запись завершаются.</summary>
        [Test]
        public void BrokenLabelDoesNotBlockSave()
        {
            using var r = new ShopDayRig();
            r.Connect();
            r.Host.StartNewGame();
            r.Click("MorningContinueClicked");
            r.Coins.RegisterDirtyVerticesCallback(FailingBalanceLabel.OnDirty);
            try
            {
                LogAssert.Expect(LogType.Exception, new Regex("Сбой текста баланса"));
                r.Host.ApplyCurrenciesDelta(7, 0);
            }
            finally
            {
                r.Coins.UnregisterDirtyVerticesCallback(FailingBalanceLabel.OnDirty);
            }
            Assert.IsFalse(r.Host.SavesBlocked);
            Assert.AreEqual(107, PlayerSnapshotCheck.ParseAndCheck(r.Storage.AutosaveJson).Snapshot.Coins);
        }

        /// <summary>Проверяет обе подписанные метки.</summary>
        private static void Check(ShopDayRig r, int coins, int lust)
        {
            Assert.AreEqual(coins.ToString(), r.Coins.text);
            Assert.AreEqual(lust.ToString(), r.Lust.text);
        }

        /// <summary>Считает реальные подписки игрока.</summary>
        private static int Count(PlayerState player) =>
            (ShopDayRig.Read(player, "CurrenciesChanged") as Delegate)?.GetInvocationList().Length ?? 0;
    }
}
