using System;
using System.Collections.Generic;
using Game.Economy;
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
    /// Проверки экономии ингредиентов (Inv-6), переносов при FailedTimeout и обратной совместимости сейвов (Inv-8),
    /// валидации новых полей в ShopContentValidator и отображения таймера в ShopHudView.
    /// </summary>
    public sealed class ConsumptionProgressionValidationTests
    {
        /// <summary>
        /// Проверяет Inv-6: равновероятный выбор 1 случайной штуки по всем оставшимся штукам и работу на рецепте из 1 штуки.
        /// </summary>
        [Test]
        public void ResourceConsumptionCalculator_Inv6_SavesOneRandomUnitUniformlyAcrossUnits()
        {
            var singleUnit = new List<IngredientAmount> { new IngredientAmount("ing_herb", 1) };
            var savedSingle = ResourceConsumptionCalculator.CalculateConsumption(
                singleUnit,
                consumptionMultiplier: 1f,
                ResourceRoundingMode.RoundUp,
                freeIngredientChancePercent: 100f,
                new System.Random(42));
            Assert.AreEqual(0, savedSingle.Count, "При 100% шансе рецепт из 1 штуки должен стать бесплатным.");

            var recipe = new List<IngredientAmount>
            {
                new IngredientAmount("ing_herb", 2),
                new IngredientAmount("ing_oil", 1)
            };
            var rng = new System.Random(12345);
            var herbSavedCount = 0;
            var oilSavedCount = 0;
            const int iterations = 3000;

            for (var i = 0; i < iterations; i++)
            {
                var result = ResourceConsumptionCalculator.CalculateConsumption(
                    recipe,
                    consumptionMultiplier: 1f,
                    ResourceRoundingMode.RoundUp,
                    freeIngredientChancePercent: 100f,
                    rng);

                var herbAmount = 0;
                var oilAmount = 0;

                for (var j = 0; j < result.Count; j++)
                {
                    if (result[j].IngredientId == "ing_herb")
                        herbAmount = result[j].Amount;
                    else if (result[j].IngredientId == "ing_oil")
                        oilAmount = result[j].Amount;
                }

                Assert.AreEqual(2, herbAmount + oilAmount, "Должна экономиться ровно 1 единица.");

                if (herbAmount == 1 && oilAmount == 1)
                    herbSavedCount++;
                else if (herbAmount == 2 && oilAmount == 0)
                    oilSavedCount++;
                else
                    Assert.Fail("Неожиданное распределение остатка рецепта.");
            }

            var herbShare = (double)herbSavedCount / iterations;
            var oilShare = (double)oilSavedCount / iterations;
            Assert.That(herbShare, Is.InRange(0.60d, 0.73d), $"Доля экономии Травы (2/3): {herbShare:F3}");
            Assert.That(oilShare, Is.InRange(0.27d, 0.40d), $"Доля экономии Масла (1/3): {oilShare:F3}");
        }

        /// <summary>
        /// Проверяет Inv-8: FailedTimeout увеличивает FailedCount, переносит заскриптованный визит с сохранением
        /// DisableTimer и VisitModifiers, а старые сохранения без этих полей читаются без ошибок.
        /// </summary>
        [Test]
        public void ProgressionSection_Inv8_FailedTimeoutRetriesWithModifiersAndReadsOldSave()
        {
            using var fixture = new Node04Fixture(biomeServiceTimeSeconds: 60f);
            var slotMods = new[]
            {
                new ModifierEntry(ModifierTarget.StartMood, ModifierOperation.Flat, -20f, "slot:sv_1"),
                new ModifierEntry(ModifierTarget.CoinsReward, ModifierOperation.Percent, 30f, "slot:sv_1")
            };
            var scriptedVisit = new PlannedVisit(
                fixture.ScriptedGuest,
                "skin_scripted",
                fixture.Order,
                scriptedVisitId: "sv_1",
                retriesRemainingOnFail: 2,
                lastValidDayIndex: 1,
                retryPlacement: VisitQueuePlacement.First,
                retryPlacementIndex: 1,
                disableTimer: true,
                visitModifiers: slotMods);

            var progression = new ProgressionSection();
            progression.BeginDay(0, 0, new[] { scriptedVisit });

            var timeoutOutcome = new ServiceOutcome(
                ServiceResultKind.FailedTimeout,
                string.Empty,
                -25,
                -10,
                string.Empty,
                string.Empty,
                string.Empty,
                "leave_key");
            progression.RecordVisitCompleted(timeoutOutcome, scriptedVisit, "biome_1", 0, 2);

            Assert.AreEqual(1, progression.FailedCount);
            Assert.AreEqual(1, progression.PendingRetries.Count);
            var retry = progression.PendingRetries[0];
            Assert.IsTrue(retry.DisableTimer);
            Assert.AreEqual(2, retry.VisitModifiers.Count);
            Assert.AreEqual(ModifierTarget.StartMood, retry.VisitModifiers[0].Target);

            var payload = progression.WritePayload();
            var reloaded = new ProgressionSection();
            reloaded.ReadPayload(payload);

            Assert.AreEqual(1, reloaded.PendingRetries.Count);
            Assert.IsTrue(reloaded.PendingRetries[0].DisableTimer);
            Assert.AreEqual(2, reloaded.PendingRetries[0].VisitModifiers.Count);

            var noRepeat = new ShopNoRepeatSection();
            var day2Visits = DayQueueBuilder.Build(
                fixture.Biome,
                fixture.Day2,
                1,
                fixture.GuestCatalog,
                noRepeat,
                reloaded.GetDueRetries("biome_1", 1),
                new System.Random(1));

            Assert.IsTrue(day2Visits[0].IsRetry);
            Assert.IsTrue(day2Visits[0].DisableTimer);
            Assert.AreEqual(2, day2Visits[0].VisitModifiers.Count);

            const string legacyJson =
                "{\"BiomeIndex\":0,\"DayIndex\":0,\"DayStage\":2,\"NextVisitIndex\":0,"
                + "\"ServedCount\":0,\"RefusedCount\":0,\"FailedCount\":0,\"TotalCoinsDelta\":0,\"TotalLustDelta\":0,"
                + "\"ActiveDayVisits\":[{\"GuestId\":\"guest_reg\",\"SkinId\":\"skin_reg\",\"OrderId\":\"order_1\","
                + "\"ScriptedVisitId\":\"\",\"PostServiceInteractiveId\":\"\",\"IsRetry\":false,"
                + "\"RetriesRemainingOnFail\":0,\"LastValidDayIndex\":-1,\"RetryPlacement\":0,\"RetryPlacementIndex\":1}],"
                + "\"PendingRetries\":[{\"ScriptedVisitId\":\"sv_1\",\"OriginBiomeId\":\"biome_1\","
                + "\"GuestId\":\"guest_scripted\",\"SkinId\":\"skin_scripted\",\"OrderId\":\"order_1\","
                + "\"PostServiceInteractiveId\":\"\",\"Placement\":1,\"PlacementIndex\":1,\"RetriesRemaining\":1,"
                + "\"ScheduledDayIndex\":1,\"LastValidDayIndex\":1}]}";

            var legacySection = new ProgressionSection();
            Assert.DoesNotThrow(() => legacySection.ReadPayload(legacyJson));
            Assert.AreEqual(1, legacySection.ActiveDayVisits.Count);
            Assert.IsFalse(legacySection.ActiveDayVisits[0].DisableTimer);
            Assert.IsNotNull(legacySection.ActiveDayVisits[0].VisitModifiers);
            Assert.AreEqual(0, legacySection.ActiveDayVisits[0].VisitModifiers.Count);
            Assert.AreEqual(1, legacySection.PendingRetries.Count);
            Assert.IsFalse(legacySection.PendingRetries[0].DisableTimer);
            Assert.IsNotNull(legacySection.PendingRetries[0].VisitModifiers);
            Assert.AreEqual(0, legacySection.PendingRetries[0].VisitModifiers.Count);
        }

        /// <summary>
        /// Проверяет ShopContentValidator: ошибка при Percent для FreeIngredientChance, NaN, отрицательном времени и порогах.
        /// </summary>
        [Test]
        public void ShopContentValidator_DetectsInvalidTimerAndModifierConfigs()
        {
            using var fixture = new Node04Fixture(biomeServiceTimeSeconds: 60f);
            var validReport = ShopContentValidator.Validate(fixture.IdCatalog, fixture.GuestCatalog, fixture.Campaign);
            Assert.IsTrue(validReport.IsValid, string.Join("\n", validReport.Problems));

            Node04Fixture.SetField(fixture.Biome, "_serviceTimeSeconds", -5f);
            Node04Fixture.SetField(fixture.Campaign, "_minServiceTimeSeconds", 0.5f);
            Node04Fixture.SetField(fixture.Campaign, "_maxTimerTickDeltaSeconds", 0f);
            Node04Fixture.SetField(fixture.Order, "_visitModifiers", new List<ModifierEntry>
            {
                new ModifierEntry(ModifierTarget.FreeIngredientChance, ModifierOperation.Percent, 25f, "bad_free_pct"),
                new ModifierEntry(ModifierTarget.ServiceTime, ModifierOperation.Flat, float.NaN, "bad_nan")
            });

            var invalidReport = ShopContentValidator.Validate(fixture.IdCatalog, fixture.GuestCatalog, fixture.Campaign);
            Assert.IsFalse(invalidReport.IsValid);

            var joined = string.Join("\n", invalidReport.Problems);
            StringAssert.Contains("ServiceTimeSeconds", joined);
            StringAssert.Contains("MinServiceTimeSeconds", joined);
            StringAssert.Contains("MaxTimerTickDeltaSeconds", joined);
            StringAssert.Contains("FreeIngredientChance", joined);
            StringAssert.Contains("конечным числом", joined);
        }

        /// <summary>
        /// Проверяет ShopHudView: вывод целых секунд через CeilToInt, переключение Normal/Warning/Hidden и fillAmount.
        /// </summary>
        [Test]
        public void ShopHudView_TimerDisplay_CeilToIntAndWarningThreshold()
        {
            Assert.IsFalse(Application.isPlaying, "Тест должен запускаться в EditMode.");

            var previewScene = EditorSceneManager.NewPreviewScene();
            try
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Content/Prefabs/ShopDay/ShopDayScreen.prefab");
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, previewScene);
                var hud = instance.GetComponentInChildren<ShopHudView>(true);
                Assert.IsNotNull(hud);

                var swField = typeof(ShopHudView).GetField("_timerStateSwitcher", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var textField = typeof(ShopHudView).GetField("_timerValueText", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var fillField = typeof(ShopHudView).GetField("_timerFillImage", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

                var switcher = (Vortex.Tools.UI.StateSwitcher.UIStateSwitcher)swField.GetValue(hud);
                var text = (TMPro.TMP_Text)textField.GetValue(hud);
                var fill = (UnityEngine.UI.Image)fillField.GetValue(hud);

                Assert.IsNotNull(switcher);
                Assert.IsNotNull(text);
                Assert.IsNotNull(fill);

                hud.SetTimer(42.1f, 60f);
                Assert.AreEqual((int)ServiceTimerState.Normal, switcher.State);
                Assert.AreEqual("43", text.text);
                Assert.AreEqual(42.1f / 60f, fill.fillAmount, 1e-3f);

                hud.SetTimer(0.3f, 60f);
                Assert.AreEqual((int)ServiceTimerState.Warning, switcher.State);
                Assert.AreEqual("1", text.text);

                hud.HideTimer();
                Assert.AreEqual((int)ServiceTimerState.Hidden, switcher.State);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }
    }
}
