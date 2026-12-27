using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using Game.Economy;
using Game.Entry;
using Game.Host;
using Game.Shop;
using Game.ShopView;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace Game.Node04.Tests
{
    /// <summary>Временные проверки границ обслуживания на данных в памяти.</summary>
    public sealed class ServiceArchitectureTests
    {
        /// <summary>Проверяет блокировку ошибочного выбора и один итог без экрана.</summary>
        [Test]
        public void SessionWithoutView()
        {
            using var data = new Node04Fixture();
            var session = new ServiceSession(data.Order, data.RegularGuest, data.Campaign);
            var events = 0;
            session.StateChanged += () => events++;
            session.CompleteDialog(false);
            session.SelectHypothesis(0);
            session.ConfirmHypothesis();
            Assert.IsTrue(session.IsHypothesisRejected(0));
            Assert.IsFalse(session.CanConfirmHypothesis);
            session.SelectHypothesis(0);
            Assert.AreEqual(3, events);
            session.SelectHypothesis(1);
            session.SelectHypothesis(2);
            session.ConfirmHypothesis();
            session.SelectProduct(0);
            Assert.IsTrue(session.IsProductRejected(0));
            Assert.IsFalse(session.CanSelectProduct(0));
            session.SelectProduct(2);
            session.CompleteCraft(CraftOutcomeKind.Succeeded);
            var result = session.Outcome;
            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(100 * data.Campaign.PriorityRewardMultiplier, result.CoinsDelta);
            Assert.IsFalse(session.CanTimeout);
            Assert.IsFalse(session.FailByTimeout());
            session.CompleteReaction();
            var count = events;
            session.CompleteReaction();
            session.CompleteCraft(CraftOutcomeKind.Failed);
            Assert.AreSame(result, session.Outcome);
            Assert.IsTrue(session.IsTerminal);
            Assert.AreEqual(count, events);
        }

        /// <summary>Изменения списка вызывающего кода не меняют рецепт и итог.</summary>
        [Test]
        public void DetachedRecipes()
        {
            var list = new List<RecipeIngredient> { new RecipeIngredient("oil", 2) };
            var request = new CraftRequest("item", recipe: list);
            var craft = new CraftResult(CraftOutcomeKind.Succeeded, list);
            var outcome = new ServiceOutcome(ServiceResultKind.SuccessIdeal, "item", 1, 0,
                "", "", "", "", consumedIngredients: list);
            list.Clear();
            foreach (var values in new[] { request.Recipe, craft.ConsumedIngredients, outcome.ConsumedIngredients })
            {
                Assert.AreEqual(2, values[0].Amount);
                Assert.Throws<NotSupportedException>(() => ((IList<RecipeIngredient>)values).Clear());
            }
            Assert.IsEmpty(new CraftResult(CraftOutcomeKind.Cancelled, request.Recipe).ConsumedIngredients);
        }

        /// <summary>Проверяет защиту активной ветки и обновление представления списка после настройки.</summary>
        [Test]
        public void ProtectedContent()
        {
            using var data = new Node04Fixture();
            var items = data.Order.GetProductsFor(data.Order.Hypotheses[1]);
            Assert.Throws<NotSupportedException>(() => ((IList<OrderProductOption>)items).Clear());
            Assert.AreEqual(3, items.Count);
            var guests = data.GuestCatalog.Guests;
            data.GuestCatalog.Configure(new[] { data.RegularGuest });
            Assert.AreNotSame(guests, data.GuestCatalog.Guests);
            Assert.AreEqual(1, data.GuestCatalog.Guests.Count);
        }

        /// <summary>Восстановленная колода сохраняет остаток круга и последнего гостя.</summary>
        [Test]
        public void DeckAcrossSave()
        {
            var pool = new ShopNoRepeatSection();
            var random = new System.Random(5);
            var ids = new[] { "a", "b" };
            var first = pool.Draw("guest", ids, random);
            var copy = new ShopNoRepeatSection();
            copy.ReadPayload(pool.WritePayload());
            var second = copy.Draw("guest", ids, random);
            Assert.AreNotEqual(first, second);
            Assert.AreNotEqual(second, copy.Draw("guest", ids, random));
        }

        /// <summary>Проверяет первый вывод, смену источника и отписку от обоих показателей.</summary>
        [Test]
        public void HudRebindAndRelease()
        {
            Assert.IsFalse(Application.isPlaying);
            using var data = new Node04Fixture();
            var go = new GameObject("Проверка HUD", typeof(RectTransform));
            try
            {
                var hud = go.AddComponent<ShopHudView>();
                var mood = go.AddComponent<TextMeshProUGUI>();
                var clock = new GameObject("Время", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                clock.transform.SetParent(go.transform, false);
                Node04Fixture.SetField(hud, "_moodValueText", mood);
                Node04Fixture.SetField(hud, "_timerValueText", clock);
                var session = new ServiceSession(data.Order, data.RegularGuest, data.Campaign);
                var timer = new ServiceTimer(true, 20, 2);
                timer.Start();
                var source = new ServiceIndicators(session, timer);
                hud.BindService(source);
                hud.BindService(source);
                Assert.AreEqual("100%", mood.text);
                Assert.AreEqual("20", clock.text);
                session.CompleteDialog(false);
                session.SelectHypothesis(0);
                session.ConfirmHypothesis();
                Assert.AreEqual("75%", mood.text);
                timer.Tick(1);
                Assert.AreEqual("19", clock.text);
                var next = new ServiceTimer(true, 30, 2);
                next.Start();
                var other = new ServiceSession(data.Order, data.RegularGuest, data.Campaign);
                hud.BindService(new ServiceIndicators(other, next));
                timer.Tick(1);
                Assert.AreEqual("30", clock.text);
                Assert.IsNull(Read(session, "MoodChanged"));
                Assert.IsNull(Read(timer, "Changed"));
                hud.DisposeView();
                next.Tick(1);
                Assert.AreEqual("30", clock.text);
                Assert.IsNull(Read(other, "MoodChanged"));
                Assert.IsNull(Read(next, "Changed"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        /// <summary>Выход при выборе и таймаут следующего визита не оставляют старых обработчиков.</summary>
        [Test]
        public void CancelAndRestartOnSameScreen()
        {
            Assert.IsFalse(Application.isPlaying);
            using var data = new Node04Fixture(5f);
            using var host = new GameHost(new ControllableScenePlayer(), data.StartingData, new Node04MemoryStorage(),
                new InventorySection(data.EconomyConfig.CreateStartingSnapshot()));
            host.StartNewGame();
            host.EnterShopDay();
            using var shop = new ResourceShopController(host, data.IngredientCatalog, data.EconomyConfig);
            var controller = new ServiceController(host, data.IngredientCatalog, data.EconomyConfig, null, shop, new System.Random(1));
            var go = new GameObject("Временная панель");
            try
            {
                var view = go.AddComponent<ShopDayView>();
                Node04Fixture.SetField(view, "_dialogStub", go.AddComponent<DialogStubPanelView>());
                Node04Fixture.SetField(view, "_hypothesisPanel", go.AddComponent<HypothesisPanelView>());
                Node04Fixture.SetField(view, "_reactionStub", go.AddComponent<ReactionStubPanelView>());
                var visit = new PlannedVisit(data.RegularGuest, "skin_reg", data.Order);
                for (var index = 0; index < 2; index++)
                {
                    using var exit = new CancellationTokenSource();
                    var run = controller.RunVisitAsync(visit, data.Campaign, data.Biome, 0, data.Day1.DayId,
                        0, view, new ControllableCraftMode(), exit.Token);
                    ((Action)Read(view.DialogStub, "ContinueToHypothesesClicked"))();
                    Assert.AreEqual(1, ((Delegate)Read(view.HypothesisPanel, "SlotClicked")).GetInvocationList().Length);
                    if (index == 0)
                    {
                        exit.Cancel();
                        Assert.IsNull(run.GetAwaiter().GetResult());
                    }
                    else
                    {
                        var tick = (Action<float>)Read(view, "FrameTicked");
                        for (var step = 0; step < 100; step++)
                            tick(1f);
                        ((Action)Read(view.ReactionStub, "ContinueClicked"))();
                        Assert.AreEqual(ServiceResultKind.FailedTimeout, run.GetAwaiter().GetResult().ResultKind);
                    }
                    Assert.IsNull(Read(view, "FrameTicked"));
                    Assert.IsNull(Read(view.DialogStub, "ContinueToHypothesesClicked"));
                    Assert.IsNull(Read(view.HypothesisPanel, "SlotClicked"));
                    Assert.IsNull(Read(view.ReactionStub, "ContinueClicked"));
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        /// <summary>Проверяет конечный склад, внешнее изменение валют и выдачу без оплаты.</summary>
        [Test]
        public void PurchaseAndGrant()
        {
            using var data = new Node04Fixture();
            var inventory = new InventorySection(data.EconomyConfig.CreateStartingSnapshot());
            using var host = new GameHost(new ControllableScenePlayer(), data.StartingData, new Node04MemoryStorage(), inventory);
            host.StartNewGame();
            host.EnterShopDay();
            using var shop = new ResourceShopController(host, data.IngredientCatalog, data.EconomyConfig);
            shop.Open(0, 0);
            var results = new List<(int coins, int amount)>();
            shop.InventoryOrCurrenciesChanged += () => results.Add((host.Coins, inventory.CountOf("ing_herb")));
            Assert.IsTrue(shop.Cart.TryIncrement("ing_herb", data.IngredientCatalog, inventory, 0, 0));
            Assert.IsTrue(shop.TryPurchaseCart());
            Assert.AreEqual(1, results.Count);
            Assert.AreEqual((40, 5), results[0]);
            host.ApplyCurrenciesDelta(1, 0);
            Assert.AreEqual(41, host.Coins);
            Assert.IsTrue(shop.GrantIngredient("ing_herb", 1));
            Assert.AreEqual(2, results.Count);
            Assert.AreEqual((41, 6), results[1]);
        }

        /// <summary>Читает подписки для проверки их фактического удаления.</summary>
        private static object Read(object target, string name) =>
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    }
}
