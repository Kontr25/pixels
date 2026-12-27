using System.Collections.Generic;
using Game.Appearance;
using Game.Entry;
using Game.Ids;
using Game.Modifiers;
using Game.Shop;
using Game.ShopView;
using Game.Tools.Inspector.Editor;
using NUnit.Framework;

namespace Game.Node06.Tests
{
    /// <summary>
    /// Автотесты инварианта Inv-2 и таблицы редактора IdFieldTable: проверка стартового скина/аутфита,
    /// циклов RequiredSkinId, дублей ключей, глобальной уникальности 5 каталогов подсказок,
    /// валидации предпочтений с 0/2 целями, модификаторов особых скинов и дублей переменных Naninovel.
    /// </summary>
    public sealed class AppearanceValidationAndTableTests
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
        /// Очищает все временные ассеты после каждого теста.
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            _fixture?.Dispose();
        }

        /// <summary>
        /// Проверяет, что таблица IdFieldTable валидна и содержит все 10 новых полей Узла 06.
        /// </summary>
        [Test]
        public void IdFieldTable_ValidatesAndRegistersAllTenNewFields()
        {
            Assert.IsTrue(IdFieldTable.Validate(), string.Join("\n", IdFieldTable.CollectProblems()));
            Assert.IsTrue(IdFieldTable.TryGetField(typeof(HorneyAppearanceCatalog), "_startingSkinId", out var k1) && k1 == IdFieldKind.HorneySkin);
            Assert.IsTrue(IdFieldTable.TryGetField(typeof(HorneyAppearanceCatalog), "_startingOutfitId", out var k2) && k2 == IdFieldKind.HorneyOutfit);
            Assert.IsTrue(IdFieldTable.TryGetField(typeof(HorneySkinDefinition), "_id", out var k3) && k3 == IdFieldKind.HorneySkin);
            Assert.IsTrue(IdFieldTable.TryGetField(typeof(HorneySkinDefinition), "_requiredSkinId", out var k4) && k4 == IdFieldKind.HorneySkin);
            Assert.IsTrue(IdFieldTable.TryGetField(typeof(HorneyOutfitDefinition), "_id", out var k5) && k5 == IdFieldKind.HorneyOutfit);
            Assert.IsTrue(IdFieldTable.TryGetField(typeof(GuestSkinModifierRule), "_skinId", out var k6) && k6 == IdFieldKind.GuestSkin);
            Assert.IsTrue(IdFieldTable.TryGetField(typeof(GuestAppearancePreference), "_horneySkinId", out var k7) && k7 == IdFieldKind.HorneySkin);
            Assert.IsTrue(IdFieldTable.TryGetField(typeof(GuestAppearancePreference), "_horneyOutfitId", out var k8) && k8 == IdFieldKind.HorneyOutfit);
            Assert.IsTrue(IdFieldTable.TryGetField(typeof(HorneySkinLookEntry), "_id", out var k9) && k9 == IdFieldKind.HorneySkin);
            Assert.IsTrue(IdFieldTable.TryGetField(typeof(HorneyOutfitLookEntry), "_id", out var k10) && k10 == IdFieldKind.HorneyOutfit);
        }

        /// <summary>
        /// Проверяет, что корректно собранный полный комплект кампании и внешности проходит проверку без ошибок.
        /// </summary>
        [Test]
        public void ValidateCampaign_ValidFullBundle_ReturnsZeroProblems()
        {
            var b = _fixture.BuildValidCampaignBundle();
            var problems = Validate(b);
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        /// <summary>
        /// Проверяет отлов циклов в цепочке RequiredSkinId (как самоссылка, так и цикл из нескольких скинов).
        /// </summary>
        [Test]
        public void AppearanceValidator_RequiredSkinCycle_ReportsError()
        {
            var catalog = _fixture.CreateAsset<HorneyAppearanceCatalog>();
            catalog.Configure(
                "s_start",
                string.Empty,
                new[]
                {
                    new HorneySkinDefinition("s_start", 0, 0, AppearanceAvailabilityMode.Always),
                    new HorneySkinDefinition("s_a", 10, 0, AppearanceAvailabilityMode.Always, 1, 1, "s_b"),
                    new HorneySkinDefinition("s_b", 10, 0, AppearanceAvailabilityMode.Always, 1, 1, "s_a")
                });

            var problems = new List<string>();
            AppearanceContentValidator.CollectProblems(catalog, null, problems);
            Assert.IsTrue(ContainsSubstring(problems, "цикл"), string.Join("\n", problems));
        }

        /// <summary>
        /// Проверяет строгие требования к стартовому скину (Always, цена 0/0, пустой RequiredSkinId).
        /// </summary>
        [Test]
        public void AppearanceValidator_InvalidStartingSkin_ReportsErrors()
        {
            var catalog = _fixture.CreateAsset<HorneyAppearanceCatalog>();
            catalog.Configure(
                "s_1",
                "o_wrong",
                new[]
                {
                    new HorneySkinDefinition("s_1", 10, 0, AppearanceAvailabilityMode.StoryOnly, 1, 1, "s_2"),
                    new HorneySkinDefinition("s_2", 0, 0, AppearanceAvailabilityMode.Always, 1, 1, string.Empty,
                        outfits: new[] { new HorneyOutfitDefinition("o_wrong", 5, 0, AppearanceAvailabilityMode.StoryOnly) })
                });

            var problems = new List<string>();
            AppearanceContentValidator.CollectProblems(catalog, null, problems);
            Assert.IsTrue(ContainsSubstring(problems, "Always"), string.Join("\n", problems));
            Assert.IsTrue(ContainsSubstring(problems, "0/0"), string.Join("\n", problems));
            Assert.IsTrue(ContainsSubstring(problems, "RequiredSkinId"), string.Join("\n", problems));
            Assert.IsTrue(ContainsSubstring(problems, "не принадлежит стартовому скину"), string.Join("\n", problems));
        }

        /// <summary>
        /// Проверяет выявление дублей идентификаторов скинов и аутфитов между разными скинами.
        /// </summary>
        [Test]
        public void AppearanceValidator_DuplicateSkinAndOutfitIds_ReportsErrors()
        {
            var catalog = _fixture.CreateAsset<HorneyAppearanceCatalog>();
            catalog.Configure(
                "s_1",
                string.Empty,
                new[]
                {
                    new HorneySkinDefinition("s_1", 0, 0, AppearanceAvailabilityMode.Always, outfits: new[]
                    {
                        new HorneyOutfitDefinition("o_dup", 10, 0)
                    }),
                    new HorneySkinDefinition("s_1", 10, 0, AppearanceAvailabilityMode.Always, outfits: new[]
                    {
                        new HorneyOutfitDefinition("o_dup", 10, 0)
                    })
                });

            var problems = new List<string>();
            AppearanceContentValidator.CollectProblems(catalog, null, problems);
            Assert.IsTrue(ContainsSubstring(problems, "дубликат идентификатора скина"), string.Join("\n", problems));
            Assert.IsTrue(ContainsSubstring(problems, "дубликат идентификатора аутфита"), string.Join("\n", problems));
        }

        /// <summary>
        /// Проверяет отлов конфликта идентификаторов между всеми 5 каталогами подсказок (Inv-2).
        /// </summary>
        [Test]
        public void ValidateCampaign_TooltipIdCollisionAcrossFiveCatalogs_ReportsError()
        {
            var b = _fixture.BuildValidCampaignBundle();
            _fixture.ConfigureTooltipCatalog(b.HorneyOutfitLooks, new[]
            {
                _fixture.MakeOutfitLook("h_out_1"),
                _fixture.MakeOutfitLook("h_out_2"),
                _fixture.MakeOutfitLook("prod_whip")
            });

            var problems = Validate(b);
            Assert.IsTrue(ContainsSubstring(problems, "Конфликт ключей подсказок"), string.Join("\n", problems));
        }

        /// <summary>
        /// Проверяет запрет предпочтений с 0 или 2 заполненными целями и битой перекрёстной ссылкой.
        /// </summary>
        [Test]
        public void ValidateCampaign_InvalidPreferencesZeroOrTwoTargetsOrMissingKey_ReportsErrors()
        {
            var b = _fixture.BuildValidCampaignBundle();
            b.Guest.Configure(
                b.Guest.Id,
                b.Guest.ClientType,
                b.Guest.AllowedOrders,
                b.Guest.SkinIds,
                defaultLeaveTextKeys: b.Guest.DefaultLeaveTextKeys,
                appearancePreferences: new[]
                {
                    new GuestAppearancePreference(string.Empty, string.Empty, AppearancePreferenceKind.GreenFlag),
                    new GuestAppearancePreference("h_skin_1", "h_out_1", AppearancePreferenceKind.RedFlag),
                    new GuestAppearancePreference("missing_skin", string.Empty, AppearancePreferenceKind.GreenFlag)
                });

            var problems = Validate(b);
            Assert.IsTrue(ContainsSubstring(problems, "не заданы ни HorneySkinId, ни HorneyOutfitId"), string.Join("\n", problems));
            Assert.IsTrue(ContainsSubstring(problems, "заполнены одновременно"), string.Join("\n", problems));
            Assert.IsTrue(ContainsSubstring(problems, "missing_skin"), string.Join("\n", problems));
        }

        /// <summary>
        /// Проверяет отлов дублирующихся имён переменных Naninovel и невалидных модификаторов в CampaignConfig.
        /// </summary>
        [Test]
        public void ValidateCampaign_DuplicateNaninovelVariablesAndInvalidDefaultModifier_ReportsErrors()
        {
            var b = _fixture.BuildValidCampaignBundle();
            b.Campaign.Configure(
                b.Campaign.Biomes,
                "Refused",
                100,
                25,
                2f,
                b.Campaign.FallbackLeaveScenes,
                b.Campaign.FallbackLeaveTextKeys,
                defaultGreenFlagModifiers: new[]
                {
                    new ModifierEntry(ModifierTarget.FreeIngredientChance, ModifierOperation.Percent, 10f)
                },
                horneySkinVariableName: "Refused",
                horneyOutfitVariableName: "DupVar",
                guestGreenFlagVariableName: "DupVar",
                guestRedFlagVariableName: string.Empty);

            var problems = Validate(b);
            Assert.IsTrue(ContainsSubstring(problems, "Refused"), string.Join("\n", problems));
            Assert.IsTrue(ContainsSubstring(problems, "DupVar"), string.Join("\n", problems));
            Assert.IsTrue(ContainsSubstring(problems, "FreeIngredientChance"), string.Join("\n", problems));
        }

        /// <summary>
        /// Проверяет отлов невалидных правил модификаторов особых скинов NPC (чужой скин и дубликат правила).
        /// </summary>
        [Test]
        public void ValidateCampaign_GuestSkinModifiersUnknownOrDuplicate_ReportsErrors()
        {
            var b = _fixture.BuildValidCampaignBundle();
            b.Guest.Configure(
                b.Guest.Id,
                b.Guest.ClientType,
                b.Guest.AllowedOrders,
                b.Guest.SkinIds,
                defaultLeaveTextKeys: b.Guest.DefaultLeaveTextKeys,
                skinModifiers: new[]
                {
                    new GuestSkinModifierRule("orc_vip"),
                    new GuestSkinModifierRule("orc_vip"),
                    new GuestSkinModifierRule("not_my_skin")
                });

            var problems = Validate(b);
            Assert.IsTrue(ContainsSubstring(problems, "дубликат правила модификаторов"), string.Join("\n", problems));
            Assert.IsTrue(ContainsSubstring(problems, "not_my_skin"), string.Join("\n", problems));
        }

        /// <summary>
        /// Запускает полную сквозную проверку кампании на тестовом комплекте.
        /// </summary>
        private static List<string> Validate(FullCampaignBundle b)
        {
            return ShopContentLookValidator.ValidateCampaign(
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
                b.HorneyOutfitLooks);
        }

        /// <summary>
        /// Проверяет наличие указанной подстроки хотя бы в одном сообщении списка ошибок.
        /// </summary>
        private static bool ContainsSubstring(IReadOnlyList<string> items, string needle)
        {
            for (var index = 0; index < items.Count; index++)
            {
                if (items[index].Contains(needle))
                    return true;
            }

            return false;
        }
    }
}
