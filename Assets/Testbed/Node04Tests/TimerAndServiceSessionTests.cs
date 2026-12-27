using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using Game.Economy;
using Game.Entry;
using Game.Host;
using Game.Modifiers;
using Game.Shop;
using Game.ShopView;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Node04.Tests
{
    /// <summary>
    /// Проверки ServiceTimer, ServiceSession и ServiceController: потолок шага тика, пауза, однократность Expired (Inv-4),
    /// взаимоисключение таймаута и кликов (Inv-3), прерывание диалога без потери переменных (Inv-5),
    /// пустой расход при таймауте в крафте (Inv-6) и детерминированный рецепт на столе выбора товара (Inv-7).
    /// </summary>
    public sealed class TimerAndServiceSessionTests
    {
        /// <summary>
        /// Проверяет Inv-4: потолок шага MaxTickDelta, игнор неположительных/неконечных шагов и однократность Expired.
        /// </summary>
        [Test]
        public void ServiceTimer_Inv4_ClampsTickDeltaAndFiresExpiredOnce()
        {
            var timer = new ServiceTimer(isEnabled: true, totalDuration: 1f, maxTickDelta: 0.25f);
            var expiredCount = 0;
            timer.Expired += () => expiredCount++;

            timer.Tick(0.2f);
            Assert.AreEqual(1f, timer.Remaining, 1e-5f);

            timer.Start();
            timer.Tick(0f);
            timer.Tick(-1f);
            timer.Tick(float.NaN);
            timer.Tick(float.PositiveInfinity);
            Assert.AreEqual(1f, timer.Remaining, 1e-5f);

            timer.Tick(10f);
            Assert.AreEqual(0.75f, timer.Remaining, 1e-5f);
            Assert.AreEqual(0, expiredCount);

            timer.Tick(0.25f);
            timer.Tick(0.25f);
            timer.Tick(0.25f);
            Assert.AreEqual(0f, timer.Remaining, 1e-5f);
            Assert.IsTrue(timer.IsExpired);
            Assert.IsFalse(timer.IsRunning);
            Assert.AreEqual(1, expiredCount);

            timer.Start();
            timer.Tick(0.25f);
            Assert.AreEqual(1, expiredCount);
        }

        /// <summary>
        /// Проверяет Inv-3: взаимоисключение таймаута с кликами, крафтом и реакцией, а также пониженный StartMood и штраф.
        /// </summary>
        [Test]
        public void ServiceSession_Inv3_TimeoutMutualExclusionAndReducedStartMood()
        {
            using var fixture = new Node04Fixture(biomeServiceTimeSeconds: 30f);
            var visit = new PlannedVisit(fixture.RegularGuest, "skin_reg", fixture.Order);
            var mods = new List<ModifierEntry>
            {
                new ModifierEntry(ModifierTarget.StartMood, ModifierOperation.Flat, -50f, "test"),
                new ModifierEntry(ModifierTarget.WrongChoiceMoodPenalty, ModifierOperation.Flat, 25f, "test")
            };
            var parameters = VisitParametersCalculator.Calculate(fixture.Campaign, fixture.Biome, visit, mods);
            Assert.AreEqual(50, parameters.StartMood);
            Assert.AreEqual(50, parameters.WrongChoiceMoodPenalty);

            var moodFailSession = new ServiceSession(fixture.Order, fixture.RegularGuest, fixture.Campaign, parameters, new System.Random(1));
            Assert.AreEqual(50, moodFailSession.Mood);
            moodFailSession.CompleteDialog(false);
            moodFailSession.SelectHypothesis(0);
            moodFailSession.ConfirmHypothesis();
            Assert.AreEqual(0, moodFailSession.Mood);
            Assert.AreEqual(ServicePhase.Reaction, moodFailSession.Phase);
            Assert.AreEqual(ServiceResultKind.FailedMood, moodFailSession.Outcome.ResultKind);
            Assert.IsFalse(moodFailSession.FailByTimeout());
            Assert.AreEqual(ServiceResultKind.FailedMood, moodFailSession.Outcome.ResultKind);

            var timeoutSession = new ServiceSession(fixture.Order, fixture.RegularGuest, fixture.Campaign, parameters, new System.Random(1));
            timeoutSession.CompleteDialog(false);
            timeoutSession.SelectHypothesis(1);
            timeoutSession.ConfirmHypothesis();
            timeoutSession.SelectProduct(1);
            Assert.AreEqual(ServicePhase.Crafting, timeoutSession.Phase);

            Assert.IsTrue(timeoutSession.FailByTimeout());
            Assert.AreEqual(ServicePhase.Reaction, timeoutSession.Phase);
            Assert.AreEqual(ServiceResultKind.FailedTimeout, timeoutSession.Outcome.ResultKind);
            Assert.AreEqual(0, timeoutSession.Outcome.ConsumedIngredients.Count);

            timeoutSession.CompleteCraft(new CraftResult(
                CraftOutcomeKind.Succeeded,
                new[] { new RecipeIngredient("ing_herb", 2) }));
            Assert.AreEqual(ServiceResultKind.FailedTimeout, timeoutSession.Outcome.ResultKind);
            Assert.AreEqual(0, timeoutSession.Outcome.ConsumedIngredients.Count);

            timeoutSession.CompleteReaction();
            Assert.AreEqual(ServicePhase.Failed, timeoutSession.Phase);
            Assert.IsFalse(timeoutSession.FailByTimeout());
        }

        /// <summary>
        /// Проверяет Inv-4 и Inv-5 в связке ServiceController + GameHost: заморозка при паузе и прерывание сцены диалога
        /// через InterruptSceneAsync без сброса переменных сценария.
        /// </summary>
        [Test]
        public void ServiceController_Inv4Inv5_PauseFreezesTimerAndDialogTimeoutPreservesVariables()
        {
            Assert.IsFalse(Application.isPlaying, "Тест должен запускаться в EditMode.");

            using var fixture = new Node04Fixture(biomeServiceTimeSeconds: 5f, dialogScene: "test_dialog_scene");
            var scenePlayer = new ControllableScenePlayer { HoldSceneOpen = true };
            var storage = new Node04MemoryStorage();
            var host = new GameHost(scenePlayer, fixture.StartingData, storage);
            host.AttachSection(new InventorySection(fixture.EconomyConfig.CreateStartingSnapshot()));
            host.StartNewGame();
            host.EnterShopDay();

            host.WriteSceneVariable(new SceneVariable("campaign_plot_flag", SceneVariableKind.Flag, bool.TrueString));

            var resourceShop = new ResourceShopController(host, fixture.IngredientCatalog, fixture.EconomyConfig);
            var registry = new VisitModifierRegistry();
            var controller = new ServiceController(
                host,
                fixture.IngredientCatalog,
                fixture.EconomyConfig,
                ingredientLooks: null,
                resourceShop,
                new System.Random(7),
                registry);

            var previewScene = EditorSceneManager.NewPreviewScene();
            try
            {
                var view = InstantiateShopDayView(previewScene);
                var craft = new ControllableCraftMode();
                var visit = new PlannedVisit(fixture.RegularGuest, "skin_reg", fixture.Order);
                using var exitCts = new CancellationTokenSource();

                var runTask = controller.RunVisitAsync(
                    visit,
                    fixture.Campaign,
                    fixture.Biome,
                    0,
                    fixture.Day1.DayId,
                    0,
                    view,
                    craft,
                    exitCts.Token);

                Assert.AreEqual("test_dialog_scene", scenePlayer.LastPlayedScene);

                host.SetPause(true);
                for (var i = 0; i < 30; i++)
                    RaiseFrameTick(view, 0.25f);

                Assert.AreEqual(0, scenePlayer.StopAndHideCount, "На паузе таймер не должен тикать и истекать.");

                host.SetPause(false);
                for (var i = 0; i < 20; i++)
                    RaiseFrameTick(view, 0.25f);

                Assert.AreEqual(1, scenePlayer.StopAndHideCount);
                Assert.AreEqual(0, scenePlayer.ResetCount);
                Assert.IsTrue(host.TryReadSceneVariable("campaign_plot_flag", out var preserved));
                Assert.AreEqual(bool.TrueString, preserved.Value);

                RaiseReactionContinue(view);

                Assert.IsTrue(runTask.GetAwaiter().IsCompleted);
                var outcome = runTask.GetAwaiter().GetResult();
                Assert.IsNotNull(outcome);
                Assert.AreEqual(ServiceResultKind.FailedTimeout, outcome.ResultKind);
                Assert.AreEqual(0, outcome.ConsumedIngredients.Count);
            }
            finally
            {
                resourceShop.Dispose();
                EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }

        /// <summary>
        /// Проверяет Inv-6 и Inv-7 в ServiceController: на столе выбора товара учитывается детерминированный множитель
        /// расхода, но НЕ учитывается вероятностный шанс 100%; при таймауте в крафте расход пуст.
        /// </summary>
        [Test]
        public void ServiceController_Inv6Inv7_DeterministicMultiplierOnTableAndEmptyConsumptionOnCraftTimeout()
        {
            Assert.IsFalse(Application.isPlaying, "Тест должен запускаться в EditMode.");

            using var fixture = new Node04Fixture(biomeServiceTimeSeconds: 5f, dialogScene: "");
            var scenePlayer = new ControllableScenePlayer { HoldSceneOpen = false };
            var storage = new Node04MemoryStorage();
            var host = new GameHost(scenePlayer, fixture.StartingData, storage);
            var lowInventory = new InventorySnapshot
            {
                Items = new List<InventoryItemSnapshot>
                {
                    new InventoryItemSnapshot { IngredientId = "ing_herb", Count = 1 },
                    new InventoryItemSnapshot { IngredientId = "ing_oil", Count = 1 }
                }
            };
            host.AttachSection(new InventorySection(lowInventory));
            host.StartNewGame();
            host.EnterShopDay();

            var resourceShop = new ResourceShopController(host, fixture.IngredientCatalog, fixture.EconomyConfig);
            var registry = new VisitModifierRegistry();
            var freeChanceOnly = new TestModifierSource(
                new ModifierEntry(ModifierTarget.FreeIngredientChance, ModifierOperation.Flat, 100f, "luck"));
            registry.Register(freeChanceOnly);

            var controller = new ServiceController(
                host,
                fixture.IngredientCatalog,
                fixture.EconomyConfig,
                ingredientLooks: null,
                resourceShop,
                new System.Random(11),
                registry);

            var previewScene = EditorSceneManager.NewPreviewScene();
            try
            {
                var view = InstantiateShopDayView(previewScene);
                var craft = new ControllableCraftMode();
                var visit = new PlannedVisit(fixture.RegularGuest, "skin_reg", fixture.Order);
                using var exitCts = new CancellationTokenSource();

                var run1 = controller.RunVisitAsync(
                    visit,
                    fixture.Campaign,
                    fixture.Biome,
                    0,
                    fixture.Day1.DayId,
                    0,
                    view,
                    craft,
                    exitCts.Token);

                RaiseDialogContinue(view);
                RaiseHypothesisSelectAndConfirm(view, 1);

                var slot0State = ReadProductSlotState(view, 1);
                Assert.AreEqual(
                    ProductSlotState.InsufficientIngredients,
                    slot0State,
                    "Шанс экономии 100% не должен скрывать нехватку на этапе ProductSelection (Inv-7).");

                exitCts.Cancel();
                Assert.IsNull(run1.GetAwaiter().GetResult());

                var halfCostSource = new TestModifierSource(
                    new ModifierEntry(ModifierTarget.ResourceConsumption, ModifierOperation.Percent, -50f, "discount"));
                registry.Register(halfCostSource);

                using var exitCts2 = new CancellationTokenSource();
                var run2 = controller.RunVisitAsync(
                    visit,
                    fixture.Campaign,
                    fixture.Biome,
                    0,
                    fixture.Day1.DayId,
                    0,
                    view,
                    craft,
                    exitCts2.Token);

                RaiseDialogContinue(view);
                RaiseHypothesisSelectAndConfirm(view, 1);

                var slot1StateWithDiscount = ReadProductSlotState(view, 1);
                Assert.AreEqual(
                    ProductSlotState.Available,
                    slot1StateWithDiscount,
                    "Скидка -50% (Трава 2->1, Масло 1->1) должна делать товар доступным на ProductSelection (Inv-7).");

                RaiseProductClick(view, 1);
                Assert.AreEqual(0.5f, craft.LastRequest.ResourceConsumptionMultiplier, 1e-4f);
                Assert.AreEqual(100f, craft.LastRequest.FreeIngredientChancePercent, 1e-4f);

                for (var i = 0; i < 20; i++)
                    RaiseFrameTick(view, 0.25f);

                Assert.IsTrue(craft.WasCancelled, "Крафт должен быть отменён при истечении таймера.");
                RaiseReactionContinue(view);

                var outcome = run2.GetAwaiter().GetResult();
                Assert.IsNotNull(outcome);
                Assert.AreEqual(ServiceResultKind.FailedTimeout, outcome.ResultKind);
                Assert.AreEqual(0, outcome.ConsumedIngredients.Count, "При таймауте посреди крафта расход должен быть пуст (Inv-6).");
            }
            finally
            {
                resourceShop.Dispose();
                EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }

        /// <summary>
        /// Инстанцирует ShopDayScreen.prefab в изолированной preview-сцене.
        /// </summary>
        private static ShopDayView InstantiateShopDayView(UnityEngine.SceneManagement.Scene previewScene)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Content/Prefabs/ShopDay/ShopDayScreen.prefab");
            Assert.IsNotNull(prefab, "Не найден префаб ShopDayScreen.prefab.");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, previewScene);
            var view = instance.GetComponent<ShopDayView>();
            view.Prepare(null, null, null, null, null);
            return view;
        }

        /// <summary>
        /// Вызывает событие кадрового тика на ShopDayView.
        /// </summary>
        private static void RaiseFrameTick(ShopDayView view, float deltaSeconds)
        {
            var field = typeof(ShopDayView).GetField("FrameTicked", BindingFlags.Instance | BindingFlags.NonPublic);
            var handler = (Action<float>)field.GetValue(view);
            handler?.Invoke(deltaSeconds);
        }

        /// <summary>
        /// Вызывает событие продолжения заглушки диалога на ShopDayView.
        /// </summary>
        private static void RaiseDialogContinue(ShopDayView view)
        {
            var field = typeof(DialogStubPanelView).GetField("ContinueToHypothesesClicked", BindingFlags.Instance | BindingFlags.NonPublic);
            ((Action)field.GetValue(view.DialogStub))?.Invoke();
        }

        /// <summary>
        /// Выбирает и подтверждает гипотезу на ShopDayView.
        /// </summary>
        private static void RaiseHypothesisSelectAndConfirm(ShopDayView view, int index)
        {
            var slotField = typeof(HypothesisPanelView).GetField("SlotClicked", BindingFlags.Instance | BindingFlags.NonPublic);
            ((Action<int>)slotField.GetValue(view.HypothesisPanel))?.Invoke(index);
            var confirmField = typeof(HypothesisPanelView).GetField("ConfirmClicked", BindingFlags.Instance | BindingFlags.NonPublic);
            ((Action)confirmField.GetValue(view.HypothesisPanel))?.Invoke();
        }

        /// <summary>
        /// Нажимает слот товара на ShopDayView.
        /// </summary>
        private static void RaiseProductClick(ShopDayView view, int index)
        {
            var slotField = typeof(ProductPanelView).GetField("SlotClicked", BindingFlags.Instance | BindingFlags.NonPublic);
            ((Action<int>)slotField.GetValue(view.ProductPanel))?.Invoke(index);
        }

        /// <summary>
        /// Нажимает «Продолжить» на заглушке реакции/ухода.
        /// </summary>
        private static void RaiseReactionContinue(ShopDayView view)
        {
            var field = typeof(ReactionStubPanelView).GetField("ContinueClicked", BindingFlags.Instance | BindingFlags.NonPublic);
            ((Action)field.GetValue(view.ReactionStub))?.Invoke();
        }

        /// <summary>
        /// Читает текущее состояние слота товара через UIStateSwitcher (только для проверки в тесте).
        /// </summary>
        private static ProductSlotState ReadProductSlotState(ShopDayView view, int slotIndex)
        {
            var panelField = typeof(ShopDayView).GetField("_productPanel", BindingFlags.Instance | BindingFlags.NonPublic);
            var panel = (ProductPanelView)panelField.GetValue(view);
            var slotsField = typeof(ProductPanelView).GetField("_slots", BindingFlags.Instance | BindingFlags.NonPublic);
            var slots = (ProductSlotView[])slotsField.GetValue(panel);
            var swField = typeof(ProductSlotView).GetField("_stateSwitcher", BindingFlags.Instance | BindingFlags.NonPublic);
            var sw = (Vortex.Tools.UI.StateSwitcher.UIStateSwitcher)swField.GetValue(slots[slotIndex]);
            return (ProductSlotState)sw.State;
        }
    }
}
