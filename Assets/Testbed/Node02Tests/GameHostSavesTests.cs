using System;
using System.Collections;
using System.Threading.Tasks;
using Game.Host;
using Game.Player;
using Game.Shop;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Node02.Tests
{
    /// <summary>
    /// Временные автопроверки хозяина игры <see cref="GameHost"/> с носителем в памяти:
    /// группировка <see cref="GameHost.ChangeTogether"/>, блокировка при сбое, схлопывание очереди,
    /// контрольные точки с одноразовым откатом и служебная точка начала финального дня (1Б).
    /// </summary>
    public sealed class GameHostSavesTests
    {
        /// <summary>
        /// Создаваемый в памяти ассет стартовых данных игрока.
        /// </summary>
        private PlayerStartingDataAsset _startingData;

        /// <summary>
        /// Подготавливает временный ассет стартовых валют перед каждым тестом.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _startingData = ScriptableObject.CreateInstance<PlayerStartingDataAsset>();
            _startingData.Configure(100, 20);
        }

        /// <summary>
        /// Освобождает временный ассет после каждого теста.
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            if (_startingData != null)
                UnityEngine.Object.DestroyImmediate(_startingData);
        }

        /// <summary>
        /// Проверяет, что ChangeTogether пишет один снимок, а исключение внутри группы ставит SavesBlocked = true.
        /// </summary>
        [UnityTest]
        public IEnumerator ChangeTogether_WritesOnceAndBlocksSavesOnException()
        {
            var scenes = new FakeScenePlayer();
            var storage = new MemoryPlayerStateStorage();
            var host = new GameHost(scenes, _startingData, storage);
            host.AttachSection(new ProgressionSection());
            host.StartNewGame();
            host.EnterShopDay();

            host.ChangeTogether(() =>
            {
                host.ApplyCurrenciesDelta(30, 5);
                host.ChangeSection<ProgressionSection>(section => section.ClearPendingRetries());
            });

            var idle1 = WaitVoid(host.WaitSaveIdleAsync());
            while (!idle1.IsCompleted) yield return null;
            Assert.AreEqual(1, storage.AutosaveWriteCount);
            Assert.IsFalse(host.SavesBlocked);

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("сохранения заблокированы"));
            LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("simulated_failure"));
            Assert.Throws<InvalidOperationException>(() =>
            {
                host.ChangeTogether(() =>
                {
                    host.ApplyCurrenciesDelta(10, 0);
                    throw new InvalidOperationException("simulated_failure");
                });
            });

            Assert.IsTrue(host.SavesBlocked);

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("сохранения заблокированы"));
            host.WriteCalmPoint();
            var idle2 = WaitVoid(host.WaitSaveIdleAsync());
            while (!idle2.IsCompleted) yield return null;
            Assert.AreEqual(1, storage.AutosaveWriteCount);

            var prep = Wait(host.PrepareNewGameAsync());
            while (!prep.IsCompleted) yield return null;
            Assert.IsTrue(prep.Result);
            Assert.IsFalse(host.SavesBlocked);
        }

        /// <summary>
        /// Проверяет схлопывание нескольких спокойных точек в GameSaveQueue, пока идёт первая запись.
        /// </summary>
        [UnityTest]
        public IEnumerator SaveQueue_CollapsesMultiplePendingSnapshotsIntoLatest()
        {
            var scenes = new FakeScenePlayer();
            var storage = new MemoryPlayerStateStorage();
            var host = new GameHost(scenes, _startingData, storage);
            host.StartNewGame();
            host.EnterShopDay();

            var gate = new AwaitableCompletionSource();
            storage.AutosaveWriteGate = gate;

            host.ApplyCurrenciesDelta(10, 0);
            host.ApplyCurrenciesDelta(20, 0);
            host.ApplyCurrenciesDelta(30, 0);
            host.ApplyCurrenciesDelta(40, 0);

            gate.SetResult();
            var idle = WaitVoid(host.WaitSaveIdleAsync());
            while (!idle.IsCompleted) yield return null;

            Assert.AreEqual(2, storage.AutosaveWriteCount);
            var read = Wait(storage.ReadAutosaveAsync());
            while (!read.IsCompleted) yield return null;
            Assert.AreEqual(PlayerStateReadResult.Ok, read.Result.Result);
            Assert.AreEqual(200, read.Result.Snapshot.Coins);
        }

        /// <summary>
        /// Проверяет сохранение контрольной точки, её изоляцию от автосохранений, одноразовый откат
        /// и безопасный отказ при отсутствующей или повреждённой контрольной точке.
        /// </summary>
        [UnityTest]
        public IEnumerator Checkpoint_SaveAndOneShotRollback_AndRejectCorruptWithoutHarm()
        {
            var scenes = new FakeScenePlayer();
            var storage = new MemoryPlayerStateStorage();
            var host = new GameHost(scenes, _startingData, storage);
            var rollbackEvents = 0;
            host.RollbackRequested += () => rollbackEvents++;

            host.StartNewGame();
            host.EnterShopDay();
            scenes.WriteVariable(new SceneVariable("kurt_flag", SceneVariableKind.Flag, bool.TrueString));
            host.ApplyCurrenciesDelta(50, 10);

            var saved = Wait(host.SaveCheckpointAsync("kurt_deadline"));
            while (!saved.IsCompleted) yield return null;
            Assert.IsTrue(saved.Result);

            scenes.WriteVariable(new SceneVariable("kurt_flag", SceneVariableKind.Flag, bool.FalseString));
            host.ApplyCurrenciesDelta(999, 100);
            var idle = WaitVoid(host.WaitSaveIdleAsync());
            while (!idle.IsCompleted) yield return null;

            Assert.IsTrue(storage.HasRawCheckpoint("kurt_deadline"));

            storage.InjectRawCheckpoint("broken_cp", "{not_json");
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Откат к контрольной точке"));
            var badRollback = Wait(host.RollbackToCheckpointAsync("broken_cp"));
            while (!badRollback.IsCompleted) yield return null;
            Assert.IsFalse(badRollback.Result);
            Assert.AreEqual(1149, host.Coins);
            Assert.AreEqual(GameStage.ShopDay, host.Stage);

            var rollback = Wait(host.RollbackToCheckpointAsync("kurt_deadline"));
            while (!rollback.IsCompleted) yield return null;
            Assert.IsTrue(rollback.Result);
            Assert.AreEqual(1, rollbackEvents);
            Assert.AreEqual(150, host.Coins);
            Assert.AreEqual(30, host.Lust);
            Assert.IsFalse(storage.HasRawCheckpoint("kurt_deadline"));
            Assert.IsTrue(scenes.TryReadVariable("kurt_flag", out var restoredVar));
            Assert.AreEqual(bool.TrueString, restoredVar.Value);

            var autoAfterRollback = Wait(storage.ReadAutosaveAsync());
            while (!autoAfterRollback.IsCompleted) yield return null;
            Assert.AreEqual(PlayerStateReadResult.Ok, autoAfterRollback.Result.Result);
            Assert.AreEqual(150, autoAfterRollback.Result.Snapshot.Coins);

            host.EnterShopDay();
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Откат к контрольной точке"));
            var secondRollback = Wait(host.RollbackToCheckpointAsync("kurt_deadline"));
            while (!secondRollback.IsCompleted) yield return null;
            Assert.IsFalse(secondRollback.Result);
        }

        /// <summary>
        /// Проверяет механизм служебной точки начала финального дня (решение 1Б):
        /// по завершении финала автосохранение откатывается к исходным валютам и колодам начала финального дня.
        /// </summary>
        [UnityTest]
        public IEnumerator FinalDayStart_RestoresAutosaveToInitialFinalDaySnapshot()
        {
            var scenes = new FakeScenePlayer();
            var storage = new MemoryPlayerStateStorage();
            var host = new GameHost(scenes, _startingData, storage);
            host.AttachSection(new ShopNoRepeatSection());

            host.StartNewGame();
            host.EnterShopDay();

            var saveStart = Wait(host.SaveFinalDayStartAsync());
            while (!saveStart.IsCompleted) yield return null;
            Assert.IsTrue(saveStart.Result);

            host.ChangeTogether(() => host.ApplyCurrenciesDelta(75, 15), writeAutosave: false);
            Assert.AreEqual(175, host.Coins);

            var restored = Wait(host.RestoreFinalDayStartToAutosaveAsync());
            while (!restored.IsCompleted) yield return null;
            Assert.IsTrue(restored.Result);

            var loaded = Wait(host.TryLoadAutosaveAsync());
            while (!loaded.IsCompleted) yield return null;
            Assert.AreEqual(PlayerStateReadResult.Ok, loaded.Result.Result);
            Assert.AreEqual(100, loaded.Result.Snapshot.Coins);
            Assert.AreEqual(20, loaded.Result.Snapshot.Lust);
        }

        /// <summary>
        /// Ожидает Awaitable с возвращаемым значением как Task.
        /// </summary>
        private static async Task<T> Wait<T>(Awaitable<T> awaitable)
        {
            return await awaitable;
        }

        /// <summary>
        /// Ожидает Awaitable без результата как Task.
        /// </summary>
        private static async Task WaitVoid(Awaitable awaitable)
        {
            await awaitable;
        }
    }
}
