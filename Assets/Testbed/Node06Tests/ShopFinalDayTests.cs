using System.Reflection;
using Game.Host;
using Game.Shop;
using NUnit.Framework;
using StarterKit.UI;
using UnityEditor;
using UnityEngine;

namespace Game.Node06.Tests
{
    /// <summary>Проверяет порядок записи пары файлов и выбор игрока до утра финала.</summary>
    public sealed class ShopFinalDayTests
    {
        /// <summary>Выход при незавершённой записи ждёт цикл и не снимает общую блокировку раньше времени.</summary>
        [Test]
        public void ExitWaitsForFinalWrite()
        {
            using var r = new ShopDayRig();
            r.Connect(game: true);
            r.Storage.FinalGate = new AwaitableCompletionSource<bool>();
            r.Host.StartNewGame();
            Assert.AreEqual(GameStage.ShopDay, r.Host.Stage);
            CollectionAssert.AreEqual(new[] { true }, r.Busy);
            r.Host.ExitToMenu();
            Assert.AreEqual(GameStage.Transition, r.Host.Stage);
            Assert.Zero(r.Unloads);
            CollectionAssert.AreEqual(new[] { true }, r.Busy);
            r.Storage.FinalGate.SetResult(false);
            Assert.AreEqual(GameStage.Menu, r.Host.Stage);
            Assert.AreEqual(1, r.Unloads);
            Assert.Zero(r.Listeners("MorningContinueClicked"));
            CollectionAssert.AreEqual(new[] { true, false }, r.Busy);
            r.Storage.FinalGate = null;
            r.Host.StartNewGame();
            r.Click("MorningContinueClicked");
            Assert.AreEqual(1, r.Listeners("NextGuestClicked"));
        }

        /// <summary>Ошибка каждой записи позволяет повторить ту же очередь или отказаться до утра.</summary>
        [TestCase(true, true)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(false, false)]
        public void RetryOrDecline(bool first, bool retry)
        {
            Assert.IsFalse(Application.isPlaying);
            using var r = new ShopDayRig(3);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Content/Prefabs/Dialogs/ConfirmDialog.prefab");
            var dialog = Object.Instantiate(prefab, r.View.transform).GetComponentInChildren<ConfirmDialog>(true);
            r.Connect(game: true, confirm: dialog);
            r.Storage.FailFinal = first;
            r.Storage.FailAuto = !first;
            r.Host.StartNewGame();
            Assert.IsTrue(dialog.IsOpen);
            Assert.AreEqual(first ? 0 : 1, r.Storage.AutoAttempts);
            Assert.IsNull(r.Storage.AutosaveJson);
            Assert.AreEqual(0, r.Listeners("MorningContinueClicked"));
            CollectionAssert.AreEqual(new[] { true, false }, r.Busy);
            r.Storage.FailFinal = r.Storage.FailAuto = false;
            typeof(ConfirmDialog).GetMethod("Finish", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(dialog, new object[] { retry });
            Assert.IsFalse(dialog.IsOpen);
            if (!retry)
            {
                Assert.AreEqual(GameStage.Menu, r.Host.Stage);
                Assert.AreEqual(1, r.Unloads);
                Assert.Zero(r.Listeners("MorningContinueClicked"));
                Assert.IsNull(r.Storage.AutosaveJson);
                return;
            }

            Assert.AreEqual(2, r.Storage.FinalAttempts.Count);
            Assert.AreEqual(r.Storage.FinalAttempts[0], r.Storage.FinalAttempts[1]);
            Assert.AreEqual(r.Storage.FinalDayJson, r.Storage.AutosaveJson);
            Assert.AreEqual(1, r.Listeners("MorningContinueClicked"));
            CollectionAssert.AreEqual(new[] { true, false, true, false }, r.Busy);
        }

        /// <summary>Отмена закрывает ожидающий диалог и не запускает утро.</summary>
        [Test]
        public void ExitDuringRetry()
        {
            Assert.IsFalse(Application.isPlaying);
            using var r = new ShopDayRig();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Content/Prefabs/Dialogs/ConfirmDialog.prefab");
            var dialog = Object.Instantiate(prefab, r.View.transform).GetComponentInChildren<ConfirmDialog>(true);
            r.Connect(game: true, confirm: dialog);
            r.Storage.FailFinal = true;
            r.Host.StartNewGame();
            Assert.IsTrue(dialog.IsOpen);
            r.Host.ExitToMenu();
            Assert.IsFalse(dialog.IsOpen);
            Assert.AreEqual(GameStage.Menu, r.Host.Stage);
            Assert.AreEqual(1, r.Unloads);
            Assert.Zero(r.Listeners("MorningContinueClicked"));
        }

        /// <summary>Без окна отказ записи прерывает запуск, исключая продолжение в обход сохранения.</summary>
        [Test]
        public void MissingRetryWindowReturnsToMenu()
        {
            using var r = new ShopDayRig();
            r.Connect();
            r.Storage.FailFinal = true;
            r.Host.StartNewGame();
            Assert.AreEqual(GameStage.Menu, r.Host.Stage);
            Assert.AreEqual(1, r.Unloads);
            Assert.Zero(r.Listeners("MorningContinueClicked"));
        }

        /// <summary>Итоги остаются в памяти, а диск получает утро только при успешном восстановлении.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void LastVisitRestoresOnlyDisk(bool fail)
        {
            using var r = new ShopDayRig();
            r.Connect(game: true);
            r.Host.StartNewGame();
            var morning = r.Storage.FinalDayJson;
            r.Click("MorningContinueClicked");
            var before = r.Storage.AutosaveJson;
            Assert.AreNotEqual(morning, before);
            r.Storage.FailAuto = fail;
            var writes = r.Storage.AutoAttempts;
            r.Serve();
            Assert.AreEqual(writes + 1, r.Storage.AutoAttempts);
            Assert.AreEqual(fail, r.Host.SaveFailed);
            Assert.AreEqual(fail ? before : morning, r.Storage.AutosaveJson);
            Assert.AreEqual(DayProgressStage.DayCompleted, r.Progress.DayStage);
            Assert.AreEqual(1, r.Progress.ServedCount);
            Assert.Greater(r.Host.Coins, 100);
            Assert.AreEqual(4, r.Inventory.CountOf("ing_oil"));
            CollectionAssert.AreEqual(new[] { true, false, true, false }, r.Busy);
        }
    }
}
