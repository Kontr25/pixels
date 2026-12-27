using System;
using System.Collections;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Game.Host;
using Game.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Node02.Tests
{
    /// <summary>Проверяет очистку через настоящий файловый носитель в отдельном временном каталоге.</summary>
    public sealed class CleanStartTests
    {
        /// <summary>Уникальный корень одного сценария.</summary>
        private string _root;

        /// <summary>Путь к файлам тестового игрока.</summary>
        private PlayerSaveLayout _layout;

        /// <summary>Данные нового игрока в памяти.</summary>
        private PlayerStartingDataAsset _start;

        /// <summary>Хранилище с двумя попытками удаления.</summary>
        private FilePlayerStateStorage _storage;

        /// <summary>Оставляет Saves отсутствующей до первого обращения.</summary>
        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "shop_" + Guid.NewGuid().ToString("N"));
            _layout = new PlayerSaveLayout(Path.Combine(_root, "Saves"), 2, 1);
            _storage = new FilePlayerStateStorage(_layout.Root, 2, 1);
            _start = ScriptableObject.CreateInstance<PlayerStartingDataAsset>();
        }

        /// <summary>Удаляет только временные данные этого запуска.</summary>
        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_start);
            if (Directory.Exists(_root))
                Directory.Delete(_root, true);
        }

        /// <summary>Проверяет очистку, сброс игрока и чтение первой спокойной точки.</summary>
        [UnityTest]
        public IEnumerator MissingFolderAllowsFirstSave()
        {
            var clear = Wait(_storage.ClearAllAsync());
            yield return Until(clear);
            Assert.IsTrue(clear.Result);
            Assert.IsFalse(Directory.Exists(_layout.Root));
            var player = new FakeScenePlayer();
            using var host = new GameHost(player, _start, _storage);
            var prepare = Wait(host.PrepareNewGameAsync());
            yield return Until(prepare);
            Assert.IsTrue(prepare.Result);
            Assert.AreEqual(1, player.ResetCount);
            Assert.IsFalse(Directory.Exists(_layout.Root));
            host.StartNewGame();
            host.EnterShopDay();
            host.ApplyCurrenciesDelta(17, 3);
            var read = Wait(host.TryLoadAutosaveAsync());
            yield return Until(read);
            Assert.AreEqual(PlayerStateReadResult.Ok, read.Result.Result);
            Assert.AreEqual(_start.StartingCoins + 17, read.Result.Snapshot.Coins);
            Assert.AreEqual(_start.StartingLust + 3, read.Result.Snapshot.Lust);
        }

        /// <summary>Отсутствие папки точек, файла или временной копии допустимо.</summary>
        [UnityTest]
        public IEnumerator MissingCheckpointAndTempAreAlreadyDeleted()
        {
            Directory.CreateDirectory(_layout.Root);
            var clear = Wait(_storage.ClearAllAsync());
            yield return Until(clear);
            Assert.IsTrue(clear.Result);
            var missing = Wait(_storage.DeleteCheckpointAsync("point"));
            yield return Until(missing);
            Assert.IsTrue(missing.Result);
            Assert.IsFalse(Directory.Exists(_layout.CheckpointsFolder));
            Directory.CreateDirectory(_layout.CheckpointsFolder);
            var empty = Wait(_storage.DeleteCheckpointAsync("point"));
            yield return Until(empty);
            Assert.IsTrue(empty.Result);
            var foreign = Path.Combine(_layout.Root, "keep.txt");
            File.WriteAllText(foreign, "keep");
            var again = Wait(_storage.ClearAllAsync());
            yield return Until(again);
            Assert.IsTrue(again.Result);
            Assert.AreEqual("keep", File.ReadAllText(foreign));
        }

        /// <summary>Блокировка точки финала сохраняет игрока и прежнее автосохранение.</summary>
        [UnityTest]
        public IEnumerator LockedFinalFileStopsReset()
        {
            Directory.CreateDirectory(_layout.Root);
            var player = new FakeScenePlayer();
            using var host = new GameHost(player, _start, _storage);
            var snapshot = new PlayerStateSnapshot { Coins = 777, Lust = 4 };
            snapshot.Sections.Add(new PlayerSectionSnapshot { Key = "test", Payload = "{}" });
            var saved = Wait(_storage.WriteAutosaveAsync(snapshot));
            yield return Until(saved);
            Assert.IsTrue(saved.Result);
            var before = File.ReadAllText(_layout.AutosavePath);
            using (File.Open(_layout.FinalDayStartPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                LogAssert.Expect(LogType.Error, new Regex("Не удалось удалить .*final_day_start"));
                var prepare = Wait(host.PrepareNewGameAsync());
                yield return Until(prepare);
                Assert.IsFalse(prepare.Result);
                Assert.AreEqual(0, player.ResetCount);
                Assert.AreEqual(before, File.ReadAllText(_layout.AutosavePath));
            }
        }

        /// <summary>Переводит одноразовое ожидание Unity в задачу для проверки результата.</summary>
        private static async Task<T> Wait<T>(Awaitable<T> operation) => await operation;

        /// <summary>Ограничивает ожидание фоновой операции.</summary>
        private static IEnumerator Until(Task task)
        {
            var deadline = Time.realtimeSinceStartup + 10;
            while (!task.IsCompleted && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsTrue(task.IsCompleted);
            Assert.IsFalse(task.IsFaulted, task.Exception?.ToString());
        }
    }
}
