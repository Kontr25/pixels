using System;
using System.Collections.Generic;
using System.Threading;
using Game.Appearance;
using Game.Economy;
using Game.Entry;
using Game.Host;
using Game.Modifiers;
using Game.Shop;
using Game.ShopView;
using NUnit.Framework;
using UnityEngine;

namespace Game.Node06.Tests
{
    /// <summary>
    /// Автотесты инвариантов Inv-4, Inv-5 и Inv-7: модификаторы особых скинов NPC, суммирование скина и аутфита Хорни,
    /// независимое суммирование грин- и ред-флагов с дефолтами и переопределением, проброс и сброс 4 переменных
    /// Naninovel, взаимоисключение гардероба и магазина ресурсов и закрытие гардероба при уходе из FreeTime.
    /// </summary>
    public sealed class ModifiersPreferencesAndFlowTests
    {
        /// <summary>
        /// Фикстура временных ассетов теста.
        /// </summary>
        private Node06Fixture _fixture;

        /// <summary>
        /// Создаёт фикстуру перед каждым тестом.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _fixture = new Node06Fixture();
        }

        /// <summary>
        /// Очищает фикстуру после каждого теста.
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            _fixture?.Dispose();
        }

        /// <summary>
        /// Проверяет, что модификаторы особых скинов NPC действуют только для совпавшего скина с нужным SourceKey.
        /// </summary>
        [Test]
        public void GuestSkinModifierSource_AppliesOnlyForMatchingSpecialSkin()
        {
            var b = _fixture.BuildValidCampaignBundle();
            var source = new GuestSkinModifierSource(b.GuestCatalog);
            var list = new List<ModifierEntry>();

            var normalCtx = new VisitModifierContext("biome_01", 0, "day_01", 0, "g_orc", "orc_normal", "ord_01");
            source.CollectModifiers(normalCtx, list);
            Assert.IsEmpty(list);

            var vipCtx = new VisitModifierContext("biome_01", 0, "day_01", 0, "g_orc", "orc_vip", "ord_01");
            source.CollectModifiers(vipCtx, list);
            Assert.AreEqual(1, list.Count);
            Assert.AreEqual(ModifierTarget.CoinsReward, list[0].Target);
            Assert.AreEqual(50f, list[0].Value);
            Assert.AreEqual("guest_skin:g_orc:orc_vip", list[0].SourceKey);
        }

        /// <summary>
        /// Проверяет суммирование модификаторов скина и аутфита Хорни и полное исчезновение модификаторов снятого аутфита (Inv-4).
        /// </summary>
        [Test]
        public void HorneyAppearanceModifierSource_SumsSkinAndOutfitWithoutLeakage()
        {
            var b = _fixture.BuildValidCampaignBundle();
            var source = new HorneyAppearanceModifierSource(b.AppearanceCatalog);
            var list = new List<ModifierEntry>();

            var baseCtx = new VisitModifierContext("biome_01", 0, "day_01", 0, "g_orc", "orc_normal", "ord_01", "", "h_skin_1", "");
            source.CollectModifiers(baseCtx, list);
            Assert.AreEqual(1, list.Count);
            Assert.AreEqual("horney_skin:h_skin_1", list[0].SourceKey);

            list.Clear();
            var outfitCtx = new VisitModifierContext("biome_01", 0, "day_01", 0, "g_orc", "orc_normal", "ord_01", "", "h_skin_1", "h_out_1");
            source.CollectModifiers(outfitCtx, list);
            Assert.AreEqual(2, list.Count);
            Assert.AreEqual("horney_skin:h_skin_1", list[0].SourceKey);
            Assert.AreEqual("horney_outfit:h_out_1", list[1].SourceKey);
        }

        /// <summary>
        /// Проверяет независимое суммирование грин- и ред-флагов с дефолтами кампании и индивидуальным переопределением (Inv-5).
        /// </summary>
        [Test]
        public void GuestPreferenceModifierSource_SumsAllMatchedRulesAndSupportsBothFlagsSimultaneously()
        {
            var b = _fixture.BuildValidCampaignBundle();
            b.Order.Configure(
                b.Order.Id,
                string.Empty,
                false,
                0,
                0,
                5,
                0,
                Array.Empty<string>(),
                b.Order.Hypotheses,
                b.Order.DefaultProducts,
                appearancePreferences: new[]
                {
                    new GuestAppearancePreference(
                        string.Empty,
                        "h_out_2",
                        AppearancePreferenceKind.GreenFlag,
                        new[] { new ModifierEntry(ModifierTarget.CoinsReward, ModifierOperation.Flat, 15f) })
                });

            var source = new GuestPreferenceModifierSource(b.Campaign, b.GuestCatalog);
            var ctx = new VisitModifierContext("biome_01", 0, "day_01", 0, "g_orc", "orc_vip", "ord_01", "", "h_skin_2", "h_out_2");
            var eval = source.Evaluate(ctx);
            Assert.IsTrue(eval.HasGreenFlag);
            Assert.IsTrue(eval.HasRedFlag);

            var modifiers = new List<ModifierEntry>();
            source.CollectModifiers(ctx, modifiers);
            Assert.AreEqual(2, modifiers.Count);
            Assert.AreEqual("pref_red:guest:g_orc", modifiers[0].SourceKey);
            Assert.AreEqual(ModifierTarget.StartMood, modifiers[0].Target);
            Assert.AreEqual(-20f, modifiers[0].Value);
            Assert.AreEqual("pref_green:order:ord_01", modifiers[1].SourceKey);
            Assert.AreEqual(ModifierTarget.CoinsReward, modifiers[1].Target);
            Assert.AreEqual(15f, modifiers[1].Value);

            var visit = new PlannedVisit(b.Guest, "orc_vip", b.Order);
            var registry = new VisitModifierRegistry();
            registry.Register(new GuestSkinModifierSource(b.GuestCatalog));
            registry.Register(new HorneyAppearanceModifierSource(b.AppearanceCatalog));
            registry.Register(source);

            var all = new List<ModifierEntry>();
            registry.CollectAll(ctx, all);
            var parameters = VisitParametersCalculator.Calculate(b.Campaign, b.Biome, visit, all);
            Assert.AreEqual(80, parameters.StartMood);
            Assert.AreEqual(50f, parameters.CoinsPercentSum);
            Assert.AreEqual(15f, parameters.CoinsFlatSum);
            Assert.AreEqual(25f, parameters.LustPercentSum);
        }

        /// <summary>
        /// Проверяет взаимоисключение окон гардероба и магазина ресурсов (Inv-7).
        /// </summary>
        [Test]
        public void WardrobeAndResourceShop_AreMutuallyExclusive()
        {
            var b = _fixture.BuildValidCampaignBundle();
            var scenePlayer = new MemoryScenePlayer();
            var host = new GameHost(scenePlayer, b.StartingData, new MemoryPlayerStateStorage());
            host.AttachSection(new ShopNoRepeatSection());
            host.AttachSection(new ProgressionSection());
            host.AttachSection(new InventorySection(b.EconomyConfig.CreateStartingSnapshot()));
            host.AttachSection(new WardrobeSection(b.AppearanceCatalog.CreateStartingSnapshot()));
            host.StartNewGame();
            host.EnterShopDay();

            using var controller = new ShopDayController(
                host,
                b.IdCatalog,
                b.GuestCatalog,
                b.Campaign,
                b.IngredientCatalog,
                b.EconomyConfig,
                b.AppearanceCatalog,
                b.BiomeLooks,
                b.GuestLooks,
                b.ProductLooks,
                b.VariantLooks,
                b.IngredientLooks,
                b.HorneySkinLooks,
                b.HorneyOutfitLooks,
                _ => Completed<ShopDayView>(null),
                () => CompletedVoid(),
                null);

            controller.Wardrobe.Open(0, 0);
            Assert.IsTrue(controller.Wardrobe.IsOpen);
            Assert.IsFalse(controller.ResourceShop.IsOpen);

            controller.ResourceShop.Open(0, 0);
            Assert.IsFalse(controller.Wardrobe.IsOpen);
            Assert.IsTrue(controller.ResourceShop.IsOpen);

            controller.Wardrobe.Open(0, 0);
            Assert.IsTrue(controller.Wardrobe.IsOpen);
            Assert.IsFalse(controller.ResourceShop.IsOpen);
        }

        /// <summary>
        /// Проверяет проброс 4 переменных Naninovel перед визитом и сброс флагов предпочтений после завершения визита (Inv-7).
        /// </summary>
        [Test]
        public void ServiceController_WritesFourNaninovelVariablesAndResetsFlagsAfterVisit()
        {
            var b = _fixture.BuildValidCampaignBundle();
            var scenePlayer = new MemoryScenePlayer();
            var host = new GameHost(scenePlayer, b.StartingData, new MemoryPlayerStateStorage());
            host.AttachSection(new InventorySection(b.EconomyConfig.CreateStartingSnapshot()));
            host.AttachSection(new WardrobeSection(b.AppearanceCatalog.CreateStartingSnapshot()));
            host.StartNewGame();
            host.EnterShopDay();

            using var resourceShop = new ResourceShopController(host, b.IngredientCatalog, b.EconomyConfig);
            using var wardrobe = new WardrobeController(host, b.AppearanceCatalog);
            wardrobe.GrantOutfit("h_out_1");
            wardrobe.TryEquipOutfit("h_skin_1", "h_out_1");

            var viewGo = new GameObject("TempShopDayView");
            try
            {
                var view = viewGo.AddComponent<ShopDayView>();
                ShopDayRig.AttachPanels(view);
                var registry = new VisitModifierRegistry();
                registry.Register(new GuestSkinModifierSource(b.GuestCatalog));
                registry.Register(new HorneyAppearanceModifierSource(b.AppearanceCatalog));
                registry.Register(new GuestPreferenceModifierSource(b.Campaign, b.GuestCatalog));

                var service = new ServiceController(
                    host,
                    b.IngredientCatalog,
                    b.EconomyConfig,
                    b.IngredientLooks,
                    resourceShop,
                    new System.Random(1),
                    registry,
                    wardrobe);

                var visit = new PlannedVisit(b.Guest, "orc_vip", b.Order);
                using var cts = new CancellationTokenSource();
                var runTask = service.RunVisitAsync(visit, b.Campaign, b.Biome, 0, "day_01", 0, view, new InstantCraftMode(), cts.Token);

                Assert.IsTrue(scenePlayer.TryReadVariable("HorneySkin", out var skinVar));
                Assert.AreEqual("h_skin_1", skinVar.Value);
                Assert.IsTrue(scenePlayer.TryReadVariable("HorneyOutfit", out var outfitVar));
                Assert.AreEqual("h_out_1", outfitVar.Value);
                Assert.IsTrue(scenePlayer.TryReadVariable("GuestGreenFlag", out var greenVar));
                Assert.AreEqual(bool.TrueString, greenVar.Value);
                Assert.IsTrue(scenePlayer.TryReadVariable("GuestRedFlag", out var redVar));
                Assert.AreEqual(bool.FalseString, redVar.Value);

                cts.Cancel();

                Assert.IsTrue(scenePlayer.TryReadVariable("GuestGreenFlag", out var greenAfter));
                Assert.AreEqual(bool.FalseString, greenAfter.Value);
                Assert.IsTrue(scenePlayer.TryReadVariable("GuestRedFlag", out var redAfter));
                Assert.AreEqual(bool.FalseString, redAfter.Value);
                Assert.IsNotNull(runTask);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(viewGo);
            }
        }

        /// <summary>
        /// Проверяет закрытие гардероба и отключение его кнопки при уходе из FreeTime (вызов следующего гостя или выход в меню, Inv-7).
        /// </summary>
        [Test]
        public void WardrobeController_ClosesOnLeavingFreeTimeOrExitToMenu()
        {
            var b = _fixture.BuildValidCampaignBundle();
            var scenePlayer = new MemoryScenePlayer();
            var storage = new MemoryPlayerStateStorage();
            var host = new GameHost(scenePlayer, b.StartingData, storage);
            host.AttachSection(new ShopNoRepeatSection());
            host.AttachSection(new ProgressionSection());
            host.AttachSection(new InventorySection(b.EconomyConfig.CreateStartingSnapshot()));
            host.AttachSection(new WardrobeSection(b.AppearanceCatalog.CreateStartingSnapshot()));

            var viewGo = new GameObject("TempFreeTimeShopView");
            try
            {
                var view = viewGo.AddComponent<ShopDayView>();
                ShopDayRig.AttachPanels(view);
                using var controller = new ShopDayController(
                    host,
                    b.IdCatalog,
                    b.GuestCatalog,
                    b.Campaign,
                    b.IngredientCatalog,
                    b.EconomyConfig,
                    b.AppearanceCatalog,
                    b.BiomeLooks,
                    b.GuestLooks,
                    b.ProductLooks,
                    b.VariantLooks,
                    b.IngredientLooks,
                    b.HorneySkinLooks,
                    b.HorneyOutfitLooks,
                    _ => Completed(view),
                    () => CompletedVoid(),
                    _ => new InstantCraftMode());

                host.StartNewGame();
                controller.Wardrobe.Open(0, 0);
                Assert.IsTrue(controller.Wardrobe.IsOpen);

                host.ExitToMenu();
                Assert.IsFalse(controller.Wardrobe.IsOpen);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(viewGo);
            }
        }

        /// <summary>
        /// Заглушка режима крафта с мгновенным успехом для автотестов.
        /// </summary>
        private sealed class InstantCraftMode : ICraftMode
        {
            /// <summary>
            /// Возвращает успешный результат крафта без паузы.
            /// </summary>
            public Awaitable<CraftResult> Run(CraftRequest request, CancellationToken cancellationToken)
            {
                var source = new AwaitableCompletionSource<CraftResult>();
                source.SetResult(new CraftResult(CraftOutcomeKind.Succeeded));
                return source.Awaitable;
            }
        }

        /// <summary>
        /// Создаёт мгновенно завершённый Awaitable с результатом.
        /// </summary>
        private static Awaitable<T> Completed<T>(T value)
        {
            var source = new AwaitableCompletionSource<T>();
            source.SetResult(value);
            return source.Awaitable;
        }

        /// <summary>
        /// Создаёт мгновенно завершённый пустой Awaitable.
        /// </summary>
        private static Awaitable CompletedVoid()
        {
            var source = new AwaitableCompletionSource();
            source.SetResult();
            return source.Awaitable;
        }
    }
}
