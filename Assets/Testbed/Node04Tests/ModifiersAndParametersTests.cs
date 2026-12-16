using System.Collections.Generic;
using Game.Modifiers;
using Game.Shop;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Node04.Tests
{
    /// <summary>
    /// Модульные проверки Game.Modifiers и VisitParametersCalculator: формула 5Б, снятие источника без мутации
    /// конфигов (Inv-1), защитные границы (Inv-2), приоритетная награда 3А + 5Б и фильтрация невалидных записей.
    /// </summary>
    public sealed class ModifiersAndParametersTests
    {
        /// <summary>
        /// Проверяет формулу 5Б (База * (1 + Σ%/100) + Σплоских) и независимость от порядка источников.
        /// </summary>
        [Test]
        public void ModifierEvaluator_Formula5B_PercentThenFlat_OrderIndependent()
        {
            var orderA = new List<ModifierEntry>
            {
                new ModifierEntry(ModifierTarget.ServiceTime, ModifierOperation.Percent, 25f, "a"),
                new ModifierEntry(ModifierTarget.ServiceTime, ModifierOperation.Flat, 10f, "b"),
                new ModifierEntry(ModifierTarget.ServiceTime, ModifierOperation.Percent, -5f, "c"),
                new ModifierEntry(ModifierTarget.ServiceTime, ModifierOperation.Flat, -4f, "d")
            };
            var orderB = new List<ModifierEntry>(orderA);
            orderB.Reverse();

            var valueA = ModifierEvaluator.Evaluate(60d, orderA, ModifierTarget.ServiceTime);
            var valueB = ModifierEvaluator.Evaluate(60d, orderB, ModifierTarget.ServiceTime);

            Assert.AreEqual(78d, valueA, 1e-6d);
            Assert.AreEqual(valueA, valueB, 1e-6d);
        }

        /// <summary>
        /// Проверяет Inv-1: регистрация без дублей, снятие источника полностью убирает его вклад, базовые конфиги не мутируются.
        /// </summary>
        [Test]
        public void VisitModifierRegistry_Inv1_UnregisterRemovesContributionWithoutMutatingConfigs()
        {
            using var fixture = new Node04Fixture(biomeServiceTimeSeconds: 60f);
            var visit = new PlannedVisit(fixture.RegularGuest, "skin_reg", fixture.Order);
            var registry = new VisitModifierRegistry();
            var buff = new TestModifierSource(
                new ModifierEntry(ModifierTarget.ServiceTime, ModifierOperation.Percent, 50f, "outfit:maid"),
                new ModifierEntry(ModifierTarget.StartMood, ModifierOperation.Flat, -20f, "outfit:maid"),
                new ModifierEntry(ModifierTarget.CoinsReward, ModifierOperation.Percent, 25f, "outfit:maid"));

            Assert.IsTrue(registry.Register(buff));
            Assert.IsFalse(registry.Register(buff));
            Assert.IsFalse(registry.Register(null));
            Assert.AreEqual(1, registry.Count);

            var context = new VisitModifierContext("biome_1", 0, "day_1", 0, "guest_reg", "skin_reg", "order_1");
            var collectedWithBuff = new List<ModifierEntry>();
            registry.CollectAll(context, collectedWithBuff);
            var withBuff = VisitParametersCalculator.Calculate(fixture.Campaign, fixture.Biome, visit, collectedWithBuff);

            Assert.AreEqual(90f, withBuff.ServiceTimeSeconds, 1e-4f);
            Assert.AreEqual(80, withBuff.StartMood);
            Assert.AreEqual(25f, withBuff.CoinsPercentSum, 1e-4f);

            Assert.IsTrue(registry.Unregister(buff));
            Assert.AreEqual(0, registry.Count);

            var collectedAfter = new List<ModifierEntry>();
            registry.CollectAll(context, collectedAfter);
            var afterRemoval = VisitParametersCalculator.Calculate(fixture.Campaign, fixture.Biome, visit, collectedAfter);

            Assert.AreEqual(60f, afterRemoval.ServiceTimeSeconds, 1e-4f);
            Assert.AreEqual(100, afterRemoval.StartMood);
            Assert.AreEqual(0f, afterRemoval.CoinsPercentSum, 1e-4f);
            Assert.AreEqual(60f, fixture.Biome.ServiceTimeSeconds, 1e-4f);
            Assert.AreEqual(100, fixture.Campaign.MoodMax);
            Assert.AreEqual(25, fixture.Campaign.WrongChoiceMoodPenalty);
        }

        /// <summary>
        /// Проверяет Inv-2: защитные границы времени, StartMood, штрафа за ошибку, расхода и шанса экономии.
        /// </summary>
        [Test]
        public void VisitParametersCalculator_Inv2_ClampsExtremeModifiersToSafeBounds()
        {
            using var fixture = new Node04Fixture(biomeServiceTimeSeconds: 40f);
            var visit = new PlannedVisit(fixture.RegularGuest, "skin_reg", fixture.Order);

            var extremeDebuffs = new List<ModifierEntry>
            {
                new ModifierEntry(ModifierTarget.ServiceTime, ModifierOperation.Percent, -200f, "debuff"),
                new ModifierEntry(ModifierTarget.StartMood, ModifierOperation.Flat, -999f, "debuff"),
                new ModifierEntry(ModifierTarget.WrongChoiceMoodPenalty, ModifierOperation.Flat, -999f, "debuff"),
                new ModifierEntry(ModifierTarget.ResourceConsumption, ModifierOperation.Percent, -300f, "debuff"),
                new ModifierEntry(ModifierTarget.FreeIngredientChance, ModifierOperation.Flat, -50f, "debuff")
            };

            var minParams = VisitParametersCalculator.Calculate(fixture.Campaign, fixture.Biome, visit, extremeDebuffs);
            Assert.IsTrue(minParams.HasTimer);
            Assert.AreEqual(fixture.Campaign.MinServiceTimeSeconds, minParams.ServiceTimeSeconds, 1e-4f);
            Assert.AreEqual(1, minParams.StartMood);
            Assert.AreEqual(1, minParams.WrongChoiceMoodPenalty);
            Assert.AreEqual(0f, minParams.ResourceConsumptionMultiplier, 1e-4f);
            Assert.AreEqual(0f, minParams.FreeIngredientChancePercent, 1e-4f);

            var extremeBuffs = new List<ModifierEntry>
            {
                new ModifierEntry(ModifierTarget.StartMood, ModifierOperation.Flat, 500f, "buff"),
                new ModifierEntry(ModifierTarget.WrongChoiceMoodPenalty, ModifierOperation.Flat, 500f, "buff"),
                new ModifierEntry(ModifierTarget.FreeIngredientChance, ModifierOperation.Flat, 250f, "buff")
            };

            var maxParams = VisitParametersCalculator.Calculate(fixture.Campaign, fixture.Biome, visit, extremeBuffs);
            Assert.AreEqual(fixture.Campaign.MoodMax, maxParams.StartMood);
            Assert.AreEqual(fixture.Campaign.MoodMax, maxParams.WrongChoiceMoodPenalty);
            Assert.AreEqual(100f, maxParams.FreeIngredientChancePercent, 1e-4f);
        }

        /// <summary>
        /// Проверяет отключение таймера (время биома 0, сюжетный гость, DisableTimer на визите) и то,
        /// что модификаторы времени не включают выключенный таймер.
        /// </summary>
        [Test]
        public void VisitParametersCalculator_TimerDisabledCases_ModifiersNeverEnableDisabledTimer()
        {
            using var fixture = new Node04Fixture(biomeServiceTimeSeconds: 60f);
            var plusTime = new List<ModifierEntry>
            {
                new ModifierEntry(ModifierTarget.ServiceTime, ModifierOperation.Flat, 30f, "buff")
            };

            var storyVisit = new PlannedVisit(fixture.StoryGuest, "skin_story", fixture.Order);
            var storyParams = VisitParametersCalculator.Calculate(fixture.Campaign, fixture.Biome, storyVisit, plusTime);
            Assert.IsFalse(storyParams.HasTimer);
            Assert.AreEqual(0f, storyParams.ServiceTimeSeconds, 1e-4f);

            var disabledVisit = new PlannedVisit(fixture.RegularGuest, "skin_reg", fixture.Order, disableTimer: true);
            var disabledParams = VisitParametersCalculator.Calculate(fixture.Campaign, fixture.Biome, disabledVisit, plusTime);
            Assert.IsFalse(disabledParams.HasTimer);
            Assert.AreEqual(0f, disabledParams.ServiceTimeSeconds, 1e-4f);

            using var zeroTimeFixture = new Node04Fixture(biomeServiceTimeSeconds: 0f);
            var regularVisit = new PlannedVisit(zeroTimeFixture.RegularGuest, "skin_reg", zeroTimeFixture.Order);
            var zeroParams = VisitParametersCalculator.Calculate(zeroTimeFixture.Campaign, zeroTimeFixture.Biome, regularVisit, plusTime);
            Assert.IsFalse(zeroParams.HasTimer);
            Assert.AreEqual(0f, zeroParams.ServiceTimeSeconds, 1e-4f);
        }

        /// <summary>
        /// Проверяет порядок расчёта награды 3А + 5Б, нижнюю границу 0 и отсутствие влияния на штрафы провала/отказа.
        /// </summary>
        [Test]
        public void ServiceSession_RewardFormula3APlus5B_AndPenaltiesUnmodified()
        {
            using var fixture = new Node04Fixture(biomeServiceTimeSeconds: 60f);
            var visit = new PlannedVisit(fixture.RegularGuest, "skin_reg", fixture.Order);
            var modifiers = new List<ModifierEntry>
            {
                new ModifierEntry(ModifierTarget.CoinsReward, ModifierOperation.Percent, 25f, "buff"),
                new ModifierEntry(ModifierTarget.CoinsReward, ModifierOperation.Flat, 15f, "buff"),
                new ModifierEntry(ModifierTarget.LustReward, ModifierOperation.Percent, -200f, "debuff")
            };

            var parameters = VisitParametersCalculator.Calculate(fixture.Campaign, fixture.Biome, visit, modifiers);
            var session = new ServiceSession(fixture.Order, fixture.RegularGuest, fixture.Campaign, parameters, new System.Random(1));
            session.CompleteDialog(refused: false);
            session.SelectHypothesis(2);
            session.ConfirmHypothesis();
            session.SelectProduct(1);
            session.CompleteCraft(new CraftResult(CraftOutcomeKind.Succeeded));

            Assert.AreEqual(ServiceResultKind.SuccessIdeal, session.Outcome.ResultKind);
            Assert.AreEqual(265, session.Outcome.CoinsDelta);
            Assert.AreEqual(0, session.Outcome.LustDelta);

            var failSession = new ServiceSession(fixture.Order, fixture.RegularGuest, fixture.Campaign, parameters, new System.Random(1));
            failSession.FailByTimeout();
            Assert.AreEqual(-fixture.Order.FailCoinsPenalty, failSession.Outcome.CoinsDelta);
            Assert.AreEqual(-fixture.Order.FailLustPenalty, failSession.Outcome.LustDelta);

            var refuseSession = new ServiceSession(fixture.Order, fixture.RegularGuest, fixture.Campaign, parameters, new System.Random(1));
            refuseSession.CompleteDialog(refused: true);
            Assert.AreEqual(-fixture.Order.RefuseCoinsPenalty, refuseSession.Outcome.CoinsDelta);
            Assert.AreEqual(-fixture.Order.RefuseLustPenalty, refuseSession.Outcome.LustDelta);
        }

        /// <summary>
        /// Проверяет пропуск невалидных runtime-модификаторов (null, NaN, Percent для FreeIngredientChance) с предупреждением.
        /// </summary>
        [Test]
        public void ModifierEvaluator_InvalidEntries_SkippedWithWarning()
        {
            var entries = new List<ModifierEntry>
            {
                null,
                new ModifierEntry(ModifierTarget.ServiceTime, ModifierOperation.Flat, float.NaN, "bad_nan"),
                new ModifierEntry(ModifierTarget.FreeIngredientChance, ModifierOperation.Percent, 50f, "bad_pct"),
                new ModifierEntry(ModifierTarget.FreeIngredientChance, ModifierOperation.Flat, 30f, "good_flat")
            };

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("пустая запись"));
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("неконечное значение"));
            ModifierEvaluator.SumTarget(entries, ModifierTarget.ServiceTime, out var timePct, out var timeFlat);
            Assert.AreEqual(0d, timePct, 1e-6d);
            Assert.AreEqual(0d, timeFlat, 1e-6d);

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("пустая запись"));
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("FreeIngredientChance"));
            ModifierEvaluator.SumTarget(entries, ModifierTarget.FreeIngredientChance, out var chancePct, out var chanceFlat);
            Assert.AreEqual(0d, chancePct, 1e-6d);
            Assert.AreEqual(30d, chanceFlat, 1e-6d);
        }
    }
}
