using System;
using System.Collections.Generic;
using System.Reflection;
using Game.Entry;
using Game.Host;
using Game.Ids;
using Game.Player;
using Game.Shop;
using Game.ShopView;
using Game.Tools.Inspector;
using NUnit.Framework;
using StarterKit.Tooltips;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Node01.Tests
{
    /// <summary>
    /// Временные EditMode-тесты узла 01 на все инварианты Inv-1..Inv-8:
    /// каталог ключей, состояние игрока, колода без повторов, валидатор контента,
    /// сессия обслуживания и сквозной цикл дня с тестовыми проигрывателем сцен и крафтом.
    /// </summary>
    public sealed class Node01InvariantsTests
    {
        /// <summary>
        /// Список временных объектов Unity, создаваемых в тесте и уничтожаемых в TearDown.
        /// </summary>
        private readonly List<UnityEngine.Object> _createdObjects = new List<UnityEngine.Object>();

        /// <summary>
        /// Уничтожает все временные объекты Unity, созданные в рамках теста.
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            for (var index = _createdObjects.Count - 1; index >= 0; index--)
                if (_createdObjects[index] != null)
                    UnityEngine.Object.DestroyImmediate(_createdObjects[index]);

            _createdObjects.Clear();
        }

        /// <summary>
        /// Проверяет валидный каталог ключей, обнаружение дублей и отсутствующих ID через IdCheck,
        /// а также самопроверку таблицы полей инспектора IdFieldTable.
        /// </summary>
        [Test]
        public void IdCatalog_And_IdCheck_And_IdFieldTable_WorkCorrectly()
        {
            var validCatalog = CreateValidIdCatalog();
            var problems = new List<string>();
            validCatalog.CollectProblems(problems);
            Assert.IsEmpty(problems);

            var check = new IdCheck(validCatalog);
            check.Check(IdFieldKind.Guest, "orc", "test.guest");
            check.Check(IdFieldKind.Product, "missing_product", "test.product");
            Assert.IsTrue(check.HasProblems);
            Assert.AreEqual(1, check.Problems.Count);
            StringAssert.Contains("missing_product", check.Report());

            var brokenCatalog = Track(ScriptableObject.CreateInstance<IdCatalog>());
            brokenCatalog.name = "BrokenIds";
            brokenCatalog.Configure(
                new[]
                {
                    new IdCategory("Guests", new[] { "orc", "orc", "" }),
                    new IdCategory("Guests", new[] { "mermaid" })
                },
                new[]
                {
                    new IdFieldBinding(IdFieldKind.Guest, new[] { "Guests", "UnknownCat" })
                });
            var brokenProblems = new List<string>();
            brokenCatalog.CollectProblems(brokenProblems);
            Assert.IsTrue(brokenProblems.Count >= 5);

            var tableProblems = IdFieldTable.CollectProblems();
            Assert.IsEmpty(tableProblems, string.Join("; ", tableProblems));
        }

        /// <summary>
        /// Проверяет Inv-1: защита балансов монет и похоти от отрицательных значений,
        /// работа секций и сохранение неизвестных блоков снимка без потерь.
        /// </summary>
        [Test]
        public void PlayerState_ClampsCurrencies_And_PreservesUnknownSectionBlocks()
        {
            var starting = Track(ScriptableObject.CreateInstance<PlayerStartingDataAsset>());
            starting.Configure(50, 10);

            var state = new PlayerState(starting);
            var noRepeat = new ShopNoRepeatSection();
            state.Attach(noRepeat);

            Assert.Throws<ArgumentNullException>(() => state.Attach(null));
            Assert.Throws<InvalidOperationException>(() => state.Attach(new ShopNoRepeatSection()));

            var eventsFired = 0;
            state.CurrenciesChanged += (_, _) => eventsFired++;

            state.ApplyCurrenciesDelta(-120, -25);
            Assert.AreEqual(0, state.Coins);
            Assert.AreEqual(0, state.Lust);
            Assert.AreEqual(1, eventsFired);

            state.ApplyCurrenciesDelta(30, 15);
            Assert.AreEqual(30, state.Coins);
            Assert.AreEqual(15, state.Lust);

            var snapshot = state.TakeSnapshot();
            snapshot.Sections.Add(new PlayerSectionSnapshot { Key = "future_node_03", Payload = "{\"inv\":42}" });

            var restored = new PlayerState(starting);
            restored.Attach(new ShopNoRepeatSection());
            restored.Restore(snapshot);

            Assert.AreEqual(30, restored.Coins);
            Assert.AreEqual(15, restored.Lust);

            var secondSnapshot = restored.TakeSnapshot();
            var unknownBlock = secondSnapshot.Sections.Find(block => block.Key == "future_node_03");
            Assert.IsNotNull(unknownBlock);
            Assert.AreEqual("{\"inv\":42}", unknownBlock.Payload);

            restored.StartNewGame();
            Assert.AreEqual(50, restored.Coins);
            Assert.AreEqual(10, restored.Lust);
            Assert.IsNull(restored.TakeSnapshot().Sections.Find(block => block.Key == "future_node_03"));
        }

        /// <summary>
        /// Проверяет Inv-8: отсутствие повторов внутри круга, запрет совпадения на стыке кругов,
        /// пул из 1 элемента, добавление нового элемента посреди круга, удаление элемента и сериализацию секции.
        /// </summary>
        [Test]
        public void NoRepeatPool_And_Section_SatisfyAllRoundAndBoundaryInvariants()
        {
            var rng = new System.Random(12345);
            var pool = new NoRepeatPoolState { PoolKey = "test_pool" };
            var three = new[] { "a", "b", "c" };

            string previousLast = null;

            for (var round = 0; round < 20; round++)
            {
                var seenInRound = new HashSet<string>();

                for (var step = 0; step < three.Length; step++)
                {
                    var picked = NoRepeatPool.Draw(pool, three, rng);

                    if (step == 0 && previousLast != null)
                        Assert.AreNotEqual(previousLast, picked, "Первый элемент нового круга не должен совпадать с последним прошлого.");

                    Assert.IsTrue(seenInRound.Add(picked), "Внутри круга не должно быть повторов.");

                    if (step == three.Length - 1)
                        previousLast = picked;
                }
            }

            var singlePool = new NoRepeatPoolState { PoolKey = "single" };
            Assert.AreEqual("only", NoRepeatPool.Draw(singlePool, new[] { "only" }, rng));
            Assert.AreEqual("only", NoRepeatPool.Draw(singlePool, new[] { "only" }, rng));

            var dynamicPool = new NoRepeatPoolState { PoolKey = "dynamic" };
            var first = NoRepeatPool.Draw(dynamicPool, new[] { "x", "y" }, rng);
            var withNew = NoRepeatPool.Draw(dynamicPool, new[] { "x", "y", "z" }, rng);
            var third = NoRepeatPool.Draw(dynamicPool, new[] { "x", "y", "z" }, rng);
            Assert.AreEqual(3, new HashSet<string> { first, withNew, third }.Count);

            var afterRemoval = NoRepeatPool.Draw(dynamicPool, new[] { "x", "z" }, rng);
            Assert.AreNotEqual("y", afterRemoval);

            var section = new ShopNoRepeatSection();
            var drawn1 = section.Draw("guest_skins:orc", new[] { "orc_skin_1", "orc_skin_2" }, rng);
            var payload = section.WritePayload();

            var restoredSection = new ShopNoRepeatSection();
            restoredSection.ReadPayload(payload);
            var drawn2 = restoredSection.Draw("guest_skins:orc", new[] { "orc_skin_1", "orc_skin_2" }, rng);
            Assert.AreNotEqual(drawn1, drawn2);
        }

        /// <summary>
        /// Проверяет Inv-3: полный сбор всех ошибок контента до старта дня (без остановки на первой ошибке).
        /// </summary>
        [Test]
        public void ContentValidator_CollectsAllProblemsBeforeDayStart()
        {
            var idCatalog = CreateValidIdCatalog();
            var badProduct = CreateProduct("unregistered_prod");
            var badOrder = Track(ScriptableObject.CreateInstance<OrderAsset>());
            badOrder.name = "BadOrder";
            badOrder.Configure(
                "unregistered_order",
                string.Empty,
                false,
                0,
                0,
                0,
                0,
                Array.Empty<string>(),
                new[] { new OrderHypothesis("", DeductionOptionRole.Wrong) },
                new[] { new OrderProductOption(badProduct, DeductionOptionRole.Wrong, 10, 5) });

            var guest = Track(ScriptableObject.CreateInstance<GuestAsset>());
            guest.name = "BrokenGuest";
            guest.Configure(
                "orc",
                GuestClientType.Regular,
                new[] { badOrder },
                Array.Empty<string>());

            var guestCatalog = Track(ScriptableObject.CreateInstance<GuestCatalog>());
            guestCatalog.name = "Guests";
            guestCatalog.Configure(new[] { guest });

            var dayConfig = Track(ScriptableObject.CreateInstance<ShopDayConfig>());
            dayConfig.name = "BrokenDay";
            dayConfig.Configure(
                "bad_day",
                string.Empty,
                new[] { new DayVisitSlot("orc"), new DayVisitSlot("ghost_guest") },
                Array.Empty<string>(),
                Array.Empty<string>(),
                string.Empty,
                100,
                25,
                2f);

            var guestLooks = Track(ScriptableObject.CreateInstance<GuestLookCatalog>());
            guestLooks.name = "EmptyGuestLooks";
            var productLooks = Track(ScriptableObject.CreateInstance<ProductLookCatalog>());
            productLooks.name = "EmptyProductLooks";

            var problems = ShopContentLookValidator.Validate(idCatalog, guestCatalog, dayConfig, guestLooks, productLooks);
            Assert.IsTrue(problems.Count >= 7, "Валидатор должен собирать все ошибки за один проход: " + string.Join(" | ", problems));
        }

        /// <summary>
        /// Проверяет Inv-2 и Inv-4: 4 варианта гипотез, свободное переключение до подтверждения,
        /// блокировка отброшенных гипотез и товаров, Mood - 25, уход при Mood == 0,
        /// множитель x2 без двойного x4, округление AwayFromZero, провал крафта и отказ со штрафом.
        /// </summary>
        [Test]
        public void ServiceSession_CoversAllDeductionBranches_Mood_Rewards_And_Refusal()
        {
            var whip = CreateProduct("whip");
            var cuffs = CreateProduct("cuffs");
            var oil = CreateProduct("oil");

            var dayConfig = CreateDayConfig(100, 25, 1.5f);
            var guest = CreateGuest("orc", Array.Empty<OrderAsset>());

            var order = Track(ScriptableObject.CreateInstance<OrderAsset>());
            order.Configure(
                "order_1",
                string.Empty,
                true,
                15,
                5,
                10,
                3,
                Array.Empty<string>(),
                new[]
                {
                    new OrderHypothesis("h_wrong", DeductionOptionRole.Wrong),
                    new OrderHypothesis("h_acc", DeductionOptionRole.Acceptable),
                    new OrderHypothesis(
                        "h_prio",
                        DeductionOptionRole.Priority,
                        new[]
                        {
                            new OrderProductOption(cuffs, DeductionOptionRole.Wrong, 0, 0),
                            new OrderProductOption(oil, DeductionOptionRole.Priority, 15, 7)
                        }),
                    new OrderHypothesis("h_wrong2", DeductionOptionRole.Wrong)
                },
                new[]
                {
                    new OrderProductOption(whip, DeductionOptionRole.Acceptable, 15, 7),
                    new OrderProductOption(cuffs, DeductionOptionRole.Wrong, 0, 0)
                });

            var idealSession = new ServiceSession(order, guest, dayConfig, new System.Random(1));
            idealSession.CompleteDialog(false);
            Assert.AreEqual(ServicePhase.HypothesisSelection, idealSession.Phase);

            idealSession.SelectHypothesis(1);
            Assert.AreEqual(1, idealSession.SelectedHypothesisIndex);
            idealSession.SelectHypothesis(0);
            Assert.AreEqual(0, idealSession.SelectedHypothesisIndex);
            idealSession.ConfirmHypothesis();
            Assert.AreEqual(75, idealSession.Mood);
            Assert.AreEqual(-1, idealSession.SelectedHypothesisIndex);
            Assert.AreEqual(ServicePhase.HypothesisSelection, idealSession.Phase);

            idealSession.SelectHypothesis(0);
            Assert.AreEqual(-1, idealSession.SelectedHypothesisIndex, "Отброшенная гипотеза должна быть заблокирована.");

            idealSession.SelectHypothesis(2);
            idealSession.ConfirmHypothesis();
            Assert.AreEqual(ServicePhase.ProductSelection, idealSession.Phase);
            Assert.AreEqual(2, idealSession.ActiveProducts.Count);
            Assert.AreEqual("oil", idealSession.ActiveProducts[1].Product.Id);

            idealSession.SelectProduct(0);
            Assert.AreEqual(50, idealSession.Mood);
            idealSession.SelectProduct(0);
            Assert.AreEqual(50, idealSession.Mood, "Повторный выбор отброшенного товара должен игнорироваться.");

            idealSession.SelectProduct(1);
            Assert.AreEqual(ServicePhase.Crafting, idealSession.Phase);

            idealSession.CompleteCraft(CraftOutcomeKind.Succeeded);
            Assert.AreEqual(ServicePhase.Reaction, idealSession.Phase);
            Assert.AreEqual(ServiceResultKind.SuccessIdeal, idealSession.Outcome.ResultKind);
            Assert.AreEqual(23, idealSession.Outcome.CoinsDelta, "15 * 1.5 = 22.5 -> 23 (AwayFromZero), без двойного перемножения.");
            Assert.AreEqual(11, idealSession.Outcome.LustDelta, "7 * 1.5 = 10.5 -> 11 (AwayFromZero).");

            idealSession.CompleteReaction();
            Assert.AreEqual(ServicePhase.Completed, idealSession.Phase);

            var regularSession = new ServiceSession(order, guest, CreateDayConfig(100, 25, 2f), new System.Random(2));
            regularSession.CompleteDialog(false);
            regularSession.SelectHypothesis(1);
            regularSession.ConfirmHypothesis();
            regularSession.SelectProduct(0);
            regularSession.CompleteCraft(CraftOutcomeKind.Succeeded);
            Assert.AreEqual(ServiceResultKind.SuccessRegular, regularSession.Outcome.ResultKind);
            Assert.AreEqual(15, regularSession.Outcome.CoinsDelta);
            Assert.AreEqual(7, regularSession.Outcome.LustDelta);

            var moodZeroConfig = CreateDayConfig(50, 25, 2f);
            var moodZeroSession = new ServiceSession(order, guest, moodZeroConfig, new System.Random(3));
            moodZeroSession.CompleteDialog(false);
            moodZeroSession.SelectHypothesis(0);
            moodZeroSession.ConfirmHypothesis();
            Assert.AreEqual(25, moodZeroSession.Mood);
            moodZeroSession.SelectHypothesis(3);
            moodZeroSession.ConfirmHypothesis();
            Assert.AreEqual(0, moodZeroSession.Mood);
            Assert.AreEqual(ServicePhase.Reaction, moodZeroSession.Phase);
            Assert.AreEqual(ServiceResultKind.FailedMood, moodZeroSession.Outcome.ResultKind);
            Assert.AreEqual(-10, moodZeroSession.Outcome.CoinsDelta);
            Assert.AreEqual(-3, moodZeroSession.Outcome.LustDelta);
            Assert.IsFalse(string.IsNullOrEmpty(moodZeroSession.Outcome.LeaveTextKey));
            moodZeroSession.CompleteReaction();
            Assert.AreEqual(ServicePhase.Failed, moodZeroSession.Phase);

            var craftFailSession = new ServiceSession(order, guest, dayConfig, new System.Random(4));
            craftFailSession.CompleteDialog(false);
            craftFailSession.SelectHypothesis(1);
            craftFailSession.ConfirmHypothesis();
            craftFailSession.SelectProduct(0);
            craftFailSession.CompleteCraft(CraftOutcomeKind.Failed);
            Assert.AreEqual(ServiceResultKind.FailedCraft, craftFailSession.Outcome.ResultKind);
            Assert.AreEqual(-10, craftFailSession.Outcome.CoinsDelta);
            craftFailSession.CompleteReaction();
            Assert.AreEqual(ServicePhase.Failed, craftFailSession.Phase);

            var refuseSession = new ServiceSession(order, guest, dayConfig, new System.Random(5));
            refuseSession.CompleteDialog(true);
            Assert.AreEqual(ServicePhase.Refused, refuseSession.Phase);
            Assert.AreEqual(ServiceResultKind.Refused, refuseSession.Outcome.ResultKind);
            Assert.AreEqual(-15, refuseSession.Outcome.CoinsDelta);
            Assert.AreEqual(-5, refuseSession.Outcome.LustDelta);
        }

        /// <summary>
        /// Проверяет Inv-5, Inv-6, Inv-7: сброс переменной отказа перед каждым диалогом,
        /// начисление награды строго после сцены реакции, и выход в меню посреди сцены/крафта без начисления.
        /// </summary>
        [Test]
        public void DayFlow_ResetsRefuseVariable_AppliesRewardsOnce_And_CancelsCleanlyOnExitToMenu()
        {
            var idCatalog = CreateValidIdCatalog();
            var sprite = CreateDummySprite();
            var whip = CreateProduct("whip");

            var orderWithScenes = Track(ScriptableObject.CreateInstance<OrderAsset>());
            orderWithScenes.name = "SceneOrder";
            orderWithScenes.Configure(
                "order_1",
                "Dialog_Test",
                true,
                20,
                5,
                10,
                2,
                Array.Empty<string>(),
                new[] { new OrderHypothesis("shop.order.hyp.domination", DeductionOptionRole.Priority) },
                new[] { new OrderProductOption(whip, DeductionOptionRole.Acceptable, 40, 10, "Reaction_Test") });

            var guest = CreateGuest("orc", new[] { orderWithScenes });
            var guestCatalog = Track(ScriptableObject.CreateInstance<GuestCatalog>());
            guestCatalog.Configure(new[] { guest });

            var dayConfig = Track(ScriptableObject.CreateInstance<ShopDayConfig>());
            dayConfig.name = "TestDay";
            dayConfig.Configure(
                "day_01",
                string.Empty,
                new[] { new DayVisitSlot("orc", orderWithScenes), new DayVisitSlot("orc", orderWithScenes) },
                Array.Empty<string>(),
                new[] { "shop.leave.angry.1" },
                "service_refused",
                100,
                25,
                2f);

            var guestLooks = Track(ScriptableObject.CreateInstance<GuestLookCatalog>());
            guestLooks.Configure(new[]
            {
                new GuestLookEntry(
                    "orc",
                    new[]
                    {
                        new GuestSkinLook("orc_skin_1", sprite, "shop.guest.orc.skin1.name"),
                        new GuestSkinLook("orc_skin_2", sprite, "shop.guest.orc.skin2.name")
                    })
            });

            var productLooks = CreateProductLookCatalog(sprite, "whip");

            var starting = Track(ScriptableObject.CreateInstance<PlayerStartingDataAsset>());
            starting.Configure(100, 10);

            var fakeScenePlayer = new FakeScenePlayer();
            fakeScenePlayer.WriteVariable(new SceneVariable("service_refused", SceneVariableKind.Flag, "true"));
            var fakeCraft = new FakeCraftMode();
            var host = new GameHost(fakeScenePlayer, starting);
            host.AttachSection(new ShopNoRepeatSection());

            var viewObject = Track(new GameObject("TestShopDayView"));
            var view = viewObject.AddComponent<ShopDayView>();
            var unloaded = 0;

            using var controller = new ShopDayController(
                host,
                idCatalog,
                guestCatalog,
                dayConfig,
                guestLooks,
                productLooks,
                _ => Completed(view),
                () =>
                {
                    unloaded++;
                    return CompletedVoid();
                },
                _ => fakeCraft,
                new System.Random(7));

            host.StartNewGame();
            Assert.AreEqual(GameStage.ShopDay, host.Stage);

            InvokePrivate(view, "OnMorningContinueClicked", new object[] { null });
            InvokePrivate(view, "OnNextGuestClicked", new object[] { null });

            Assert.AreEqual("Dialog_Test", fakeScenePlayer.CurrentScene);
            Assert.IsTrue(fakeScenePlayer.TryReadVariable("service_refused", out var resetVar));
            Assert.AreEqual("False", resetVar.Value, "Переменная отказа должна сбрасываться в false перед диалогом.");

            fakeScenePlayer.CompleteCurrentScene(true);
            InvokePrivate(view, "OnHypothesisSlotClicked", 0);
            InvokePrivate(view, "OnHypothesisConfirmClicked");
            InvokePrivate(view, "OnProductSlotClicked", 0);

            Assert.AreEqual("whip", fakeCraft.LastRequest.ProductId);
            fakeCraft.Complete(CraftOutcomeKind.Succeeded);

            Assert.AreEqual("Reaction_Test", fakeScenePlayer.CurrentScene);
            Assert.AreEqual(100, host.Coins, "Награда не должна начисляться до завершения сцены реакции.");

            fakeScenePlayer.CompleteCurrentScene(true);
            Assert.AreEqual(180, host.Coins, "После сцены реакции награда должна начислиться ровно один раз (40 * 2).");
            Assert.AreEqual(30, host.Lust);

            InvokePrivate(view, "OnNextGuestClicked", new object[] { null });
            Assert.AreEqual("Dialog_Test", fakeScenePlayer.CurrentScene);
            fakeScenePlayer.CompleteCurrentScene(true);
            InvokePrivate(view, "OnHypothesisSlotClicked", 0);
            InvokePrivate(view, "OnHypothesisConfirmClicked");
            InvokePrivate(view, "OnProductSlotClicked", 0);

            host.SetPause(true);
            Assert.IsTrue(host.IsPaused);
            Assert.IsTrue(fakeScenePlayer.IsHeld);

            host.ExitToMenu();
            Assert.AreEqual(GameStage.Menu, host.Stage);
            Assert.IsFalse(host.IsPaused);
            Assert.IsFalse(fakeScenePlayer.IsHeld);
            Assert.AreEqual(1, unloaded);
            Assert.AreEqual(180, host.Coins, "Выход в меню посреди крафта не должен начислять награды.");
            Assert.AreEqual(30, host.Lust);
        }

        /// <summary>
        /// Проверяет отказ через переменную сценария Naninovel, сброс флага отказа перед следующим диалогом,
        /// прерывание посреди сцены реакции без начисления награды и откат в меню при битом контенте.
        /// </summary>
        [Test]
        public void DayFlow_RefusalViaSceneVariable_ExitMidReaction_And_InvalidContentAbort()
        {
            var idCatalog = CreateValidIdCatalog();
            var sprite = CreateDummySprite();
            var whip = CreateProduct("whip");

            var order = Track(ScriptableObject.CreateInstance<OrderAsset>());
            order.name = "RefuseOrder";
            order.Configure(
                "order_2",
                "Dialog_Refuse",
                true,
                25,
                5,
                10,
                2,
                Array.Empty<string>(),
                new[] { new OrderHypothesis("shop.order.hyp.domination", DeductionOptionRole.Acceptable) },
                new[] { new OrderProductOption(whip, DeductionOptionRole.Acceptable, 50, 10, "Reaction_Mid") });

            var guest = CreateGuest("orc", new[] { order });
            var guestCatalog = Track(ScriptableObject.CreateInstance<GuestCatalog>());
            guestCatalog.Configure(new[] { guest });

            var dayConfig = Track(ScriptableObject.CreateInstance<ShopDayConfig>());
            dayConfig.name = "DayRefuse";
            dayConfig.Configure(
                "day_01",
                string.Empty,
                new[] { new DayVisitSlot("orc", order), new DayVisitSlot("orc", order) },
                Array.Empty<string>(),
                new[] { "shop.leave.angry.1" },
                "service_refused",
                100,
                25,
                2f);

            var guestLooks = Track(ScriptableObject.CreateInstance<GuestLookCatalog>());
            guestLooks.Configure(new[]
            {
                new GuestLookEntry(
                    "orc",
                    new[]
                    {
                        new GuestSkinLook("orc_skin_1", sprite, "shop.guest.orc.skin1.name"),
                        new GuestSkinLook("orc_skin_2", sprite, "shop.guest.orc.skin2.name")
                    })
            });

            var productLooks = CreateProductLookCatalog(sprite, "whip");
            var starting = Track(ScriptableObject.CreateInstance<PlayerStartingDataAsset>());
            starting.Configure(60, 10);

            var fakeScene = new FakeScenePlayer();
            var fakeCraft = new FakeCraftMode();
            var host = new GameHost(fakeScene, starting);
            host.AttachSection(new ShopNoRepeatSection());

            var viewObj = Track(new GameObject("TestView2"));
            var view = viewObj.AddComponent<ShopDayView>();

            using (var controller = new ShopDayController(
                host,
                idCatalog,
                guestCatalog,
                dayConfig,
                guestLooks,
                productLooks,
                _ => Completed(view),
                CompletedVoid,
                _ => fakeCraft,
                new System.Random(11)))
            {
                host.StartNewGame();
                InvokePrivate(view, "OnMorningContinueClicked", new object[] { null });
                InvokePrivate(view, "OnNextGuestClicked", new object[] { null });

                fakeScene.WriteVariable(new SceneVariable("service_refused", SceneVariableKind.Flag, "true"));
                fakeScene.CompleteCurrentScene(true);

                Assert.AreEqual(35, host.Coins, "При отказе должен списаться штраф 25 монет (60 - 25 = 35).");
                Assert.AreEqual(5, host.Lust);

                InvokePrivate(view, "OnNextGuestClicked", new object[] { null });
                Assert.IsTrue(fakeScene.TryReadVariable("service_refused", out var resetFlag));
                Assert.AreEqual("False", resetFlag.Value, "Перед вторым диалогом флаг отказа обязан сброситься.");

                fakeScene.CompleteCurrentScene(true);
                InvokePrivate(view, "OnHypothesisSlotClicked", 0);
                InvokePrivate(view, "OnHypothesisConfirmClicked");
                InvokePrivate(view, "OnProductSlotClicked", 0);
                fakeCraft.Complete(CraftOutcomeKind.Succeeded);

                Assert.AreEqual("Reaction_Mid", fakeScene.CurrentScene);
                host.ExitToMenu();
                Assert.AreEqual(GameStage.Menu, host.Stage);
                Assert.AreEqual(35, host.Coins, "Выход посреди сцены реакции не должен начислять награду.");
                Assert.AreEqual(5, host.Lust);
            }

            var brokenHost = new GameHost(new FakeScenePlayer(), starting);
            brokenHost.AttachSection(new ShopNoRepeatSection());
            var loadedBroken = 0;

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Запуск рабочего дня отменён"));

            using (var brokenController = new ShopDayController(
                brokenHost,
                idCatalog,
                guestCatalog,
                dayConfig,
                Track(ScriptableObject.CreateInstance<GuestLookCatalog>()),
                productLooks,
                _ =>
                {
                    loadedBroken++;
                    return Completed(view);
                },
                CompletedVoid,
                _ => fakeCraft))
            {
                brokenHost.StartNewGame();
                Assert.AreEqual(GameStage.Menu, brokenHost.Stage, "Битый контент должен возвращать игру в меню.");
                Assert.AreEqual(0, loadedBroken, "При ошибках контента сцена дня не должна загружаться.");
            }
        }

        /// <summary>
        /// Создаёт минимально валидный каталог идентификаторов для тестов.
        /// </summary>
        private IdCatalog CreateValidIdCatalog()
        {
            var catalog = Track(ScriptableObject.CreateInstance<IdCatalog>());
            catalog.name = "ValidIds";
            catalog.Configure(
                new[]
                {
                    new IdCategory("Guests", new[] { "orc", "mermaid" }),
                    new IdCategory("Products", new[] { "whip", "cuffs", "oil", "elixir" }),
                    new IdCategory("Orders", new[] { "order_1", "order_2", "order_3" }),
                    new IdCategory("GuestSkins", new[] { "orc_skin_1", "orc_skin_2", "mermaid_skin_1", "mermaid_skin_2" }),
                    new IdCategory("Days", new[] { "day_01" })
                },
                new[]
                {
                    new IdFieldBinding(IdFieldKind.Guest, new[] { "Guests" }),
                    new IdFieldBinding(IdFieldKind.Product, new[] { "Products" }),
                    new IdFieldBinding(IdFieldKind.Order, new[] { "Orders" }),
                    new IdFieldBinding(IdFieldKind.GuestSkin, new[] { "GuestSkins" }),
                    new IdFieldBinding(IdFieldKind.Day, new[] { "Days" })
                });
            return catalog;
        }

        /// <summary>
        /// Создаёт тестовый ассет товара.
        /// </summary>
        private ProductAsset CreateProduct(string id)
        {
            var asset = Track(ScriptableObject.CreateInstance<ProductAsset>());
            asset.name = id;
            asset.Configure(id);
            return asset;
        }

        /// <summary>
        /// Создаёт тестовый ассет гостя с двумя скинами и репликой ухода.
        /// </summary>
        private GuestAsset CreateGuest(string id, IReadOnlyList<OrderAsset> orders)
        {
            var guest = Track(ScriptableObject.CreateInstance<GuestAsset>());
            guest.name = id;
            guest.Configure(
                id,
                GuestClientType.Regular,
                orders,
                new[] { id + "_skin_1", id + "_skin_2" },
                Array.Empty<string>(),
                new[] { "shop.leave.angry.1" });
            return guest;
        }

        /// <summary>
        /// Создаёт тестовый конфиг дня с заданными параметрами настроения и множителя.
        /// </summary>
        private ShopDayConfig CreateDayConfig(int moodMax, int wrongPenalty, float multiplier)
        {
            var config = Track(ScriptableObject.CreateInstance<ShopDayConfig>());
            config.name = "DayConfig";
            config.Configure(
                "day_01",
                string.Empty,
                Array.Empty<DayVisitSlot>(),
                Array.Empty<string>(),
                new[] { "shop.leave.angry.1" },
                "service_refused",
                moodMax,
                wrongPenalty,
                multiplier);
            return config;
        }

        /// <summary>
        /// Создаёт каталог вида товаров с одной или несколькими записями и фиктивным префабом подсказки.
        /// </summary>
        private ProductLookCatalog CreateProductLookCatalog(Sprite sprite, params string[] productIds)
        {
            var catalog = Track(ScriptableObject.CreateInstance<ProductLookCatalog>());
            catalog.name = "TestProductLooks";

            var tooltipObj = Track(new GameObject("DummyTooltip"));
            var tooltipView = tooltipObj.AddComponent<StandardTooltipView>();

            var entries = new ProductLookEntry[productIds.Length];

            for (var index = 0; index < productIds.Length; index++)
            {
                var entry = new ProductLookEntry();
                SetPrivateField(entry, "_id", productIds[index]);
                SetPrivateField(entry, "_icon", sprite);
                SetPrivateField(entry, "_nameKey", "shop.product." + productIds[index] + ".name");
                SetPrivateField(entry, "_descriptionKey", "shop.product." + productIds[index] + ".desc");
                entries[index] = entry;
            }

            SetPrivateField(catalog, "_windowPrefab", tooltipView);
            SetPrivateField(catalog, "_entries", entries);
            return catalog;
        }

        /// <summary>
        /// Создаёт минимальный тестовый спрайт в памяти.
        /// </summary>
        private Sprite CreateDummySprite()
        {
            var texture = Track(new Texture2D(2, 2));
            return Track(Sprite.Create(texture, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f)));
        }

        /// <summary>
        /// Запоминает созданный объект Unity для очистки в TearDown.
        /// </summary>
        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            _createdObjects.Add(obj);
            return obj;
        }

        /// <summary>
        /// Возвращает мгновенно завершённый <see cref="Awaitable{T}"/>.
        /// </summary>
        private static Awaitable<T> Completed<T>(T value)
        {
            var source = new AwaitableCompletionSource<T>();
            source.SetResult(value);
            return source.Awaitable;
        }

        /// <summary>
        /// Возвращает мгновенно завершённый <see cref="Awaitable"/>.
        /// </summary>
        private static Awaitable CompletedVoid()
        {
            var source = new AwaitableCompletionSource();
            source.SetResult();
            return source.Awaitable;
        }

        /// <summary>
        /// Вызывает закрытый обработчик на объекте вида в рамках EditMode-теста.
        /// </summary>
        private static void InvokePrivate(object target, string methodName, params object[] args)
        {
            var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"Метод '{methodName}' не найден.");
            method.Invoke(target, args);
        }

        /// <summary>
        /// Устанавливает закрытое сериализуемое поле (включая поля базового класса) в рамках теста.
        /// </summary>
        private static void SetPrivateField(object target, string fieldName, object value)
        {
            for (var type = target.GetType(); type != null; type = type.BaseType)
            {
                var field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);

                if (field != null)
                {
                    field.SetValue(target, value);
                    return;
                }
            }

            Assert.Fail($"Поле '{fieldName}' не найдено у '{target.GetType().Name}'.");
        }

        /// <summary>
        /// Тестовый проигрыватель сцен, управляемый вручную из EditMode-тестов.
        /// </summary>
        private sealed class FakeScenePlayer : IScenePlayer
        {
            /// <summary>
            /// Хранилище локальных переменных сценария.
            /// </summary>
            private readonly Dictionary<string, SceneVariable> _variables =
                new Dictionary<string, SceneVariable>(StringComparer.Ordinal);

            /// <summary>
            /// Ожидание завершения текущей сцены.
            /// </summary>
            private AwaitableCompletionSource<bool> _current;

            /// <summary>
            /// Имя текущей запущенной сцены или пусто.
            /// </summary>
            public string CurrentScene { get; private set; }

            /// <summary>
            /// Придержана ли сцена паузой.
            /// </summary>
            public bool IsHeld { get; private set; }

            /// <summary>
            /// Запускает сцену и ждёт ручного завершения через <see cref="CompleteCurrentScene"/> или <see cref="Stop"/>.
            /// </summary>
            public Awaitable<bool> Play(string scene)
            {
                CurrentScene = scene;
                _current = new AwaitableCompletionSource<bool>();
                return _current.Awaitable;
            }

            /// <summary>
            /// Завершает текущую сцену с указанным признаком естественного конца.
            /// </summary>
            public void CompleteCurrentScene(bool completed)
            {
                var current = _current;
                _current = null;
                CurrentScene = null;
                current?.TrySetResult(completed);
            }

            /// <summary>
            /// Обрывает текущую сцену.
            /// </summary>
            public void Stop()
            {
                CompleteCurrentScene(false);
            }

            /// <summary>
            /// Запоминает состояние паузы.
            /// </summary>
            public void Hold(bool hold)
            {
                IsHeld = hold;
            }

            /// <summary>
            /// Сбрасывает переменные сценария.
            /// </summary>
            public Awaitable Reset()
            {
                _variables.Clear();
                return CompletedVoid();
            }

            /// <summary>
            /// Читает переменную по имени.
            /// </summary>
            public bool TryReadVariable(string name, out SceneVariable variable)
            {
                return _variables.TryGetValue(name, out variable);
            }

            /// <summary>
            /// Записывает переменную.
            /// </summary>
            public void WriteVariable(SceneVariable variable)
            {
                _variables[variable.Name] = variable;
            }

            /// <summary>
            /// Снимает список всех переменных.
            /// </summary>
            public IReadOnlyList<SceneVariable> TakeVariables()
            {
                return new List<SceneVariable>(_variables.Values);
            }

            /// <summary>
            /// Восстанавливает переменные из списка.
            /// </summary>
            public void RestoreVariables(IReadOnlyList<SceneVariable> variables)
            {
                _variables.Clear();

                if (variables == null)
                    return;

                for (var index = 0; index < variables.Count; index++)
                    WriteVariable(variables[index]);
            }
        }

        /// <summary>
        /// Тестовая реализация шва <see cref="ICraftMode"/>, управляемая вручную из EditMode-тестов.
        /// </summary>
        private sealed class FakeCraftMode : ICraftMode
        {
            /// <summary>
            /// Ожидание результата текущего запуска крафта.
            /// </summary>
            private AwaitableCompletionSource<CraftResult> _pending;

            /// <summary>
            /// Последний полученный запрос на крафт.
            /// </summary>
            public CraftRequest LastRequest { get; private set; }

            /// <summary>
            /// Запускает ожидание исхода крафта с поддержкой отмены.
            /// </summary>
            public async Awaitable<CraftResult> Run(CraftRequest request, System.Threading.CancellationToken cancellationToken)
            {
                LastRequest = request;
                _pending = new AwaitableCompletionSource<CraftResult>();

                using (cancellationToken.Register(() => _pending.TrySetResult(new CraftResult(CraftOutcomeKind.Cancelled))))
                {
                    return await _pending.Awaitable;
                }
            }

            /// <summary>
            /// Завершает активный крафт с указанным исходом.
            /// </summary>
            public void Complete(CraftOutcomeKind outcome)
            {
                var pending = _pending;
                _pending = null;
                pending?.TrySetResult(new CraftResult(outcome));
            }
        }
    }
}
