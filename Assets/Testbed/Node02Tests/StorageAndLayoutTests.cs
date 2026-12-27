using System;
using System.Collections;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Game.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Node02.Tests
{
    /// <summary>
    /// Временные автопроверки файлового носителя <see cref="FilePlayerStateStorage"/>
    /// и разметки <see cref="PlayerSaveLayout"/> во временной папке на диске.
    /// </summary>
    public sealed class StorageAndLayoutTests
    {
        /// <summary>
        /// Путь к изолированной временной папке каждого теста.
        /// </summary>
        private string _tempFolder;

        /// <summary>
        /// Создаёт новую уникальную временную папку перед каждым тестом.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _tempFolder = Path.Combine(Path.GetTempPath(), "pixels_node02_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempFolder);
        }

        /// <summary>
        /// Удаляет временную папку после каждого теста.
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            if (!string.IsNullOrEmpty(_tempFolder) && Directory.Exists(_tempFolder))
                Directory.Delete(_tempFolder, true);
        }

        /// <summary>
        /// Проверяет белый список идентификаторов контрольных точек и запрет зарезервированных имён Windows.
        /// </summary>
        [Test]
        public void CheckpointIdWhitelist_AcceptsValidAndRejectsUnsafeAndReserved()
        {
            Assert.IsTrue(PlayerSaveLayout.IsValidCheckpointId("a"));
            Assert.IsTrue(PlayerSaveLayout.IsValidCheckpointId("quest_kurt-01"));
            Assert.IsTrue(PlayerSaveLayout.IsValidCheckpointId(new string('x', 64)));

            var rejected = new[]
            {
                null,
                "",
                " ",
                "..",
                "../escape",
                "sub/dir",
                "sub\\dir",
                "UpperCase",
                "quest.json",
                "quest name",
                "квест",
                new string('a', 65),
                "con",
                "prn",
                "aux",
                "nul",
                "com1",
                "com9",
                "lpt1",
                "lpt9"
            };

            for (var index = 0; index < rejected.Length; index++)
                Assert.IsFalse(
                    PlayerSaveLayout.IsValidCheckpointId(rejected[index]),
                    $"Ожидался отказ для '{rejected[index]}'.");
        }

        /// <summary>Снимает временную блокировку до исчерпания попыток чтения.</summary>
        [UnityTest]
        public IEnumerator FileStorage_RetriesLockedRead()
        {
            var storage = new FilePlayerStateStorage(_tempFolder, 20, 20);
            var path = Path.Combine(_tempFolder, PlayerSaveLayout.AutosaveFileName);
            File.WriteAllText(path, JsonUtility.ToJson(CreateValidSnapshot(80, 5, "ok")));
            Task<PlayerStateRead> read;
            using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                read = Wait(storage.ReadAutosaveAsync());
                var delay = Task.Delay(70);
                while (!delay.IsCompleted) yield return null;
            }

            while (!read.IsCompleted) yield return null;
            Assert.AreEqual(PlayerStateReadResult.Ok, read.Result.Result);
            Assert.AreEqual(80, read.Result.Snapshot.Coins);
        }

        /// <summary>
        /// Проверяет атомарную запись и чтение автосохранения, финальной точки и контрольной точки, а также ClearAll.
        /// </summary>
        [UnityTest]
        public IEnumerator FileStorage_RoundTripAndClearAll_LeavesNoTempFilesAndPreservesForeign()
        {
            var storage = new FilePlayerStateStorage(_tempFolder, 5, 20);
            var snapshot = CreateValidSnapshot(120, 45, "v1");

            var hasInitial = Wait(storage.HasAutosaveAsync());
            while (!hasInitial.IsCompleted) yield return null;
            Assert.IsFalse(hasInitial.Result);

            var writeAuto = Wait(storage.WriteAutosaveAsync(snapshot));
            while (!writeAuto.IsCompleted) yield return null;
            Assert.IsTrue(writeAuto.Result);
            Assert.IsFalse(File.Exists(Path.Combine(_tempFolder, "autosave.json.tmp")));

            var writeFinal = Wait(storage.WriteFinalDayStartAsync(CreateValidSnapshot(50, 10, "final")));
            while (!writeFinal.IsCompleted) yield return null;
            Assert.IsTrue(writeFinal.Result);

            var writeCp = Wait(storage.WriteCheckpointAsync("quest_kurt", CreateValidSnapshot(77, 22, "cp")));
            while (!writeCp.IsCompleted) yield return null;
            Assert.IsTrue(writeCp.Result);

            var foreignFile = Path.Combine(_tempFolder, "readme_foreign.txt");
            File.WriteAllText(foreignFile, "keep");
            var abandonedTmp = Path.Combine(_tempFolder, "autosave.json.tmp");
            File.WriteAllText(abandonedTmp, "{broken");

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("чужой файл|Временный файл"));
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("чужой файл|Временный файл"));
            var restarted = new FilePlayerStateStorage(_tempFolder, 5, 20);
            var hasAfter = Wait(restarted.HasAutosaveAsync());
            while (!hasAfter.IsCompleted) yield return null;
            Assert.IsTrue(hasAfter.Result);

            var readAuto = Wait(storage.ReadAutosaveAsync());
            while (!readAuto.IsCompleted) yield return null;
            Assert.AreEqual(PlayerStateReadResult.Ok, readAuto.Result.Result);
            Assert.AreEqual(120, readAuto.Result.Snapshot.Coins);

            var readCp = Wait(storage.ReadCheckpointAsync("quest_kurt"));
            while (!readCp.IsCompleted) yield return null;
            Assert.AreEqual(PlayerStateReadResult.Ok, readCp.Result.Result);
            Assert.AreEqual(77, readCp.Result.Snapshot.Coins);

            var clear = Wait(storage.ClearAllAsync());
            while (!clear.IsCompleted) yield return null;
            Assert.IsTrue(clear.Result);
            Assert.IsFalse(File.Exists(Path.Combine(_tempFolder, "autosave.json")));
            Assert.IsFalse(File.Exists(Path.Combine(_tempFolder, "final_day_start.json")));
            Assert.IsFalse(Directory.Exists(Path.Combine(_tempFolder, "checkpoints")));
            Assert.IsTrue(File.Exists(foreignFile));
        }

        /// <summary>
        /// Проверяет, что битый JSON и битая секция возвращают Unreadable и не изменяют файл на диске.
        /// </summary>
        [UnityTest]
        public IEnumerator FileStorage_CorruptJsonAndCorruptSection_ReturnUnreadableWithoutTouchingFile()
        {
            var storage = new FilePlayerStateStorage(_tempFolder, 3, 10);
            var autosavePath = Path.Combine(_tempFolder, "autosave.json");

            const string brokenJson = "{ \"Coins\": 10, broken";
            File.WriteAllText(autosavePath, brokenJson);

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Повреждено автосохранение"));
            var readBroken = Wait(storage.ReadAutosaveAsync());
            while (!readBroken.IsCompleted) yield return null;
            Assert.AreEqual(PlayerStateReadResult.Unreadable, readBroken.Result.Result);
            Assert.AreEqual(brokenJson, File.ReadAllText(autosavePath));

            var badSectionSnapshot = new PlayerStateSnapshot
            {
                Coins = 10,
                Lust = 5
            };
            badSectionSnapshot.Sections.Add(new PlayerSectionSnapshot
            {
                Key = "shop_progression",
                Payload = "{corrupted_section"
            });
            var badSectionJson = JsonUtility.ToJson(badSectionSnapshot);
            File.WriteAllText(autosavePath, badSectionJson);

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Повреждено автосохранение"));
            var readBadSection = Wait(storage.ReadAutosaveAsync());
            while (!readBadSection.IsCompleted) yield return null;
            Assert.AreEqual(PlayerStateReadResult.Unreadable, readBadSection.Result.Result);
            Assert.AreEqual(badSectionJson, File.ReadAllText(autosavePath));
        }

        /// <summary>
        /// Проверяет повторы подмены файла при кратковременной блокировке файла системой.
        /// </summary>
        [Test]
        public void SaveLayout_ReplaceFile_RetriesWhenTargetIsBrieflyLocked()
        {
            var layout = new PlayerSaveLayout(_tempFolder, 10, 25);
            var targetPath = layout.AutosavePath;
            File.WriteAllText(targetPath, "initial");

            var lockStream = new FileStream(targetPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            Task.Run(() =>
            {
                Thread.Sleep(60);
                lockStream.Dispose();
            });

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("подменён с попытки"));
            layout.ReplaceFile(targetPath, "updated");

            Assert.AreEqual("updated", File.ReadAllText(targetPath));
            Assert.IsFalse(File.Exists(targetPath + PlayerSaveLayout.TemporarySuffix));
        }

        /// <summary>
        /// Проверяет отказ файлового носителя при невалидном checkpointId без создания файлов на диске.
        /// </summary>
        [UnityTest]
        public IEnumerator FileStorage_InvalidCheckpointId_RejectedWithoutTouchingDisk()
        {
            var storage = new FilePlayerStateStorage(_tempFolder, 3, 10);
            var snapshot = CreateValidSnapshot(10, 5, "x");

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Недопустимый идентификатор"));
            var written = Wait(storage.WriteCheckpointAsync("../escape", snapshot));
            while (!written.IsCompleted) yield return null;
            Assert.IsFalse(written.Result);
            Assert.IsFalse(Directory.Exists(Path.Combine(_tempFolder, "checkpoints")));

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Недопустимый идентификатор"));
            var read = Wait(storage.ReadCheckpointAsync("con"));
            while (!read.IsCompleted) yield return null;
            Assert.AreEqual(PlayerStateReadResult.Unreadable, read.Result.Result);
        }

        /// <summary>
        /// Собирает валидный снимок игрока с одной корректной секцией.
        /// </summary>
        private static PlayerStateSnapshot CreateValidSnapshot(int coins, int lust, string tag)
        {
            var snapshot = new PlayerStateSnapshot
            {
                Coins = coins,
                Lust = lust
            };
            snapshot.Sections.Add(new PlayerSectionSnapshot
            {
                Key = "test_section",
                Payload = "{\"Tag\":\"" + tag + "\"}"
            });
            return snapshot;
        }

        /// <summary>
        /// Запускает Awaitable и возвращает его как Task для пошагового ожидания в UnityTest.
        /// </summary>
        private static async Task<T> Wait<T>(Awaitable<T> awaitable)
        {
            return await awaitable;
        }
    }
}
