using System;
using System.Collections.Generic;
using Game.Shop;
using NUnit.Framework;
using UnityEngine;

namespace Game.Node02.Tests
{
    /// <summary>
    /// Временные автопроверки сборки очереди <see cref="DayQueueBuilder"/> и раздела прогрессии
    /// <see cref="ProgressionSection"/>: пул биома, приоритет коллизий позиций, переносы заскриптованных,
    /// сброс переносов при смене биома, восстановление середины дня и резервная пересборка (Inv-1, Inv-3, Inv-4, Inv-5).
    /// </summary>
    public sealed class ProgressionAndQueueTests
    {
        /// <summary>
        /// Созданные на время теста ScriptableObject для гарантированного освобождения.
        /// </summary>
        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        /// <summary>
        /// Освобождает все временные ScriptableObject после каждого теста.
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            for (var index = 0; index < _created.Count; index++)
                if (_created[index] != null)
                    UnityEngine.Object.DestroyImmediate(_created[index]);

            _created.Clear();
        }

        /// <summary>
        /// Проверяет размер очереди и приоритет коллизий позиций (Story → Scripted → PendingRetries)
        /// поверх числа рядовых гостей из пула биома через общую колоду без повторов.
        /// </summary>
        [Test]
        public void DayQueueBuilder_ResolvesCollisionsByPriorityAndFillsRegularFromBiomePool()
        {
            var fixture = CreateFixture();
            var day = CreateDay(
                "day_1",
                new[]
                {
                    new FixedVisitSlot(
                        fixture.ScriptedGuest.Id,
                        fixture.OrderA,
                        "scripted_s1",
                        VisitQueuePlacement.First,
                        1,
                        "sv_today",
                        maxRetries: 2,
                        retryWindowDays: 2),
                    new FixedVisitSlot(
                        fixture.StoryGuest.Id,
                        fixture.OrderB,
                        "story_s1",
                        VisitQueuePlacement.First,
                        1)
                },
                regularMin: 3,
                regularMax: 3);
            var biome = CreateBiome("biome_1", new[] { fixture.RegA.Id, fixture.RegB.Id }, new[] { day });
            var noRepeat = new ShopNoRepeatSection();
            var dueRetries = new List<PendingScriptedRetry>
            {
                new PendingScriptedRetry
                {
                    ScriptedVisitId = "sv_retry",
                    OriginBiomeId = "biome_1",
                    GuestId = fixture.ScriptedGuest.Id,
                    SkinId = "scripted_s1",
                    OrderId = fixture.OrderA.Id,
                    Placement = VisitQueuePlacement.First,
                    PlacementIndex = 1,
                    RetriesRemaining = 2,
                    ScheduledDayIndex = 0,
                    LastValidDayIndex = 0
                }
            };

            var queue = DayQueueBuilder.Build(biome, day, 0, fixture.GuestCatalog, noRepeat, dueRetries, new System.Random(42));

            Assert.AreEqual(6, queue.Count);
            Assert.AreEqual(GuestClientType.Story, queue[0].Guest.ClientType);
            Assert.AreEqual("sv_today", queue[1].ScriptedVisitId);
            Assert.AreEqual("sv_retry", queue[2].ScriptedVisitId);
            Assert.IsTrue(queue[2].IsRetry);
            Assert.AreEqual(1, queue[2].RetriesRemainingOnFail);
            Assert.AreEqual(GuestClientType.Regular, queue[3].Guest.ClientType);
            Assert.AreEqual(GuestClientType.Regular, queue[4].Guest.ClientType);
            Assert.AreEqual(GuestClientType.Regular, queue[5].Guest.ClientType);
            Assert.AreNotEqual(queue[3].Guest.Id, queue[4].Guest.Id);
            Assert.AreNotEqual(queue[4].Guest.Id, queue[5].Guest.Id);
        }

        /// <summary>
        /// Проверяет перенос неуспешного заскриптованного гостя по MaxRetries / RetryWindowDays
        /// и полную очистку переносов при смене биома (Inv-3).
        /// </summary>
        [Test]
        public void ProgressionSection_RetriesFailedScriptedWithinBiomeAndClearsOnBiomeChange()
        {
            var fixture = CreateFixture();
            var progression = new ProgressionSection();
            var scriptedVisit = new PlannedVisit(
                fixture.ScriptedGuest,
                "scripted_s1",
                fixture.OrderA,
                scriptedVisitId: "sv_1",
                postServiceInteractiveId: "peek_01",
                isRetry: false,
                retriesRemainingOnFail: 1,
                lastValidDayIndex: 2,
                retryPlacement: VisitQueuePlacement.AtIndex,
                retryPlacementIndex: 2);

            progression.BeginDay(0, 0, new[] { scriptedVisit });
            var failOutcome = new ServiceOutcome(ServiceResultKind.FailedMood, "", -5, 0, "", "", "", "leave.1");
            progression.RecordVisitCompleted(failOutcome, scriptedVisit, "biome_1", 0, biomeDaysCount: 3);

            Assert.AreEqual(1, progression.PendingRetries.Count);
            Assert.AreEqual(1, progression.PendingRetries[0].ScheduledDayIndex);
            Assert.AreEqual(1, progression.PendingRetries[0].RetriesRemaining);
            Assert.AreEqual("peek_01", progression.PendingRetries[0].PostServiceInteractiveId);

            var dueOnDay1 = progression.GetDueRetries("biome_1", 1);
            Assert.AreEqual(1, dueOnDay1.Count);
            var retryVisit = new PlannedVisit(
                fixture.ScriptedGuest,
                "scripted_s1",
                fixture.OrderA,
                scriptedVisitId: "sv_1",
                isRetry: true,
                retriesRemainingOnFail: 0,
                lastValidDayIndex: 2);
            progression.BeginDay(0, 1, new[] { retryVisit }, new[] { "sv_1" });
            Assert.AreEqual(0, progression.PendingRetries.Count);

            progression.RecordVisitCompleted(failOutcome, retryVisit, "biome_1", 1, biomeDaysCount: 3);
            Assert.AreEqual(0, progression.PendingRetries.Count);

            var retryableAgain = new PlannedVisit(
                fixture.ScriptedGuest,
                "scripted_s1",
                fixture.OrderA,
                scriptedVisitId: "sv_2",
                retriesRemainingOnFail: 2,
                lastValidDayIndex: 2);
            progression.BeginDay(0, 1, new[] { retryableAgain });
            progression.RecordVisitCompleted(failOutcome, retryableAgain, "biome_1", 1, biomeDaysCount: 3);
            Assert.AreEqual(1, progression.PendingRetries.Count);

            progression.ClearPendingRetries();
            Assert.AreEqual(0, progression.PendingRetries.Count);
        }

        /// <summary>
        /// Проверяет сериализацию, восстановление середины дня, зажатие индексов (Inv-1)
        /// и пересборку остатка очереди при удалении гостя из конфига (Inv-5).
        /// </summary>
        [Test]
        public void ProgressionSection_RestoresMidDayClampsIndicesAndRebuildsMissingRemainingVisits()
        {
            var fixture = CreateFixture();
            var day = CreateDay("day_1", null, 3, 3);
            var biome = CreateBiome("biome_1", new[] { fixture.RegA.Id, fixture.RegB.Id }, new[] { day });
            var campaign = CreateCampaign(new[] { biome });
            var noRepeat = new ShopNoRepeatSection();

            var visits = DayQueueBuilder.Build(biome, day, 0, fixture.GuestCatalog, noRepeat, null, new System.Random(7));
            var progression = new ProgressionSection();
            progression.BeginDay(0, 0, visits);
            progression.MarkMorningCompleted();
            progression.RecordVisitCompleted(
                new ServiceOutcome(ServiceResultKind.SuccessRegular, fixture.Product.Id, 25, 10, "", "", "", ""),
                visits[0],
                "biome_1",
                0,
                1);

            var payload = progression.WritePayload();
            var restored = new ProgressionSection();
            restored.ReadPayload(payload);

            Assert.AreEqual(DayProgressStage.InDay, restored.DayStage);
            Assert.AreEqual(1, restored.NextVisitIndex);
            Assert.AreEqual(1, restored.ServedCount);
            Assert.AreEqual(25, restored.TotalCoinsDelta);

            Assert.IsTrue(DayQueueBuilder.TryRestoreVisits(
                restored.ActiveDayVisits,
                restored.NextVisitIndex,
                DayQueueBuilder.CollectFixedOrders(campaign.Biomes),
                fixture.GuestCatalog,
                out var exactRemaining));
            Assert.AreEqual(2, exactRemaining.Count);
            Assert.AreEqual(visits[1].Guest.Id, exactRemaining[0].Guest.Id);
            Assert.AreEqual(visits[2].Guest.Id, exactRemaining[1].Guest.Id);

            var shrunkCatalog = CreateAsset<GuestCatalog>();
            shrunkCatalog.Configure(new[] { fixture.RegA });
            var shrunkBiome = CreateBiome("biome_1", new[] { fixture.RegA.Id }, new[] { day });
            var shrunkCampaign = CreateCampaign(new[] { shrunkBiome });

            var stillValid = DayQueueBuilder.TryRestoreVisits(
                restored.ActiveDayVisits,
                restored.NextVisitIndex,
                DayQueueBuilder.CollectFixedOrders(shrunkCampaign.Biomes),
                shrunkCatalog,
                out _);
            Assert.IsFalse(stillValid);

            var rebuilt = DayQueueBuilder.BuildFallbackVisits(
                shrunkBiome,
                day,
                restored.ActiveDayVisits.Count - restored.NextVisitIndex,
                shrunkCatalog,
                noRepeat,
                new System.Random(11));
            restored.ReplaceRemainingVisits(rebuilt);
            Assert.AreEqual(2, rebuilt.Count);
            Assert.AreEqual(3, restored.ActiveDayVisits.Count);
            Assert.AreEqual(1, restored.NextVisitIndex);
            Assert.AreEqual(1, restored.ServedCount);
            Assert.AreEqual(25, restored.TotalCoinsDelta);

            var outOfBounds = new ProgressionSection();
            outOfBounds.BeginDay(5, 9, visits);
            var (biomeIndex, dayIndex) = ProgressionSection.ResolveDay(
                campaign.Biomes, outOfBounds.BiomeIndex, outOfBounds.DayIndex);
            Assert.AreEqual(5, outOfBounds.BiomeIndex);
            outOfBounds.StartDay(biomeIndex, dayIndex, biome, fixture.GuestCatalog, noRepeat, new System.Random(5));
            Assert.AreEqual(0, outOfBounds.BiomeIndex);
            Assert.AreEqual(0, outOfBounds.DayIndex);
            Assert.AreEqual(DayProgressStage.MorningPending, outOfBounds.DayStage);
        }

        /// <summary>Ошибка после выбора гостя не сдвигает колоды и не очищает прогрессию.</summary>
        [Test]
        public void StartDay_FailedDrawPreservesBothSections()
        {
            var fixture = CreateFixture();
            var day = CreateDay("day", null, 2, 2);
            var valid = CreateBiome("valid", new[] { fixture.RegA.Id }, new[] { day });
            var invalid = CreateBiome("invalid", new[] { "missing" }, new[] { day });
            var decks = new ShopNoRepeatSection();
            var progress = new ProgressionSection();
            var random = new System.Random(7);
            progress.StartDay(1, 0, valid, fixture.GuestCatalog, decks, random);
            progress.MarkMorningCompleted();
            progress.RecordCurrencyChange(15, 2);
            var before = progress.WritePayload();
            var poolBefore = decks.WritePayload();
            Assert.Throws<System.InvalidOperationException>(() =>
                progress.StartDay(0, 0, invalid, fixture.GuestCatalog, decks, random));
            Assert.AreEqual(before, progress.WritePayload());
            Assert.AreEqual(poolBefore, decks.WritePayload());
        }

        /// <summary>Пустой идентификатор в остатке не уменьшает число ожидаемых гостей.</summary>
        [Test]
        public void Restore_IncompleteVisitRebuildsWholeRemainder()
        {
            var fixture = CreateFixture();
            var day = CreateDay("day", null, 3, 3);
            var biome = CreateBiome("biome", new[] { fixture.RegA.Id }, new[] { day });
            var decks = new ShopNoRepeatSection();
            var progress = new ProgressionSection();
            var random = new System.Random(7);
            var visits = progress.StartDay(0, 0, biome, fixture.GuestCatalog, decks, random);
            progress.MarkMorningCompleted();
            progress.RecordVisitResult(ServiceResultKind.SuccessRegular, visits[0], biome.BiomeId, 0, 1);
            var snapshot = JsonUtility.FromJson<ProgressionSnapshot>(progress.WritePayload());
            snapshot.ActiveDayVisits[1].OrderId = "";
            progress.ReadPayload(JsonUtility.ToJson(snapshot));
            Assert.AreEqual(3, progress.ActiveDayVisits.Count);
            Assert.IsFalse(DayQueueBuilder.TryRestoreVisits(progress.ActiveDayVisits, progress.NextVisitIndex,
                DayQueueBuilder.CollectFixedOrders(new[] { biome }), fixture.GuestCatalog, out _));
            Assert.AreEqual(2, progress.RebuildRemaining(biome, fixture.GuestCatalog, decks, random).Count);
            Assert.AreEqual(1, progress.ServedCount);
            Assert.AreEqual(1, progress.NextVisitIndex);
        }

        /// <summary>
        /// Собирает минимальный набор временных in-memory конфигов для тестов очереди и прогрессии.
        /// </summary>
        private QueueFixture CreateFixture()
        {
            var product = CreateAsset<ProductAsset>();
            product.Configure("p1");

            var orderA = CreateAsset<OrderAsset>();
            orderA.Configure(
                "order_a",
                "",
                true,
                0,
                0,
                5,
                0,
                null,
                new[] { new OrderHypothesis("hyp.a", DeductionOptionRole.Acceptable, null) },
                new[] { new OrderProductOption(product, DeductionOptionRole.Acceptable, 10, 5, "", "") });

            var orderB = CreateAsset<OrderAsset>();
            orderB.Configure(
                "order_b",
                "",
                false,
                0,
                0,
                5,
                0,
                null,
                new[] { new OrderHypothesis("hyp.b", DeductionOptionRole.Priority, null) },
                new[] { new OrderProductOption(product, DeductionOptionRole.Priority, 15, 8, "", "") });

            var regA = CreateAsset<GuestAsset>();
            regA.Configure("reg_a", GuestClientType.Regular, new[] { orderA, orderB }, new[] { "reg_a_s1" }, null, new[] { "leave.1" });

            var regB = CreateAsset<GuestAsset>();
            regB.Configure("reg_b", GuestClientType.Regular, new[] { orderA, orderB }, new[] { "reg_b_s1" }, null, new[] { "leave.1" });

            var scripted = CreateAsset<GuestAsset>();
            scripted.Configure("scripted_g", GuestClientType.Scripted, new[] { orderA }, new[] { "scripted_s1" }, null, new[] { "leave.1" });

            var story = CreateAsset<GuestAsset>();
            story.Configure("story_g", GuestClientType.Story, new[] { orderB }, new[] { "story_s1" }, null, new[] { "leave.1" });

            var catalog = CreateAsset<GuestCatalog>();
            catalog.Configure(new[] { regA, regB, scripted, story });

            return new QueueFixture(product, orderA, orderB, regA, regB, scripted, story, catalog);
        }

        /// <summary>
        /// Создаёт временный конфиг дня.
        /// </summary>
        private ShopDayConfig CreateDay(string dayId, IEnumerable<FixedVisitSlot> fixedVisits, int regularMin, int regularMax)
        {
            var day = CreateAsset<ShopDayConfig>();
            day.Configure(dayId, "", fixedVisits, regularMin, regularMax);
            return day;
        }

        /// <summary>
        /// Создаёт временный конфиг биома.
        /// </summary>
        private BiomeConfig CreateBiome(string biomeId, IEnumerable<string> regularIds, IEnumerable<ShopDayConfig> days)
        {
            var biome = CreateAsset<BiomeConfig>();
            biome.Configure(biomeId, regularIds, days);
            return biome;
        }

        /// <summary>
        /// Создаёт временный конфиг кампании.
        /// </summary>
        private CampaignConfig CreateCampaign(IEnumerable<BiomeConfig> biomes)
        {
            var campaign = CreateAsset<CampaignConfig>();
            campaign.Configure(biomes, "refused", 100, 25, 2f, null, new[] { "leave.1" });
            return campaign;
        }

        /// <summary>
        /// Создаёт временный ScriptableObject и регистрирует его на удаление в TearDown.
        /// </summary>
        private T CreateAsset<T>() where T : ScriptableObject
        {
            var instance = ScriptableObject.CreateInstance<T>();
            _created.Add(instance);
            return instance;
        }

        /// <summary>
        /// Набор временных тестовых ассетов для проверок очереди.
        /// </summary>
        private readonly struct QueueFixture
        {
            /// <summary>
            /// Сохраняет ссылки на временные ассеты.
            /// </summary>
            public QueueFixture(
                ProductAsset product,
                OrderAsset orderA,
                OrderAsset orderB,
                GuestAsset regA,
                GuestAsset regB,
                GuestAsset scriptedGuest,
                GuestAsset storyGuest,
                GuestCatalog guestCatalog)
            {
                Product = product;
                OrderA = orderA;
                OrderB = orderB;
                RegA = regA;
                RegB = regB;
                ScriptedGuest = scriptedGuest;
                StoryGuest = storyGuest;
                GuestCatalog = guestCatalog;
            }

            /// <summary>
            /// Тестовый товар.
            /// </summary>
            public ProductAsset Product { get; }

            /// <summary>
            /// Тестовый заказ A.
            /// </summary>
            public OrderAsset OrderA { get; }

            /// <summary>
            /// Тестовый заказ B.
            /// </summary>
            public OrderAsset OrderB { get; }

            /// <summary>
            /// Рядовой гость A.
            /// </summary>
            public GuestAsset RegA { get; }

            /// <summary>
            /// Рядовой гость B.
            /// </summary>
            public GuestAsset RegB { get; }

            /// <summary>
            /// Заскриптованный гость.
            /// </summary>
            public GuestAsset ScriptedGuest { get; }

            /// <summary>
            /// Сюжетный гость.
            /// </summary>
            public GuestAsset StoryGuest { get; }

            /// <summary>
            /// Реестр гостей.
            /// </summary>
            public GuestCatalog GuestCatalog { get; }
        }
    }
}
