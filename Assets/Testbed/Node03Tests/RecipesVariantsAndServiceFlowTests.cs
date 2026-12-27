using System.Collections.Generic;
using Game.Economy;
using Game.Entry;
using Game.Ids;
using Game.Shop;
using Game.ShopView;
using Game.Tools.Inspector;
using NUnit.Framework;
using StarterKit.Tooltips;
using UnityEditor;
using UnityEngine;

namespace Game.Node03.Tests
{
    /// <summary>
    /// Временные EditMode-проверки Узла 03 для рецептов, вариантов товаров, сквозной валидации (Inv-6),
    /// провала при ресурсном тупике (Inv-9), отмены крафта (Inv-7), подсказок рецепта и IdFieldTable.
    /// </summary>
    public sealed class RecipesVariantsAndServiceFlowTests
    {
        /// <summary>
        /// Временные объекты Unity для освобождения после каждого теста.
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
        /// Проверяет, что расширенная таблица полей <see cref="IdFieldTable"/> проходит самопроверку без ошибок.
        /// </summary>
        [Test]
        public void IdFieldTable_Validate_PassesWithEconomyAndVariantFields()
        {
            Assert.IsTrue(IdFieldTable.Validate());
        }

        /// <summary>
        /// Проверяет вычисление эффективного рецепта для режимов UseBase, AddToBase и ReplaceBase.
        /// </summary>
        [Test]
        public void ProductAsset_GetEffectiveRecipe_HandlesBaseUseAddAndReplaceModes()
        {
            var product = CreateAsset<ProductAsset>();
            product.Configure(
                "pleasurer",
                new[]
                {
                    new RecipeIngredient("ing_base", 2),
                    new RecipeIngredient("ing_wire", 1)
                },
                new[]
                {
                    new ProductVariantDefinition("pleasurer_classic", ProductVariantRecipeMode.UseBase),
                    new ProductVariantDefinition(
                        "pleasurer_spiked",
                        ProductVariantRecipeMode.AddToBase,
                        new[]
                        {
                            new RecipeIngredient("ing_base", 1),
                            new RecipeIngredient("ing_spikes", 2)
                        }),
                    new ProductVariantDefinition(
                        "pleasurer_gold",
                        ProductVariantRecipeMode.ReplaceBase,
                        new[] { new RecipeIngredient("ing_gold", 4) })
                });

            var baseRecipe = product.GetEffectiveRecipe();
            Assert.AreEqual(2, baseRecipe.Count);

            var classic = product.GetEffectiveRecipe("pleasurer_classic");
            Assert.AreEqual(2, classic.Count);

            var spiked = product.GetEffectiveRecipe("pleasurer_spiked");
            Assert.AreEqual(3, spiked.Count);
            Assert.AreEqual("ing_base", spiked[0].IngredientId);
            Assert.AreEqual(3, spiked[0].Amount);
            Assert.AreEqual("ing_wire", spiked[1].IngredientId);
            Assert.AreEqual(1, spiked[1].Amount);
            Assert.AreEqual("ing_spikes", spiked[2].IngredientId);
            Assert.AreEqual(2, spiked[2].Amount);

            var gold = product.GetEffectiveRecipe("pleasurer_gold");
            Assert.AreEqual(1, gold.Count);
            Assert.AreEqual("ing_gold", gold[0].IngredientId);
            Assert.AreEqual(4, gold[0].Amount);
        }

        /// <summary>
        /// Проверяет Inv-6: валидация двух разных вариантов одного ProductAsset проходит без ошибок,
        /// а дубль пары (ProductId, VariantId), неизвестный ингредиент в рецепте, непустой UseBase
        /// и конфликт ID между тремя каталогами подсказок ловятся валидатором.
        /// </summary>
        [Test]
        public void CampaignValidation_Inv6_ValidatesVariantsRecipesAndCrossCatalogUniqueness()
        {
            var fixture = BuildValidFixture();
            var validProblems = ShopContentLookValidator.ValidateCampaign(
                fixture.IdCatalog,
                fixture.GuestCatalog,
                fixture.Campaign,
                fixture.IngredientCatalog,
                fixture.EconomyConfig,
                fixture.BiomeLooks,
                fixture.GuestLooks,
                fixture.ProductLooks,
                fixture.VariantLooks,
                fixture.IngredientLooks);
            Assert.AreEqual(0, validProblems.Count, ShopContentLookValidator.FormatReport(validProblems));

            var brokenProduct = CreateAsset<ProductAsset>();
            brokenProduct.Configure(
                "prod_1",
                new[] { new RecipeIngredient("ing_missing_in_catalog", 1) },
                new[]
                {
                    new ProductVariantDefinition(
                        "var_1",
                        ProductVariantRecipeMode.UseBase,
                        new[] { new RecipeIngredient("ing_1", 1) })
                });

            var brokenOrder = CreateAsset<OrderAsset>();
            brokenOrder.Configure(
                "ord_1",
                "",
                false,
                0,
                0,
                5,
                0,
                null,
                new[] { new OrderHypothesis("hyp.1", DeductionOptionRole.Acceptable, null) },
                new[]
                {
                    new OrderProductOption(brokenProduct, DeductionOptionRole.Acceptable, 10, 0, "", "", "var_1"),
                    new OrderProductOption(brokenProduct, DeductionOptionRole.Wrong, 0, 0, "", "", "var_1")
                });

            var brokenGuest = CreateAsset<GuestAsset>();
            brokenGuest.Configure("reg_1", GuestClientType.Regular, new[] { brokenOrder }, new[] { "s1" }, null, new[] { "leave.1" });
            var brokenGuests = CreateAsset<GuestCatalog>();
            brokenGuests.Configure(new[] { brokenGuest });

            var collidingIngredientLooks = CreateAsset<IngredientLookCatalog>();
            ConfigureLookCatalog(collidingIngredientLooks, new[] { ("ing_1", fixture.Sprite), ("prod_1", fixture.Sprite) });

            var brokenProblems = ShopContentLookValidator.ValidateCampaign(
                fixture.IdCatalog,
                brokenGuests,
                fixture.Campaign,
                fixture.IngredientCatalog,
                fixture.EconomyConfig,
                fixture.BiomeLooks,
                fixture.GuestLooks,
                fixture.ProductLooks,
                fixture.VariantLooks,
                collidingIngredientLooks);

            var report = ShopContentLookValidator.FormatReport(brokenProblems);
            Assert.IsTrue(report.Contains("UseBase"), report);
            Assert.IsTrue(report.Contains("дубликат товара"), report);
            Assert.IsTrue(report.Contains("ing_missing_in_catalog"), report);
            Assert.IsTrue(report.Contains("Конфликт ключей подсказок"), report);
        }

        /// <summary>
        /// Проверяет Inv-7 и Inv-9: FailByNoResources в ServiceSession и ProgressionSection (перенос заскриптованного),
        /// пустой расход при отмене крафта и динамические строки рецепта в подсказке товара/варианта.
        /// </summary>
        [Test]
        public void ServiceSessionAndTooltips_Inv7Inv9_DeadlockFailureCraftCancelAndRecipeTooltip()
        {
            var fixture = BuildValidFixture();
            var session = new ServiceSession(fixture.Order, fixture.ScriptedGuest, fixture.Campaign, new System.Random(1));
            session.CompleteDialog(false);
            session.SelectHypothesis(0);
            session.ConfirmHypothesis();
            Assert.AreEqual(ServicePhase.ProductSelection, session.Phase);

            session.FailByNoResources();
            Assert.AreEqual(ServicePhase.Reaction, session.Phase);
            Assert.AreEqual(ServiceResultKind.FailedNoResources, session.Outcome.ResultKind);
            Assert.AreEqual(-5, session.Outcome.CoinsDelta);
            Assert.AreEqual(0, session.Outcome.ConsumedIngredients.Count);

            session.CompleteReaction();
            Assert.AreEqual(ServicePhase.Failed, session.Phase);

            var progression = new ProgressionSection();
            var visit = new PlannedVisit(
                fixture.ScriptedGuest,
                "s1",
                fixture.Order,
                scriptedVisitId: "sv_1",
                retriesRemainingOnFail: 1,
                lastValidDayIndex: 2);
            progression.BeginDay(0, 0, new[] { visit });
            progression.RecordVisitCompleted(session.Outcome, visit, "b1", 0, biomeDaysCount: 3);
            Assert.AreEqual(1, progression.FailedCount);
            Assert.AreEqual(1, progression.PendingRetries.Count);

            var cancelled = new CraftResult(
                CraftOutcomeKind.Cancelled,
                new[] { new RecipeIngredient("ing_1", 2) });
            Assert.AreEqual(0, cancelled.ConsumedIngredients.Count);

            var tooltipViewGo = new GameObject("TempTooltipView");
            _created.Add(tooltipViewGo);
            var captureView = tooltipViewGo.AddComponent<CaptureStandardTooltipView>();

            var recipeLines = new[]
            {
                new ProductRecipeLineViewData("ing.1.name", 1, 3)
            };
            fixture.ProductLooks.Apply(captureView, fixture.ProductLooks.GetEntry(0), new object[] { recipeLines });
            Assert.IsTrue(captureView.LastData.Text.Contains("1 / 3"), captureView.LastData.Text);

            fixture.ProductLooks.Apply(captureView, fixture.ProductLooks.GetEntry(0), null);
            Assert.IsFalse(captureView.LastData.Text.Contains("1 / 3"), captureView.LastData.Text);

            fixture.VariantLooks.Apply(captureView, fixture.VariantLooks.GetEntry(0), new object[] { recipeLines });
            Assert.IsTrue(captureView.LastData.Text.Contains("1 / 3"), captureView.LastData.Text);
        }

        /// <summary>
        /// Проверяет Inv-9 и Inv-7 в ServiceSession: отброшенный неверный товар не переходит в InsufficientIngredients,
        /// а при отмене крафта CompleteCraft(Cancelled) не формирует итог и ничего не списывает.
        /// </summary>
        [Test]
        public void ServiceSession_Inv9AndCraftCancel_PreservesRejectedPriorityAndSkipsConsumptionOnCancel()
        {
            var fixture = BuildValidFixture();
            var product = CreateAsset<ProductAsset>();
            product.Configure("prod_1", new[] { new RecipeIngredient("ing_1", 2) });

            var wrongOrder = CreateAsset<OrderAsset>();
            wrongOrder.Configure(
                "ord_1",
                "",
                false,
                0,
                0,
                5,
                0,
                null,
                new[] { new OrderHypothesis("hyp.1", DeductionOptionRole.Acceptable, null) },
                new[]
                {
                    new OrderProductOption(product, DeductionOptionRole.Wrong, 0, 0),
                    new OrderProductOption(product, DeductionOptionRole.Acceptable, 20, 0)
                });

            var session = new ServiceSession(wrongOrder, fixture.ScriptedGuest, fixture.Campaign, new System.Random(2));
            session.CompleteDialog(false);
            session.SelectHypothesis(0);
            session.ConfirmHypothesis();

            var moodBefore = session.Mood;
            session.SelectProduct(0);
            Assert.AreEqual(moodBefore - fixture.Campaign.WrongChoiceMoodPenalty, session.Mood);
            Assert.IsTrue(((HashSet<int>)session.RejectedProductIndices).Contains(0));

            var inventory = new InventorySection();
            var slot0State = ((HashSet<int>)session.RejectedProductIndices).Contains(0)
                ? ProductSlotState.Rejected
                : RecipeEconomyRules.HasIngredients(new[] { new IngredientAmount("ing_1", 2) }, inventory)
                    ? ProductSlotState.Available
                    : ProductSlotState.InsufficientIngredients;
            Assert.AreEqual(ProductSlotState.Rejected, slot0State);

            var moodAfterWrong = session.Mood;
            session.SelectProduct(1);
            Assert.AreEqual(ServicePhase.Crafting, session.Phase);
            Assert.AreEqual(moodAfterWrong, session.Mood);

            session.CompleteCraft(new CraftResult(
                CraftOutcomeKind.Cancelled,
                new[] { new RecipeIngredient("ing_1", 2) }));
            Assert.AreEqual(ServicePhase.Crafting, session.Phase);
            Assert.IsNull(session.Outcome);

            session.CompleteCraft(new CraftResult(
                CraftOutcomeKind.Succeeded,
                new[] { new RecipeIngredient("ing_1", 2) }));
            Assert.AreEqual(ServicePhase.Reaction, session.Phase);
            Assert.AreEqual(1, session.Outcome.ConsumedIngredients.Count);
            Assert.AreEqual("ing_1", session.Outcome.ConsumedIngredients[0].IngredientId);
            Assert.AreEqual(2, session.Outcome.ConsumedIngredients[0].Amount);
        }

        /// <summary>
        /// Собирает полный валидный набор in-memory конфигов кампании, экономики и каталогов вида.
        /// </summary>
        private FullValidationFixture BuildValidFixture()
        {
            var texture = new Texture2D(4, 4);
            _created.Add(texture);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
            _created.Add(sprite);

            var idCatalog = CreateAsset<IdCatalog>();
            idCatalog.Configure(
                new[]
                {
                    new IdCategory("HorneySkin", System.Array.Empty<string>()),
                    new IdCategory("HorneyOutfit", System.Array.Empty<string>()),
                    new IdCategory("Guests", new[] { "reg_1", "scr_1" }),
                    new IdCategory("Products", new[] { "prod_1" }),
                    new IdCategory("Orders", new[] { "ord_1" }),
                    new IdCategory("Skins", new[] { "s1" }),
                    new IdCategory("Days", new[] { "d1" }),
                    new IdCategory("Biomes", new[] { "b1" }),
                    new IdCategory("Scripted", new[] { "sv_1" }),
                    new IdCategory("Ingredients", new[] { "ing_1", "ing_2" }),
                    new IdCategory("Variants", new[] { "var_1", "var_2" })
                },
                new[]
                {
                    new IdFieldBinding(IdFieldKind.HorneySkin, new[] { "HorneySkin" }),
                    new IdFieldBinding(IdFieldKind.HorneyOutfit, new[] { "HorneyOutfit" }),
                    new IdFieldBinding(IdFieldKind.Guest, new[] { "Guests" }),
                    new IdFieldBinding(IdFieldKind.Product, new[] { "Products" }),
                    new IdFieldBinding(IdFieldKind.Order, new[] { "Orders" }),
                    new IdFieldBinding(IdFieldKind.GuestSkin, new[] { "Skins" }),
                    new IdFieldBinding(IdFieldKind.Day, new[] { "Days" }),
                    new IdFieldBinding(IdFieldKind.Biome, new[] { "Biomes" }),
                    new IdFieldBinding(IdFieldKind.ScriptedVisit, new[] { "Scripted" }),
                    new IdFieldBinding(IdFieldKind.Ingredient, new[] { "Ingredients" }),
                    new IdFieldBinding(IdFieldKind.ProductVariant, new[] { "Variants" })
                });

            var ingredientCatalog = CreateAsset<IngredientCatalog>();
            ingredientCatalog.Configure(new[]
            {
                new IngredientDefinition("ing_1", 10, 0, IngredientAvailabilityMode.Always),
                new IngredientDefinition("ing_2", 0, 2, IngredientAvailabilityMode.StoryOnly)
            });

            var economyConfig = CreateAsset<EconomyConfig>();
            economyConfig.Configure(
                new[] { new IngredientAmount("ing_1", 2) },
                false,
                new CurrencyExchangeRate(10, 1),
                new CurrencyExchangeRate(1, 5),
                false);

            var product = CreateAsset<ProductAsset>();
            product.Configure(
                "prod_1",
                new[] { new RecipeIngredient("ing_1", 1) },
                new[]
                {
                    new ProductVariantDefinition("var_1", ProductVariantRecipeMode.UseBase),
                    new ProductVariantDefinition(
                        "var_2",
                        ProductVariantRecipeMode.AddToBase,
                        new[] { new RecipeIngredient("ing_2", 1) })
                });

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
                new[]
                {
                    new OrderProductOption(product, DeductionOptionRole.Acceptable, 20, 0, "", "", "var_1"),
                    new OrderProductOption(product, DeductionOptionRole.Priority, 30, 2, "", "", "var_2")
                });

            var regGuest = CreateAsset<GuestAsset>();
            regGuest.Configure("reg_1", GuestClientType.Regular, new[] { order }, new[] { "s1" }, null, new[] { "leave.1" });
            var scriptedGuest = CreateAsset<GuestAsset>();
            scriptedGuest.Configure("scr_1", GuestClientType.Scripted, new[] { order }, new[] { "s1" }, null, new[] { "leave.1" });

            var guestCatalog = CreateAsset<GuestCatalog>();
            guestCatalog.Configure(new[] { regGuest, scriptedGuest });

            var day = CreateAsset<ShopDayConfig>();
            day.Configure("d1", "", null, 1, 1);

            var biome = CreateAsset<BiomeConfig>();
            biome.Configure("b1", new[] { "reg_1" }, new[] { day });

            var campaign = CreateAsset<CampaignConfig>();
            campaign.Configure(new[] { biome }, "service_refused", 100, 25, 2f, null, new[] { "leave.1" });

            var biomeLooks = CreateAsset<BiomeLookCatalog>();
            biomeLooks.Configure(new[] { new BiomeLookEntry("b1", "biome.1.name", null) });

            var guestLooks = CreateAsset<GuestLookCatalog>();
            guestLooks.Configure(new[]
            {
                new GuestLookEntry("reg_1", new[] { new GuestSkinLook("s1", sprite, "guest.reg") }),
                new GuestLookEntry("scr_1", new[] { new GuestSkinLook("s1", sprite, "guest.scr") })
            });

            var productLooks = CreateAsset<ProductLookCatalog>();
            ConfigureLookCatalog(productLooks, new[] { ("prod_1", sprite) });

            var variantLooks = CreateAsset<ProductVariantLookCatalog>();
            ConfigureLookCatalog(variantLooks, new[] { ("var_1", sprite), ("var_2", sprite) });

            var ingredientLooks = CreateAsset<IngredientLookCatalog>();
            ConfigureLookCatalog(ingredientLooks, new[] { ("ing_1", sprite), ("ing_2", sprite) });

            return new FullValidationFixture(
                sprite,
                idCatalog,
                guestCatalog,
                campaign,
                ingredientCatalog,
                economyConfig,
                biomeLooks,
                guestLooks,
                productLooks,
                variantLooks,
                ingredientLooks,
                order,
                scriptedGuest);
        }

        /// <summary>
        /// Заполняет каталог подсказок через SerializedObject без изменения проектных ассетов.
        /// </summary>
        private static void ConfigureLookCatalog(
            ScriptableObject catalog,
            IReadOnlyList<(string Id, Sprite Icon)> entriesData)
        {
            var tooltipPrefab = AssetDatabase.LoadAssetAtPath<StandardTooltipView>(
                "Assets/_Content/Prefabs/UIPrimitive/StandardTooltip.prefab");
            var serialized = new SerializedObject(catalog);
            serialized.FindProperty("_windowPrefab").objectReferenceValue = tooltipPrefab;
            var entries = serialized.FindProperty("_entries");
            entries.arraySize = entriesData.Count;

            for (var index = 0; index < entriesData.Count; index++)
            {
                var item = entries.GetArrayElementAtIndex(index);
                item.FindPropertyRelative("_id").stringValue = entriesData[index].Id;
                item.FindPropertyRelative("_nameKey").stringValue = entriesData[index].Id + ".name";
                item.FindPropertyRelative("_descriptionKey").stringValue = entriesData[index].Id + ".desc";
                item.FindPropertyRelative("_icon").objectReferenceValue = entriesData[index].Icon;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Создаёт временный ScriptableObject и регистрирует его на удаление.
        /// </summary>
        private T CreateAsset<T>() where T : ScriptableObject
        {
            var instance = ScriptableObject.CreateInstance<T>();
            _created.Add(instance);
            return instance;
        }

        /// <summary>
        /// Тестовое окно подсказки для перехвата собранных данных <see cref="StandardTooltipData"/>.
        /// </summary>
        private sealed class CaptureStandardTooltipView : TooltipView<StandardTooltipData>
        {
            /// <summary>
            /// Последние переданные данные подсказки.
            /// </summary>
            public StandardTooltipData LastData { get; private set; }

            /// <summary>
            /// Сохраняет переданные данные подсказки для проверок.
            /// </summary>
            public override void Bind(StandardTooltipData data)
            {
                LastData = data;
            }
        }

        /// <summary>
        /// Набор временных конфигов для сквозных тестов Узла 03.
        /// </summary>
        private readonly struct FullValidationFixture
        {
            /// <summary>
            /// Сохраняет ссылки на временные конфиги и каталоги.
            /// </summary>
            public FullValidationFixture(
                Sprite sprite,
                IdCatalog idCatalog,
                GuestCatalog guestCatalog,
                CampaignConfig campaign,
                IngredientCatalog ingredientCatalog,
                EconomyConfig economyConfig,
                BiomeLookCatalog biomeLooks,
                GuestLookCatalog guestLooks,
                ProductLookCatalog productLooks,
                ProductVariantLookCatalog variantLooks,
                IngredientLookCatalog ingredientLooks,
                OrderAsset order,
                GuestAsset scriptedGuest)
            {
                Sprite = sprite;
                IdCatalog = idCatalog;
                GuestCatalog = guestCatalog;
                Campaign = campaign;
                IngredientCatalog = ingredientCatalog;
                EconomyConfig = economyConfig;
                BiomeLooks = biomeLooks;
                GuestLooks = guestLooks;
                ProductLooks = productLooks;
                VariantLooks = variantLooks;
                IngredientLooks = ingredientLooks;
                Order = order;
                ScriptedGuest = scriptedGuest;
            }

            /// <summary>
            /// Временный спрайт иконки.
            /// </summary>
            public Sprite Sprite { get; }

            /// <summary>
            /// Каталог идентификаторов.
            /// </summary>
            public IdCatalog IdCatalog { get; }

            /// <summary>
            /// Каталог гостей.
            /// </summary>
            public GuestCatalog GuestCatalog { get; }

            /// <summary>
            /// Конфиг кампании.
            /// </summary>
            public CampaignConfig Campaign { get; }

            /// <summary>
            /// Каталог ингредиентов.
            /// </summary>
            public IngredientCatalog IngredientCatalog { get; }

            /// <summary>
            /// Конфиг экономики.
            /// </summary>
            public EconomyConfig EconomyConfig { get; }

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
            /// Каталог вида вариантов товаров.
            /// </summary>
            public ProductVariantLookCatalog VariantLooks { get; }

            /// <summary>
            /// Каталог вида ингредиентов.
            /// </summary>
            public IngredientLookCatalog IngredientLooks { get; }

            /// <summary>
            /// Тестовый заказ.
            /// </summary>
            public OrderAsset Order { get; }

            /// <summary>
            /// Тестовый заскриптованный гость.
            /// </summary>
            public GuestAsset ScriptedGuest { get; }
        }
    }
}
