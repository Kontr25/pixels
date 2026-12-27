using System;
using System.Text.RegularExpressions;
using Game.Host;
using Game.Shop;
using Game.ShopView;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Node06.Tests
{
    /// <summary>Проверяет переходы через хозяина при синхронном ответе тестовых зависимостей.</summary>
    public sealed class ShopTransitionTests
    {
        /// <summary>Каждый вариант отключается от хозяина и сохраняет свои зависимости.</summary>
        [TestCase(true, true)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        public void ConstructionAndDispose(bool game, bool wardrobe)
        {
            using var r = new ShopDayRig();
            r.Connect(game, wardrobe);
            Assert.AreEqual(wardrobe, r.Controller.Wardrobe != null);
            Assert.NotNull(r.Controller.VisitModifiers);
            r.Host.StartNewGame();
            Assert.AreEqual(1, r.Loads);
            Assert.AreEqual(game ? 0 : 1, r.Crafts);
            r.Host.ExitToMenu();
            Assert.AreEqual(1, r.Unloads);
            r.Controller.Dispose();
            r.Controller.Dispose();
            r.Host.StartNewGame();
            Assert.AreEqual(1, r.Loads);
            Assert.AreEqual(GameStage.Transition, r.Host.Stage);
        }

        /// <summary>Сбой проверки не очищает диск и не считается успешной проверкой.</summary>
        [Test]
        public void InvalidContentPreservesSave()
        {
            using var seed = new ShopDayRig();
            seed.Connect();
            seed.Host.StartNewGame();
            var original = seed.Storage.AutosaveJson;
            Assert.IsNotNull(original);
            using var r = new ShopDayRig(autosave: original);
            Assert.IsTrue(r.Host.CanContinue);
            r.Connect(game: true);
            Node06Fixture.SetField(r.Data.Campaign, "_moodMax", 0);
            LogAssert.Expect(LogType.Error, new Regex("Запуск кампании отменён"));
            r.Host.StartNewGame();
            Assert.AreEqual(original, r.Storage.AutosaveJson);
            Assert.AreEqual(GameStage.Menu, r.Host.Stage);
            Assert.AreEqual(0, r.Loads);
            Node06Fixture.SetField(r.Data.Campaign, "_moodMax", 100);
            r.Host.StartNewGame();
            Assert.AreEqual(GameStage.ShopDay, r.Host.Stage);
        }

        /// <summary>Ошибку чтения отличаем от исчезновения файла между проверкой и входом.</summary>
        [TestCase("broken", "Unreadable")]
        [TestCase(null, "Missing")]
        public void FailedContinueKeepsPlayer(string json, string status)
        {
            using var r = new ShopDayRig();
            r.Connect();
            r.Host.StartNewGame();
            r.Host.ExitToMenu();
            r.Storage.AutosaveJson = json;
            LogAssert.Expect(LogType.Error, new Regex("Продолжение игры невозможно .*" + status));
            r.Host.Continue();
            Assert.AreEqual(GameStage.Menu, r.Host.Stage);
            Assert.AreEqual(100, r.Host.Coins);
            Assert.AreEqual(1, r.Loads);
            Assert.AreEqual(1, r.Unloads);
        }

        /// <summary>Ошибка загрузки возвращает ввод без выгрузки неоткрытого магазина.</summary>
        [Test]
        public void LoadErrorUnblocksMenu()
        {
            using var r = new ShopDayRig();
            r.Connect(game: true);
            r.LoadOverride = _ => throw new InvalidOperationException("Сбой загрузчика");
            LogAssert.Expect(LogType.Exception, new Regex("Сбой загрузчика"));
            r.Host.StartNewGame();
            Assert.AreEqual(GameStage.Menu, r.Host.Stage);
            CollectionAssert.AreEqual(new[] { true, false }, r.Busy);
            Assert.AreEqual(0, r.Unloads);
        }

        /// <summary>Исключение после подключения экрана снимает подписки и выгружает его один раз.</summary>
        [Test]
        public void FailureAfterAttachReleasesView()
        {
            using var r = new ShopDayRig();
            r.Connect(game: true);
            var parts = ShopDayRig.Read(r.Controller, "_parts");
            var campaign = parts.GetType().GetProperty("Campaign").GetValue(parts);
            Func<ShopDayView, ICraftMode> fail = _ => throw new InvalidOperationException("Сбой крафта");
            Node06Fixture.SetField(campaign, "_craftModeFactory", fail);
            LogAssert.Expect(LogType.Exception, new Regex("Сбой крафта"));
            r.Host.StartNewGame();
            Assert.AreEqual(GameStage.Menu, r.Host.Stage);
            Assert.AreEqual(1, r.Unloads);
            Assert.IsNull(ShopDayRig.Read(r.Hud, "_currencies"));
            CollectionAssert.AreEqual(new[] { true, false }, r.Busy);
        }

        /// <summary>Запоздалый результат после отмены освобождается без привязки.</summary>
        [Test]
        public void CancelPendingLoad()
        {
            using var r = new ShopDayRig();
            var gate = new AwaitableCompletionSource<ShopDayView>();
            r.LoadOverride = _ => gate.Awaitable;
            r.Connect(game: true);
            r.Host.StartNewGame();
            Assert.AreEqual(GameStage.Transition, r.Host.Stage);
            r.Controller.Dispose();
            gate.SetResult(r.View);
            Assert.AreEqual(1, r.Unloads);
            Assert.AreEqual(0, r.Listeners("MorningContinueClicked"));
            Assert.IsNull(ShopDayRig.Read(r.Hud, "_currencies"));
            CollectionAssert.AreEqual(new[] { true, false }, r.Busy);
        }

        /// <summary>Отмена после крафта до подтверждения реакции не списывает рецепт.</summary>
        [Test]
        public void ExitBeforeReactionKeepsResources()
        {
            using var r = new ShopDayRig(2);
            r.Connect();
            r.Host.StartNewGame();
            r.Click("MorningContinueClicked");
            var before = r.Storage.AutosaveJson;
            r.Click("NextGuestClicked");
            r.Click("DialogContinueClicked");
            r.Click("HypothesisSlotClicked", 0);
            r.Click("HypothesisConfirmClicked");
            r.Click("ProductSlotClicked", 0);
            r.Click("CraftSucceedClicked");
            Assert.AreEqual(1, r.Listeners("ReactionContinueClicked"));
            r.Host.ExitToMenu();
            Assert.Zero(r.Listeners("ReactionContinueClicked"));
            Assert.AreEqual(before, r.Storage.AutosaveJson);
            Assert.AreEqual(5, r.Inventory.CountOf("ing_oil"));
            Assert.Zero(r.Progress.NextVisitIndex);
            Assert.AreEqual(100, r.Host.Coins);
        }

        /// <summary>Проверяет отмену на четырёх ожиданиях без ожидания следующего кадра.</summary>
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void ExitAndReenter(int phase)
        {
            using var r = new ShopDayRig();
            r.Connect();
            r.Host.StartNewGame();
            if (phase > 0)
                r.Click("MorningContinueClicked");
            if (phase == 2)
                r.Click("NextGuestClicked");
            if (phase == 3)
                r.Serve();
            r.Host.ExitToMenu();
            Assert.AreEqual(GameStage.Menu, r.Host.Stage);
            Assert.AreEqual(1, r.Unloads);
            Assert.AreEqual(phase == 3 ? 1 : 0, r.Progress.ServedCount);
            Assert.AreEqual(phase == 3 ? 4 : 5, r.Inventory.CountOf("ing_oil"));
            foreach (var name in new[] { "MorningContinueClicked", "NextGuestClicked", "DialogContinueClicked",
                         "ContinueNextDayClicked", "ExitToMenuClicked", "FrameTicked" })
                Assert.Zero(r.Listeners(name), name);

            r.Host.StartNewGame();
            r.Click("MorningContinueClicked");
            r.Serve();
            Assert.AreEqual(1, r.Progress.ServedCount);
            Assert.AreEqual(4, r.Inventory.CountOf("ing_oil"));
            r.Click("ExitToMenuClicked");
            Assert.AreEqual(GameStage.Menu, r.Host.Stage);
            Assert.AreEqual(2, r.Unloads);
        }

        /// <summary>Продолжение не повторяет утро и показывает номер визита отдельно от курсора.</summary>
        [Test]
        public void ContinueAtSecondOfThree()
        {
            using var r = new ShopDayRig(3);
            r.Connect();
            r.Host.StartNewGame();
            r.Click("MorningContinueClicked");
            r.Serve();
            r.Host.ExitToMenu();
            r.Host.Continue();
            Assert.Zero(r.Listeners("MorningContinueClicked"));
            Assert.AreEqual("1/3", r.Counter.text);
            r.Click("NextGuestClicked");
            Assert.AreEqual("2/3", r.Counter.text);
            Assert.AreEqual(1, r.Progress.NextVisitIndex);
            Assert.AreEqual(1, r.Listeners("DialogContinueClicked"));
        }

        /// <summary>Откат переиспользует экран и восстанавливает ровно один цикл.</summary>
        [Test]
        public void RollbackReusesViewAndRejectsFailures()
        {
            using var r = new ShopDayRig(3);
            r.Connect();
            r.Host.StartNewGame();
            r.Click("MorningContinueClicked");
            Assert.IsTrue(r.Host.SaveCheckpointAsync("point").GetAwaiter().GetResult());
            r.Serve();
            LogAssert.Expect(LogType.Error, new Regex("Откат .*невозможен"));
            Assert.IsFalse(r.Host.RollbackToCheckpointAsync("missing").GetAwaiter().GetResult());
            Assert.AreEqual(1, r.Progress.NextVisitIndex);
            r.Storage.FailAuto = true;
            LogAssert.Expect(LogType.Error, new Regex("Откат .*отменён"));
            Assert.IsFalse(r.Host.RollbackToCheckpointAsync("point").GetAwaiter().GetResult());
            Assert.AreEqual(1, r.Progress.NextVisitIndex);
            r.Storage.FailAuto = false;
            Assert.IsTrue(r.Host.RollbackToCheckpointAsync("point").GetAwaiter().GetResult());
            Assert.AreEqual(1, r.Loads);
            Assert.Zero(r.Unloads);
            Assert.AreEqual("100", r.Coins.text);
            Assert.AreEqual("0/3", r.Counter.text);
            Assert.AreEqual(2, r.Crafts);
            r.Serve();
            Assert.AreEqual(1, r.Progress.ServedCount);
            Assert.AreEqual(4, r.Inventory.CountOf("ing_oil"));
        }

        /// <summary>Проверяет переходы в пределах биома, между биомами и выход из финала.</summary>
        [Test]
        public void AdvanceDayBiomeAndFinish()
        {
            using var r = new ShopDayRig();
            r.ExtendCampaign();
            r.Connect();
            r.Host.StartNewGame();
            r.Click("MorningContinueClicked");
            r.Serve();
            r.Click("ContinueNextDayClicked");
            Assert.AreEqual(1, r.Progress.DayIndex);
            Assert.AreEqual(DayProgressStage.InDay, r.Progress.DayStage);
            r.Serve();
            r.Click("ContinueNextDayClicked");
            Assert.AreEqual(1, r.Progress.BiomeIndex);
            Assert.Zero(r.Progress.DayIndex);
            Assert.IsEmpty(r.Progress.PendingRetries);
            r.Click("MorningContinueClicked");
            r.Serve();
            r.Click("ContinueNextDayClicked");
            Assert.AreEqual(GameStage.Menu, r.Host.Stage);
            Assert.AreEqual(1, r.Crafts);
        }
    }
}
