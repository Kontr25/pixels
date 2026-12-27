using System.Collections.Generic;
using Game.Entry;
using Game.Ids;
using Game.Shop;
using Game.ShopView;
using Game.Tools.Inspector.Editor;
using NUnit.Framework;
using UnityEngine;

namespace Game.Node02.Tests
{
    /// <summary>
    /// Временные автопроверки валидации контента кампании (<see cref="ShopContentValidator"/>,
    /// <see cref="ShopContentLookValidator"/> — Inv-2) и самопроверки таблицы полей <see cref="IdFieldTable"/>.
    /// </summary>
    public sealed class ValidationAndTableTests
    {
        /// <summary>
        /// Список временных объектов Unity для гарантированного удаления после каждого теста.
        /// </summary>
        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        /// <summary>
        /// Освобождает временные объекты после каждого теста.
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
        /// Проверяет, что таблица полей идентификаторов <see cref="IdFieldTable"/> проходит самопроверку без ошибок.
        /// </summary>
        [Test]
        public void IdFieldTable_Validate_ReturnsTrue()
        {
            Assert.IsTrue(IdFieldTable.Validate());
        }

        /// <summary>
        /// Проверяет, что корректно собранная in-memory кампания проходит полную валидацию без ошибок.
        /// </summary>
        [Test]
        public void CampaignValidation_ValidInMemoryCampaign_HasZeroProblems()
        {
            var data = BuildValidCampaign();
            var problems = ShopContentLookValidator.ValidateCampaign(
                data.IdCatalog,
                data.GuestCatalog,
                data.Campaign,
                data.BiomeLooks,
                data.GuestLooks,
                data.ProductLooks);

            Assert.AreEqual(0, problems.Count, ShopContentLookValidator.FormatReport(problems));
        }

        /// <summary>
        /// Проверяет основные негативные кейсы Inv-2: дубликаты ID, неверные типы гостей,
        /// день с 0 гостей, отсутствие обязательных полей у Scripted и отсутствие записи в BiomeLookCatalog.
        /// </summary>
        [Test]
        public void CampaignValidation_NegativeCases_ReportsAllExpectedProblems()
        {
            var data = BuildValidCampaign();

            var brokenDay = CreateAsset<ShopDayConfig>();
            brokenDay.Configure(
                "d1",
                "",
                new[]
                {
                    new FixedVisitSlot("reg_1", data.Order, "reg_s1", VisitQueuePlacement.First, 1),
                    new FixedVisitSlot("scr_1", null, "", VisitQueuePlacement.First, 1, "")
                },
                regularMinCount: 3,
                regularMaxCount: 1);

            var zeroDay = CreateAsset<ShopDayConfig>();
            zeroDay.Configure("d_zero", "", null, 0, 0);

            var brokenBiome = CreateAsset<BiomeConfig>();
            brokenBiome.Configure("b1", new[] { "scr_1" }, new[] { brokenDay, zeroDay });

            var dupBiome = CreateAsset<BiomeConfig>();
            dupBiome.Configure("b1", new[] { "reg_1" }, new[] { brokenDay });

            var brokenCampaign = CreateAsset<CampaignConfig>();
            brokenCampaign.Configure(new[] { brokenBiome, dupBiome }, "", 100, 25, 2f, null, new[] { "leave.1" });

            var emptyBiomeLooks = CreateAsset<BiomeLookCatalog>();
            emptyBiomeLooks.Configure(null);

            var problems = ShopContentLookValidator.ValidateCampaign(
                data.IdCatalog,
                data.GuestCatalog,
                brokenCampaign,
                emptyBiomeLooks,
                data.GuestLooks,
                data.ProductLooks);

            var report = ShopContentLookValidator.FormatReport(problems);
            Assert.IsTrue(problems.Count >= 8, report);
            Assert.IsTrue(report.Contains("RefuseVariableName"), report);
            Assert.IsTrue(report.Contains("дубликат BiomeId"), report);
            Assert.IsTrue(report.Contains("дубликат DayId"), report);
            Assert.IsTrue(report.Contains("0 гостей"), report);
            Assert.IsTrue(report.Contains("RegularMaxCount"), report);
            Assert.IsTrue(report.Contains("рядовой гость 'reg_1' не допускается"), report);
            Assert.IsTrue(report.Contains("допускаются только Regular"), report);
            Assert.IsTrue(report.Contains("ScriptedVisitId"), report);
            Assert.IsTrue(report.Contains("BiomeLookCatalog"), report);
        }

        /// <summary>
        /// Собирает минимальный валидный набор in-memory конфигов кампании и каталогов вида.
        /// </summary>
        private ValidationFixture BuildValidCampaign()
        {
            var texture = new Texture2D(4, 4);
            _created.Add(texture);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
            _created.Add(sprite);

            var idCatalog = CreateAsset<IdCatalog>();
            idCatalog.Configure(
                new[]
                {
                    new IdCategory("Ingredient", System.Array.Empty<string>()),
                    new IdCategory("ProductVariant", System.Array.Empty<string>()),
                    new IdCategory("HorneySkin", System.Array.Empty<string>()),
                    new IdCategory("HorneyOutfit", System.Array.Empty<string>()),
                    new IdCategory("Guests", new[] { "reg_1", "scr_1", "str_1" }),
                    new IdCategory("Products", new[] { "prod_1" }),
                    new IdCategory("Orders", new[] { "ord_1" }),
                    new IdCategory("Skins", new[] { "reg_s1", "scr_s1", "str_s1" }),
                    new IdCategory("Days", new[] { "d1", "d2", "d_zero" }),
                    new IdCategory("Biomes", new[] { "b1" }),
                    new IdCategory("Scripted", new[] { "sv_1" })
                },
                new[]
                {
                    new IdFieldBinding(IdFieldKind.Ingredient, new[] { "Ingredient" }),
                    new IdFieldBinding(IdFieldKind.ProductVariant, new[] { "ProductVariant" }),
                    new IdFieldBinding(IdFieldKind.HorneySkin, new[] { "HorneySkin" }),
                    new IdFieldBinding(IdFieldKind.HorneyOutfit, new[] { "HorneyOutfit" }),
                    new IdFieldBinding(IdFieldKind.Guest, new[] { "Guests" }),
                    new IdFieldBinding(IdFieldKind.Product, new[] { "Products" }),
                    new IdFieldBinding(IdFieldKind.Order, new[] { "Orders" }),
                    new IdFieldBinding(IdFieldKind.GuestSkin, new[] { "Skins" }),
                    new IdFieldBinding(IdFieldKind.Day, new[] { "Days" }),
                    new IdFieldBinding(IdFieldKind.Biome, new[] { "Biomes" }),
                    new IdFieldBinding(IdFieldKind.ScriptedVisit, new[] { "Scripted" })
                });

            var product = CreateAsset<ProductAsset>();
            product.Configure("prod_1");

            var order = CreateAsset<OrderAsset>();
            order.Configure(
                "ord_1",
                "",
                true,
                0,
                0,
                5,
                0,
                null,
                new[] { new OrderHypothesis("hyp.1", DeductionOptionRole.Acceptable, null) },
                new[] { new OrderProductOption(product, DeductionOptionRole.Acceptable, 10, 5, "", "") });

            var reg = CreateAsset<GuestAsset>();
            reg.Configure("reg_1", GuestClientType.Regular, new[] { order }, new[] { "reg_s1" }, null, new[] { "leave.1" });

            var scr = CreateAsset<GuestAsset>();
            scr.Configure("scr_1", GuestClientType.Scripted, new[] { order }, new[] { "scr_s1" }, null, new[] { "leave.1" });

            var str = CreateAsset<GuestAsset>();
            str.Configure("str_1", GuestClientType.Story, new[] { order }, new[] { "str_s1" }, null, new[] { "leave.1" });

            var guestCatalog = CreateAsset<GuestCatalog>();
            guestCatalog.Configure(new[] { reg, scr, str });

            var d1 = CreateAsset<ShopDayConfig>();
            d1.Configure(
                "d1",
                "",
                new[]
                {
                    new FixedVisitSlot("scr_1", order, "scr_s1", VisitQueuePlacement.AtIndex, 2, "sv_1", 1, 1),
                    new FixedVisitSlot("str_1", order, "str_s1", VisitQueuePlacement.First, 1)
                },
                1,
                2);

            var d2 = CreateAsset<ShopDayConfig>();
            d2.Configure("d2", "", null, 1, 1);

            var biome = CreateAsset<BiomeConfig>();
            biome.Configure("b1", new[] { "reg_1" }, new[] { d1, d2 });

            var campaign = CreateAsset<CampaignConfig>();
            campaign.Configure(new[] { biome }, "service_refused", 100, 25, 2f, null, new[] { "leave.1" });

            var biomeLooks = CreateAsset<BiomeLookCatalog>();
            biomeLooks.Configure(new[] { new BiomeLookEntry("b1", "biome.1.name", null) });

            var guestLooks = CreateAsset<GuestLookCatalog>();
            guestLooks.Configure(new[]
            {
                new GuestLookEntry("reg_1", new[] { new GuestSkinLook("reg_s1", sprite, "name.reg") }),
                new GuestLookEntry("scr_1", new[] { new GuestSkinLook("scr_s1", sprite, "name.scr") }),
                new GuestLookEntry("str_1", new[] { new GuestSkinLook("str_s1", sprite, "name.str") })
            });

            var productLooks = CreateAsset<ProductLookCatalog>();
            ConfigureProductLooks(productLooks, "prod_1", sprite);

            return new ValidationFixture(
                idCatalog,
                guestCatalog,
                campaign,
                biomeLooks,
                guestLooks,
                productLooks,
                order);
        }

        /// <summary>
        /// Заполняет запись каталога вида товара через SerializedObject без изменения реальных ассетов.
        /// </summary>
        private static void ConfigureProductLooks(ProductLookCatalog catalog, string productId, Sprite icon)
        {
            var tooltipPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<StarterKit.Tooltips.StandardTooltipView>(
                "Assets/_Content/Prefabs/UIPrimitive/StandardTooltip.prefab");
            var serialized = new UnityEditor.SerializedObject(catalog);
            serialized.FindProperty("_windowPrefab").objectReferenceValue = tooltipPrefab;
            var entries = serialized.FindProperty("_entries");
            entries.arraySize = 1;
            var item = entries.GetArrayElementAtIndex(0);
            item.FindPropertyRelative("_id").stringValue = productId;
            item.FindPropertyRelative("_nameKey").stringValue = "prod.name";
            item.FindPropertyRelative("_descriptionKey").stringValue = "prod.desc";
            item.FindPropertyRelative("_icon").objectReferenceValue = icon;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Создаёт временный ScriptableObject и ставит его на удаление.
        /// </summary>
        private T CreateAsset<T>() where T : ScriptableObject
        {
            var instance = ScriptableObject.CreateInstance<T>();
            _created.Add(instance);
            return instance;
        }

        /// <summary>
        /// Набор временных объектов для проверки валидаторов кампании.
        /// </summary>
        private readonly struct ValidationFixture
        {
            /// <summary>
            /// Сохраняет ссылки на временные каталоги и конфиги.
            /// </summary>
            public ValidationFixture(
                IdCatalog idCatalog,
                GuestCatalog guestCatalog,
                CampaignConfig campaign,
                BiomeLookCatalog biomeLooks,
                GuestLookCatalog guestLooks,
                ProductLookCatalog productLooks,
                OrderAsset order)
            {
                IdCatalog = idCatalog;
                GuestCatalog = guestCatalog;
                Campaign = campaign;
                BiomeLooks = biomeLooks;
                GuestLooks = guestLooks;
                ProductLooks = productLooks;
                Order = order;
            }

            /// <summary>
            /// Каталог идентификаторов.
            /// </summary>
            public IdCatalog IdCatalog { get; }

            /// <summary>
            /// Реестр гостей.
            /// </summary>
            public GuestCatalog GuestCatalog { get; }

            /// <summary>
            /// Конфиг кампании.
            /// </summary>
            public CampaignConfig Campaign { get; }

            /// <summary>
            /// Каталог вида биомов.
            /// </summary>
            public BiomeLookCatalog BiomeLooks { get; }

            /// <summary>
            /// Каталог вида гостей.
            /// </summary>
            public GuestLookCatalog GuestLooks { get; }

            /// <summary>
            /// Каталог вида товаров.
            /// </summary>
            public ProductLookCatalog ProductLooks { get; }

            /// <summary>
            /// Тестовый заказ.
            /// </summary>
            public OrderAsset Order { get; }
        }
    }
}
