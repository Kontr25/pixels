using System.Collections.Generic;
using Game.Appearance;
using Game.Entry;
using Game.Host;
using Game.Player;
using Game.ShopView;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Node06.Tests
{
    /// <summary>
    /// Автотесты инвариантов Inv-1, Inv-3, Inv-6 и Inv-8: строгие условия открытия, покупка без автонадевания
    /// и идемпотентность, бесплатная позиция 0/0 (Claim), память последнего аутфита при переключении скина,
    /// совместимость со старыми и повреждёнными сохранениями, нормализация без потери неизвестных ключей.
    /// </summary>
    public sealed class WardrobeRulesAndPersistenceTests
    {
        /// <summary>
        /// Фикстура временных ассетов теста.
        /// </summary>
        private Node06Fixture _fixture;

        /// <summary>
        /// Создаёт новую фикстуру перед каждым тестом.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _fixture = new Node06Fixture();
        }

        /// <summary>
        /// Очищает временные ассеты после теста.
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            _fixture?.Dispose();
        }

        /// <summary>
        /// Проверяет логическое «И» условий доступности скина и аутфита (FromBiomeDay, StoryOnly, RequiredSkinId, родительский скин).
        /// </summary>
        [Test]
        public void WardrobeRules_StrictAvailabilityConditions_EvaluatedByLogicalAnd()
        {
            var catalog = _fixture.CreateAsset<HorneyAppearanceCatalog>();
            var skin1 = new HorneySkinDefinition("s1", 0, 0, AppearanceAvailabilityMode.Always);
            var outfitOn2 = new HorneyOutfitDefinition("o2", 10, 0, AppearanceAvailabilityMode.Always);
            var skin2 = new HorneySkinDefinition(
                "s2",
                50,
                10,
                AppearanceAvailabilityMode.FromBiomeDay,
                1,
                2,
                "s1",
                outfits: new[] { outfitOn2 });
            var skin3 = new HorneySkinDefinition("s3", 20, 0, AppearanceAvailabilityMode.StoryOnly, 1, 1, "s2");
            catalog.Configure("s1", string.Empty, new[] { skin1, skin2, skin3 });

            var section = new WardrobeSection(catalog.CreateStartingSnapshot());

            var s2Day1 = WardrobeRules.EvaluateSkin(skin2, section, 0, 0, 100, 50);
            Assert.AreEqual(WardrobeItemState.Locked, s2Day1.State);

            var s2Day2 = WardrobeRules.EvaluateSkin(skin2, section, 0, 1, 100, 50);
            Assert.AreEqual(WardrobeItemState.Available, s2Day2.State);
            Assert.IsTrue(s2Day2.CanAfford);

            var s2Day2Poor = WardrobeRules.EvaluateSkin(skin2, section, 0, 1, 49, 50);
            Assert.AreEqual(WardrobeItemState.Available, s2Day2Poor.State);
            Assert.IsFalse(s2Day2Poor.CanAfford);

            var o2BeforeParent = WardrobeRules.EvaluateOutfit(skin2, outfitOn2, section, 0, 1, 100, 50);
            Assert.AreEqual(WardrobeItemState.Locked, o2BeforeParent.State);

            section.UnlockSkinForStory("s3");
            var s3WithoutRequired = WardrobeRules.EvaluateSkin(skin3, section, 0, 1, 100, 50);
            Assert.AreEqual(WardrobeItemState.Locked, s3WithoutRequired.State);

            section.AddOwnedSkin("s2");
            var s3WithRequired = WardrobeRules.EvaluateSkin(skin3, section, 0, 1, 100, 50);
            Assert.AreEqual(WardrobeItemState.Available, s3WithRequired.State);

            var o2AfterParent = WardrobeRules.EvaluateOutfit(skin2, outfitOn2, section, 0, 1, 100, 50);
            Assert.AreEqual(WardrobeItemState.Available, o2AfterParent.State);
        }

        /// <summary>
        /// Проверяет покупку без автонадевания (4Б), атомарное списание валют и идемпотентность повторного вызова (Inv-3).
        /// </summary>
        [Test]
        public void WardrobeController_PurchaseDoesNotAutoEquipAndIsIdempotent()
        {
            var b = _fixture.BuildValidCampaignBundle();
            var host = CreateHostInShopDay(b);
            using var wardrobe = new WardrobeController(host, b.AppearanceCatalog);
            wardrobe.Open(0, 1);

            Assert.AreEqual(100, host.Coins);
            Assert.AreEqual(20, host.Lust);
            Assert.AreEqual("h_skin_1", wardrobe.EquippedSkinId);
            Assert.AreEqual(string.Empty, wardrobe.EquippedOutfitId);

            Assert.IsTrue(wardrobe.TryPurchaseSkin("h_skin_2"));
            Assert.AreEqual(50, host.Coins);
            Assert.AreEqual(10, host.Lust);
            Assert.AreEqual("h_skin_1", wardrobe.EquippedSkinId);

            Assert.IsFalse(wardrobe.TryPurchaseSkin("h_skin_2"));
            Assert.AreEqual(50, host.Coins);
            Assert.AreEqual(10, host.Lust);

            Assert.IsTrue(wardrobe.TryPurchaseOutfit("h_skin_1", "h_out_1"));
            Assert.AreEqual(20, host.Coins);
            Assert.AreEqual(string.Empty, wardrobe.EquippedOutfitId);

            Assert.IsFalse(wardrobe.TryPurchaseOutfit("h_skin_1", "h_out_1"));
            Assert.AreEqual(20, host.Coins);
        }

        /// <summary>
        /// Проверяет бесплатную доступную позицию 0/0: состояние Claim со скрытыми валютами и получение при 0/0 на балансе.
        /// </summary>
        [Test]
        public void WardrobeController_FreeAvailableOutfit_UsesClaimStateAndClaimsAtZeroBalance()
        {
            var b = _fixture.BuildValidCampaignBundle();
            Node06Fixture.SetField(b.StartingData, "_startingCoins", 0);
            Node06Fixture.SetField(b.StartingData, "_startingLust", 0);
            var host = CreateHostInShopDay(b);
            using var wardrobe = new WardrobeController(host, b.AppearanceCatalog);

            Assert.IsTrue(wardrobe.GrantSkin("h_skin_2"));
            Assert.IsTrue(wardrobe.UnlockOutfitForPurchase("h_out_2"));
            wardrobe.Open(0, 0);

            var dataBefore = wardrobe.BuildViewData();
            Assert.IsTrue(wardrobe.TryEquipSkin("h_skin_2"));
            wardrobe.Open(0, 0);
            var data = wardrobe.BuildViewData();
            Assert.AreEqual(1, data.Outfits.Count);
            Assert.AreEqual(WardrobeItemVisualState.Available, data.Outfits[0].State);
            Assert.AreEqual(WardrobeActionButtonState.Claim, data.Outfits[0].ActionState);
            Assert.IsTrue(data.Outfits[0].CanPerformAction);
            Assert.AreEqual(0, data.Outfits[0].CoinsCost);
            Assert.AreEqual(0, data.Outfits[0].LustCost);

            Assert.IsTrue(wardrobe.TryPurchaseOutfit("h_skin_2", "h_out_2"));
            Assert.AreEqual(string.Empty, wardrobe.EquippedOutfitId);
            Assert.IsNotNull(dataBefore.Skins);
        }

        /// <summary>
        /// Проверяет программную выдачу GrantOutfit: гарантирует открытость родительского скина (Inv-1) без автонадевания.
        /// </summary>
        [Test]
        public void WardrobeController_GrantOutfit_AlsoOwnsParentSkinWithoutAutoEquip()
        {
            var b = _fixture.BuildValidCampaignBundle();
            var host = CreateHostInShopDay(b);
            using var wardrobe = new WardrobeController(host, b.AppearanceCatalog);

            Assert.IsTrue(wardrobe.GrantOutfit("h_out_2"));
            Assert.AreEqual("h_skin_1", wardrobe.EquippedSkinId);
            Assert.AreEqual(string.Empty, wardrobe.EquippedOutfitId);
            Assert.IsTrue(host.ReadSection<WardrobeSection, bool>(s => s.HasOwnedSkin("h_skin_2")));
            Assert.IsTrue(host.ReadSection<WardrobeSection, bool>(s => s.HasOwnedOutfit("h_out_2")));
            Assert.IsTrue(wardrobe.TryEquipOutfit("h_skin_2", "h_out_2"));
            Assert.AreEqual("h_skin_2", wardrobe.EquippedSkinId);
            Assert.AreEqual("h_out_2", wardrobe.EquippedOutfitId);
        }

        /// <summary>
        /// Проверяет память последнего аутфита на каждый скин при переключении скинов и сбросе на базовый вид (Inv-6).
        /// </summary>
        [Test]
        public void WardrobeController_SwitchSkin_RemembersLastOutfitAndBaseLookPerSkin()
        {
            var b = _fixture.BuildValidCampaignBundle();
            var host = CreateHostInShopDay(b);
            using var wardrobe = new WardrobeController(host, b.AppearanceCatalog);

            wardrobe.GrantOutfit("h_out_1");
            wardrobe.GrantOutfit("h_out_2");

            Assert.IsTrue(wardrobe.TryEquipOutfit("h_skin_1", "h_out_1"));
            Assert.AreEqual("h_skin_1", wardrobe.EquippedSkinId);
            Assert.AreEqual("h_out_1", wardrobe.EquippedOutfitId);

            Assert.IsTrue(wardrobe.TryEquipSkin("h_skin_2"));
            Assert.AreEqual("h_skin_2", wardrobe.EquippedSkinId);
            Assert.AreEqual(string.Empty, wardrobe.EquippedOutfitId);

            Assert.IsTrue(wardrobe.TryEquipOutfit("h_skin_2", "h_out_2"));
            Assert.IsTrue(wardrobe.TryEquipSkin("h_skin_1"));
            Assert.AreEqual("h_skin_1", wardrobe.EquippedSkinId);
            Assert.AreEqual("h_out_1", wardrobe.EquippedOutfitId);

            Assert.IsTrue(wardrobe.TryEquipOutfit("h_skin_1", string.Empty));
            Assert.IsTrue(wardrobe.TryEquipSkin("h_skin_2"));
            Assert.AreEqual("h_skin_2", wardrobe.EquippedSkinId);
            Assert.AreEqual("h_out_2", wardrobe.EquippedOutfitId);

            Assert.IsTrue(wardrobe.TryEquipSkin("h_skin_1"));
            Assert.AreEqual("h_skin_1", wardrobe.EquippedSkinId);
            Assert.AreEqual(string.Empty, wardrobe.EquippedOutfitId);
        }

        /// <summary>
        /// Проверяет чтение старого сейва без секции гардероба, очистку дублей/пустых строк в битом JSON
        /// и нормализацию удалённого надетого облика без потери неизвестных ID и без SavesBlocked (Inv-1, Inv-8).
        /// </summary>
        [Test]
        public void WardrobeSection_OldAndCorruptedSaves_NormalizeWithoutLosingUnknownIds()
        {
            var b = _fixture.BuildValidCampaignBundle();
            var host = CreateHostInShopDay(b);

            var oldSaveSnapshot = new PlayerStateSnapshot { Coins = 77, Lust = 11 };
            host.ApplyLoadedSnapshotAsync(oldSaveSnapshot);
            Assert.AreEqual("h_skin_1", host.ReadSection<WardrobeSection, string>(s => s.EquippedSkinId));
            Assert.AreEqual(string.Empty, host.ReadSection<WardrobeSection, string>(s => s.EquippedOutfitId));
            Assert.IsFalse(host.SavesBlocked);

            var corruptedPayload = JsonUtility.ToJson(new WardrobeSnapshot
            {
                EquippedSkinId = "deleted_skin",
                EquippedOutfitId = "deleted_outfit",
                OwnedSkinIds = new List<string> { "legacy_skin_keep", "", "legacy_skin_keep" },
                OwnedOutfitIds = new List<string> { "legacy_outfit_keep", "   ", "legacy_outfit_keep" },
                StoryUnlockedSkinIds = new List<string> { "legacy_story_keep", "legacy_story_keep" },
                StoryUnlockedOutfitIds = new List<string> { "legacy_story_outfit" },
                LastOutfitPerSkin = new List<SkinLastOutfitSnapshot>
                {
                    new SkinLastOutfitSnapshot { SkinId = "", OutfitId = "x" },
                    new SkinLastOutfitSnapshot { SkinId = "h_skin_1", OutfitId = "h_out_1" },
                    new SkinLastOutfitSnapshot { SkinId = "h_skin_1", OutfitId = "dup" }
                }
            });

            LogAssert.ignoreFailingMessages = true;
            try
            {
                host.ChangeSection<WardrobeSection>(section => section.ReadPayload(corruptedPayload));
                using var wardrobe = new WardrobeController(host, b.AppearanceCatalog);
                Assert.IsTrue(wardrobe.NormalizeOnDayStart());
                Assert.AreEqual("h_skin_1", wardrobe.EquippedSkinId);
                Assert.AreEqual(string.Empty, wardrobe.EquippedOutfitId);
                Assert.IsFalse(host.SavesBlocked);

                var preserved = host.ReadSection<WardrobeSection, bool>(s =>
                    s.HasOwnedSkin("legacy_skin_keep")
                    && s.HasOwnedOutfit("legacy_outfit_keep")
                    && s.IsSkinStoryUnlocked("legacy_story_keep")
                    && s.IsOutfitStoryUnlocked("legacy_story_outfit")
                    && s.HasOwnedSkin("h_skin_1")
                    && s.OwnedSkinIds.Count == 2);
                Assert.IsTrue(preserved);
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
            }
        }

        /// <summary>
        /// Проверяет синхронный откат гардероба и валют при откате к контрольной точке (Inv-8).
        /// </summary>
        [Test]
        public void WardrobeSection_CheckpointRollback_RestoresWardrobeAndCurrencies()
        {
            var b = _fixture.BuildValidCampaignBundle();
            var host = CreateHostInShopDay(b);
            using var wardrobe = new WardrobeController(host, b.AppearanceCatalog);
            wardrobe.Open(0, 1);

            Assert.AreEqual("h_skin_1", wardrobe.EquippedSkinId);
            Assert.AreEqual(100, host.Coins);

            var savedTask = host.SaveCheckpointAsync("cp_wardrobe");
            Assert.IsTrue(savedTask.GetAwaiter().GetResult());

            Assert.IsTrue(wardrobe.TryPurchaseSkin("h_skin_2"));
            Assert.IsTrue(wardrobe.TryEquipSkin("h_skin_2"));
            Assert.AreEqual("h_skin_2", wardrobe.EquippedSkinId);
            Assert.AreEqual(50, host.Coins);

            var rollbackTask = host.RollbackToCheckpointAsync("cp_wardrobe");
            Assert.IsTrue(rollbackTask.GetAwaiter().GetResult());
            Assert.AreEqual("h_skin_1", wardrobe.EquippedSkinId);
            Assert.AreEqual(string.Empty, wardrobe.EquippedOutfitId);
            Assert.AreEqual(100, host.Coins);
            Assert.IsFalse(host.ReadSection<WardrobeSection, bool>(s => s.HasOwnedSkin("h_skin_2")));
        }

        /// <summary>
        /// Создаёт экземпляр <see cref="GameHost"/> с подключённой секцией гардероба и переводит его в стадию рабочего дня.
        /// </summary>
        private static GameHost CreateHostInShopDay(FullCampaignBundle b)
        {
            var host = new GameHost(new MemoryScenePlayer(), b.StartingData, new MemoryPlayerStateStorage());
            host.AttachSection(new WardrobeSection(b.AppearanceCatalog.CreateStartingSnapshot()));
            host.StartNewGame();
            host.EnterShopDay();
            return host;
        }
    }
}
