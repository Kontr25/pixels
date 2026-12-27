using System;
using System.Collections.Generic;
using System.Reflection;
using Game.Appearance;
using Game.Economy;
using Game.Host;
using Game.Ids;
using Game.Modifiers;
using Game.Player;
using Game.Shop;
using Game.ShopView;
using StarterKit.Tooltips;
using UnityEngine;

namespace Game.Node06.Tests
{
    /// <summary>
    /// Временный проигрыватель сцен в памяти для автотестов Узла 06: хранит все записанные переменные
    /// сценария и фиксирует историю записей для проверки однонаправленного проброса и сброса флагов.
    /// </summary>
    internal sealed class MemoryScenePlayer : IScenePlayer
    {
        /// <summary>
        /// Словарь текущих значений переменных сценария.
        /// </summary>
        private readonly Dictionary<string, SceneVariable> _variables =
            new Dictionary<string, SceneVariable>(StringComparer.Ordinal);

        /// <summary>
        /// Журнал всех вызовов записи переменных в хронологическом порядке.
        /// </summary>
        public List<SceneVariable> WriteHistory { get; } = new List<SceneVariable>();

        /// <summary>
        /// Мгновенно завершает проигрывание сцены с успехом.
        /// </summary>
        public Awaitable<bool> Play(string scene)
        {
            var source = new AwaitableCompletionSource<bool>();
            source.SetResult(true);
            return source.Awaitable;
        }

        /// <summary>
        /// Останавливает активную сцену.
        /// </summary>
        public void Stop()
        {
        }

        /// <summary>
        /// Прерывает сцену со скрытием актёров без сброса переменных.
        /// </summary>
        public Awaitable StopAndHideAsync()
        {
            var source = new AwaitableCompletionSource();
            source.SetResult();
            return source.Awaitable;
        }

        /// <summary>
        /// Ставит проигрывание на паузу или снимает её.
        /// </summary>
        public void Hold(bool paused)
        {
        }

        /// <summary>
        /// Сбрасывает переменные проигрывателя сцен.
        /// </summary>
        public Awaitable Reset()
        {
            _variables.Clear();
            var source = new AwaitableCompletionSource();
            source.SetResult();
            return source.Awaitable;
        }

        /// <summary>
        /// Возвращает снимок всех текущих переменных сценария.
        /// </summary>
        public IReadOnlyList<SceneVariable> TakeVariables()
        {
            return new List<SceneVariable>(_variables.Values);
        }

        /// <summary>
        /// Восстанавливает переменные сценария после сброса.
        /// </summary>
        public void RestoreVariables(IReadOnlyList<SceneVariable> variables)
        {
            _variables.Clear();

            if (variables == null)
                return;

            for (var index = 0; index < variables.Count; index++)
                WriteVariable(variables[index]);
        }

        /// <summary>
        /// Читает переменную сценария по имени.
        /// </summary>
        public bool TryReadVariable(string name, out SceneVariable variable)
        {
            if (string.IsNullOrEmpty(name))
            {
                variable = default;
                return false;
            }

            return _variables.TryGetValue(name, out variable);
        }

        /// <summary>
        /// Записывает переменную сценария и добавляет её в историю записей.
        /// </summary>
        public void WriteVariable(SceneVariable variable)
        {
            if (string.IsNullOrEmpty(variable.Name))
                return;

            _variables[variable.Name] = variable;
            WriteHistory.Add(variable);
        }
    }

    /// <summary>
    /// Временное хранилище снимков игрока в памяти для автотестов Узла 06.
    /// </summary>
    internal sealed class MemoryPlayerStateStorage : IPlayerStateStorage
    {
        /// <summary>Отказ при записи служебной точки.</summary>
        public bool FailFinal { get; set; }

        /// <summary>Управляемое завершение записи начала финала.</summary>
        public AwaitableCompletionSource<bool> FinalGate { get; set; }

        /// <summary>Отказ при записи автосохранения.</summary>
        public bool FailAuto { get; set; }

        /// <summary>Число попыток записи автосохранения.</summary>
        public int AutoAttempts { get; private set; }

        /// <summary>Снимки всех попыток записи начала финала.</summary>
        public List<string> FinalAttempts { get; } = new List<string>();

        /// <summary>
        /// Сохранённый JSON автосохранения.
        /// </summary>
        public string AutosaveJson { get; set; }

        /// <summary>
        /// Сохранённый JSON начала финального дня.
        /// </summary>
        public string FinalDayJson { get; set; }

        /// <summary>
        /// Сохранённые JSON контрольных точек по их ключам.
        /// </summary>
        public Dictionary<string, string> Checkpoints { get; } =
            new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Проверяет наличие валидного автосохранения.
        /// </summary>
        public Awaitable<bool> HasAutosaveAsync()
        {
            var result = !string.IsNullOrWhiteSpace(AutosaveJson);
            return Completed(result);
        }

        /// <summary>
        /// Читает автосохранение из памяти.
        /// </summary>
        public Awaitable<PlayerStateRead> ReadAutosaveAsync()
        {
            return Completed(ParseJson(AutosaveJson));
        }

        /// <summary>
        /// Записывает автосохранение в память.
        /// </summary>
        public Awaitable<bool> WriteAutosaveAsync(PlayerStateSnapshot snapshot)
        {
            AutoAttempts++;
            if (FailAuto)
                return Completed(false);
            AutosaveJson = JsonUtility.ToJson(snapshot);
            return Completed(true);
        }

        /// <summary>
        /// Читает служебную точку начала финального дня.
        /// </summary>
        public Awaitable<PlayerStateRead> ReadFinalDayStartAsync()
        {
            return Completed(ParseJson(FinalDayJson));
        }

        /// <summary>
        /// Записывает служебную точку начала финального дня.
        /// </summary>
        public Awaitable<bool> WriteFinalDayStartAsync(PlayerStateSnapshot snapshot)
        {
            FinalAttempts.Add(JsonUtility.ToJson(snapshot));
            if (FinalGate != null)
                return FinalGate.Awaitable;
            if (FailFinal)
                return Completed(false);
            FinalDayJson = JsonUtility.ToJson(snapshot);
            return Completed(true);
        }

        /// <summary>
        /// Читает именованную контрольную точку.
        /// </summary>
        public Awaitable<PlayerStateRead> ReadCheckpointAsync(string checkpointId)
        {
            return Completed(Checkpoints.TryGetValue(checkpointId, out var json)
                ? ParseJson(json)
                : PlayerStateRead.Missing());
        }

        /// <summary>
        /// Записывает именованную контрольную точку.
        /// </summary>
        public Awaitable<bool> WriteCheckpointAsync(string checkpointId, PlayerStateSnapshot snapshot)
        {
            Checkpoints[checkpointId] = JsonUtility.ToJson(snapshot);
            return Completed(true);
        }

        /// <summary>
        /// Удаляет именованную контрольную точку.
        /// </summary>
        public Awaitable<bool> DeleteCheckpointAsync(string checkpointId)
        {
            Checkpoints.Remove(checkpointId);
            return Completed(true);
        }

        /// <summary>
        /// Очищает все сохранённые снимки.
        /// </summary>
        public Awaitable<bool> ClearAllAsync()
        {
            AutosaveJson = null;
            FinalDayJson = null;
            Checkpoints.Clear();
            return Completed(true);
        }

        /// <summary>
        /// Разбирает JSON снимка игрока с проверкой целостности.
        /// </summary>
        private static PlayerStateRead ParseJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return PlayerStateRead.Missing();

            return PlayerSnapshotCheck.ParseAndCheck(json);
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
    }

    /// <summary>
    /// Фабрика временных ScriptableObject и спрайтов в памяти для автотестов Узла 06 с гарантированной очисткой.
    /// </summary>
    internal sealed class Node06Fixture : IDisposable
    {
        /// <summary>
        /// Созданные объекты Unity для уничтожения в Dispose.
        /// </summary>
        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        /// <summary>
        /// Заглушка спрайта для валидации каталогов вида.
        /// </summary>
        public Sprite StubSprite { get; }

        /// <summary>
        /// Заглушка префаба окна стандартной подсказки для каталогов вида.
        /// </summary>
        public StandardTooltipView StubTooltipPrefab { get; }

        /// <summary>
        /// Создаёт фикстуру и базовые заглушки спрайта и окна подсказки.
        /// </summary>
        public Node06Fixture()
        {
            var tex = new Texture2D(4, 4);
            _created.Add(tex);
            StubSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            _created.Add(StubSprite);

            var tooltipGo = new GameObject("StubTooltipPrefab");
            tooltipGo.hideFlags = HideFlags.HideAndDontSave;
            _created.Add(tooltipGo);
            StubTooltipPrefab = tooltipGo.AddComponent<StandardTooltipView>();
        }

        /// <summary>
        /// Создаёт временный ScriptableObject и регистрирует его на удаление.
        /// </summary>
        public T CreateAsset<T>(string name = null) where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            asset.name = name ?? typeof(T).Name;
            _created.Add(asset);
            return asset;
        }

        /// <summary>
        /// Настраивает префаб и массив записей в наследнике <see cref="TooltipCatalog{TEntry, TViewData}"/>.
        /// </summary>
        public void ConfigureTooltipCatalog<TEntry>(
            TooltipCatalog<TEntry, StandardTooltipData> catalog,
            TEntry[] entries)
            where TEntry : TooltipEntry
        {
            SetField(catalog, "_windowPrefab", StubTooltipPrefab);
            SetField(catalog, "_entries", entries ?? Array.Empty<TEntry>());
        }

        /// <summary>
        /// Создаёт запись вида скина Хорни с заданными полями.
        /// </summary>
        public HorneySkinLookEntry MakeSkinLook(
            string id,
            Sprite shopSprite = null,
            Sprite icon = null,
            string nameKey = "skin_name",
            string descKey = "skin_desc")
        {
            var entry = new HorneySkinLookEntry();
            SetField(entry, "_id", id);
            SetField(entry, "_shopSprite", shopSprite ?? StubSprite);
            SetField(entry, "_icon", icon);
            SetField(entry, "_nameKey", nameKey);
            SetField(entry, "_descriptionKey", descKey);
            return entry;
        }

        /// <summary>
        /// Создаёт запись вида аутфита Хорни с заданными полями.
        /// </summary>
        public HorneyOutfitLookEntry MakeOutfitLook(
            string id,
            Sprite shopSprite = null,
            Sprite icon = null,
            string nameKey = "outfit_name",
            string descKey = "outfit_desc")
        {
            var entry = new HorneyOutfitLookEntry();
            SetField(entry, "_id", id);
            SetField(entry, "_shopSprite", shopSprite ?? StubSprite);
            SetField(entry, "_icon", icon);
            SetField(entry, "_nameKey", nameKey);
            SetField(entry, "_descriptionKey", descKey);
            return entry;
        }

        /// <summary>
        /// Создаёт запись вида товара для проверки глобальной уникальности 5 каталогов подсказок.
        /// </summary>
        public ProductLookEntry MakeProductLook(string id)
        {
            var entry = new ProductLookEntry();
            SetField(entry, "_id", id);
            SetField(entry, "_icon", StubSprite);
            SetField(entry, "_nameKey", "prod_name");
            SetField(entry, "_descriptionKey", "prod_desc");
            return entry;
        }

        /// <summary>
        /// Создаёт запись вида ингредиента.
        /// </summary>
        public IngredientLookEntry MakeIngredientLook(string id)
        {
            var entry = new IngredientLookEntry();
            SetField(entry, "_id", id);
            SetField(entry, "_icon", StubSprite);
            SetField(entry, "_nameKey", "ing_name");
            SetField(entry, "_descriptionKey", "ing_desc");
            return entry;
        }

        /// <summary>
        /// Создаёт запись вида варианта товара.
        /// </summary>
        public ProductVariantLookEntry MakeVariantLook(string id)
        {
            var entry = new ProductVariantLookEntry();
            SetField(entry, "_id", id);
            SetField(entry, "_icon", StubSprite);
            SetField(entry, "_nameKey", "var_name");
            SetField(entry, "_descriptionKey", "var_desc");
            return entry;
        }

        /// <summary>
        /// Собирает полный валидный комплект конфигов кампании, экономики и внешности Хорни для тестов.
        /// </summary>
        public FullCampaignBundle BuildValidCampaignBundle()
        {
            var idCatalog = CreateAsset<IdCatalog>("TestIdCatalog");
            idCatalog.Configure(
                new[]
                {
                    MakeCategory("Guests", "g_orc"),
                    MakeCategory("Products", "prod_whip"),
                    MakeCategory("Orders", "ord_01"),
                    MakeCategory("GuestSkins", "orc_normal", "orc_vip"),
                    MakeCategory("Days", "day_01"),
                    MakeCategory("Biomes", "biome_01"),
                    MakeCategory("ScriptedVisits"),
                    MakeCategory("Ingredients", "ing_oil"),
                    MakeCategory("ProductVariants"),
                    MakeCategory("HorneySkins", "h_skin_1", "h_skin_2"),
                    MakeCategory("HorneyOutfits", "h_out_1", "h_out_2")
                },
                new[]
                {
                    MakeBinding(IdFieldKind.Guest, "Guests"),
                    MakeBinding(IdFieldKind.Product, "Products"),
                    MakeBinding(IdFieldKind.Order, "Orders"),
                    MakeBinding(IdFieldKind.GuestSkin, "GuestSkins"),
                    MakeBinding(IdFieldKind.Day, "Days"),
                    MakeBinding(IdFieldKind.Biome, "Biomes"),
                    MakeBinding(IdFieldKind.ScriptedVisit, "ScriptedVisits"),
                    MakeBinding(IdFieldKind.Ingredient, "Ingredients"),
                    MakeBinding(IdFieldKind.ProductVariant, "ProductVariants"),
                    MakeBinding(IdFieldKind.HorneySkin, "HorneySkins"),
                    MakeBinding(IdFieldKind.HorneyOutfit, "HorneyOutfits")
                });

            var ingredientCatalog = CreateAsset<IngredientCatalog>("TestIngredientCatalog");
            ingredientCatalog.Configure(new[]
            {
                new IngredientDefinition("ing_oil", 10, 0, IngredientAvailabilityMode.Always)
            });

            var economyConfig = CreateAsset<EconomyConfig>("TestEconomyConfig");
            economyConfig.Configure(
                new[] { new IngredientAmount("ing_oil", 5) },
                false,
                new CurrencyExchangeRate(10, 1),
                new CurrencyExchangeRate(1, 5),
                false);

            var product = CreateAsset<ProductAsset>("TestProduct");
            product.Configure("prod_whip", new[] { new RecipeIngredient("ing_oil", 1) });

            var order = CreateAsset<OrderAsset>("TestOrder");
            order.Configure(
                "ord_01",
                string.Empty,
                false,
                0,
                0,
                5,
                0,
                Array.Empty<string>(),
                new[] { new OrderHypothesis("hyp_1", DeductionOptionRole.Priority) },
                new[] { new OrderProductOption(product, DeductionOptionRole.Priority, 20, 5) },
                appearancePreferences: new[]
                {
                    new GuestAppearancePreference(string.Empty, "h_out_1", AppearancePreferenceKind.GreenFlag)
                });

            var guest = CreateAsset<GuestAsset>("TestGuest");
            guest.Configure(
                "g_orc",
                GuestClientType.Regular,
                new[] { order },
                new[] { "orc_normal", "orc_vip" },
                defaultLeaveTextKeys: new[] { "leave_01" },
                skinModifiers: new[]
                {
                    new GuestSkinModifierRule(
                        "orc_vip",
                        new[] { new ModifierEntry(ModifierTarget.CoinsReward, ModifierOperation.Percent, 50f) })
                },
                appearancePreferences: new[]
                {
                    new GuestAppearancePreference("h_skin_2", string.Empty, AppearancePreferenceKind.RedFlag)
                });

            var guestCatalog = CreateAsset<GuestCatalog>("TestGuestCatalog");
            guestCatalog.Configure(new[] { guest });

            var day = CreateAsset<ShopDayConfig>("TestDay");
            day.Configure("day_01", string.Empty, Array.Empty<FixedVisitSlot>(), 1, 1);

            var biome = CreateAsset<BiomeConfig>("TestBiome");
            biome.Configure("biome_01", new[] { "g_orc" }, new[] { day }, 30f);

            var campaign = CreateAsset<CampaignConfig>("TestCampaign");
            campaign.Configure(
                new[] { biome },
                "Refused",
                100,
                25,
                2f,
                Array.Empty<string>(),
                new[] { "fallback_leave" },
                defaultGreenFlagModifiers: new[]
                {
                    new ModifierEntry(ModifierTarget.CoinsReward, ModifierOperation.Percent, 20f)
                },
                defaultRedFlagModifiers: new[]
                {
                    new ModifierEntry(ModifierTarget.StartMood, ModifierOperation.Flat, -20f)
                },
                horneySkinVariableName: "HorneySkin",
                horneyOutfitVariableName: "HorneyOutfit",
                guestGreenFlagVariableName: "GuestGreenFlag",
                guestRedFlagVariableName: "GuestRedFlag");

            var appearanceCatalog = CreateAsset<HorneyAppearanceCatalog>("TestAppearanceCatalog");
            appearanceCatalog.Configure(
                "h_skin_1",
                string.Empty,
                new[]
                {
                    new HorneySkinDefinition(
                        "h_skin_1",
                        0,
                        0,
                        AppearanceAvailabilityMode.Always,
                        1,
                        1,
                        string.Empty,
                        new[] { new ModifierEntry(ModifierTarget.ServiceTime, ModifierOperation.Flat, 5f) },
                        new[]
                        {
                            new HorneyOutfitDefinition(
                                "h_out_1",
                                30,
                                0,
                                AppearanceAvailabilityMode.Always,
                                1,
                                1,
                                new[] { new ModifierEntry(ModifierTarget.CoinsReward, ModifierOperation.Flat, 10f) })
                        }),
                    new HorneySkinDefinition(
                        "h_skin_2",
                        50,
                        10,
                        AppearanceAvailabilityMode.FromBiomeDay,
                        1,
                        2,
                        "h_skin_1",
                        new[] { new ModifierEntry(ModifierTarget.LustReward, ModifierOperation.Percent, 25f) },
                        new[]
                        {
                            new HorneyOutfitDefinition(
                                "h_out_2",
                                0,
                                0,
                                AppearanceAvailabilityMode.StoryOnly)
                        })
                });

            var biomeLooks = CreateAsset<BiomeLookCatalog>("TestBiomeLooks");
            var biomeEntry = new BiomeLookEntry();
            SetField(biomeEntry, "_biomeId", "biome_01");
            SetField(biomeEntry, "_displayNameKey", "biome_01_name");
            SetField(biomeLooks, "_biomes", new List<BiomeLookEntry> { biomeEntry });

            var guestLooks = CreateAsset<GuestLookCatalog>("TestGuestLooks");
            var skinLook1 = new GuestSkinLook();
            SetField(skinLook1, "_skinId", "orc_normal");
            SetField(skinLook1, "_sprite", StubSprite);
            SetField(skinLook1, "_nameKey", "orc_1");
            var skinLook2 = new GuestSkinLook();
            SetField(skinLook2, "_skinId", "orc_vip");
            SetField(skinLook2, "_sprite", StubSprite);
            SetField(skinLook2, "_nameKey", "orc_2");
            var guestLookEntry = new GuestLookEntry();
            SetField(guestLookEntry, "_guestId", "g_orc");
            SetField(guestLookEntry, "_skins", new List<GuestSkinLook> { skinLook1, skinLook2 });
            SetField(guestLooks, "_guests", new List<GuestLookEntry> { guestLookEntry });

            var productLooks = CreateAsset<ProductLookCatalog>("TestProductLooks");
            ConfigureTooltipCatalog(productLooks, new[] { MakeProductLook("prod_whip") });

            var variantLooks = CreateAsset<ProductVariantLookCatalog>("TestVariantLooks");
            ConfigureTooltipCatalog(variantLooks, Array.Empty<ProductVariantLookEntry>());

            var ingredientLooks = CreateAsset<IngredientLookCatalog>("TestIngredientLooks");
            ConfigureTooltipCatalog(ingredientLooks, new[] { MakeIngredientLook("ing_oil") });

            var horneySkinLooks = CreateAsset<HorneySkinLookCatalog>("TestHorneySkinLooks");
            ConfigureTooltipCatalog(horneySkinLooks, new[]
            {
                MakeSkinLook("h_skin_1"),
                MakeSkinLook("h_skin_2")
            });

            var horneyOutfitLooks = CreateAsset<HorneyOutfitLookCatalog>("TestHorneyOutfitLooks");
            ConfigureTooltipCatalog(horneyOutfitLooks, new[]
            {
                MakeOutfitLook("h_out_1"),
                MakeOutfitLook("h_out_2")
            });

            var startingData = CreateAsset<PlayerStartingDataAsset>("TestStartingData");
            SetField(startingData, "_startingCoins", 100);
            SetField(startingData, "_startingLust", 20);

            return new FullCampaignBundle
            {
                IdCatalog = idCatalog,
                GuestCatalog = guestCatalog,
                Campaign = campaign,
                Biome = biome,
                Day = day,
                Guest = guest,
                Order = order,
                Product = product,
                IngredientCatalog = ingredientCatalog,
                EconomyConfig = economyConfig,
                AppearanceCatalog = appearanceCatalog,
                BiomeLooks = biomeLooks,
                GuestLooks = guestLooks,
                ProductLooks = productLooks,
                VariantLooks = variantLooks,
                IngredientLooks = ingredientLooks,
                HorneySkinLooks = horneySkinLooks,
                HorneyOutfitLooks = horneyOutfitLooks,
                StartingData = startingData
            };
        }

        /// <summary>
        /// Создаёт категорию ключей для тестового каталога идентификаторов.
        /// </summary>
        public static IdCategory MakeCategory(string name, params string[] ids)
        {
            var category = new IdCategory();
            SetField(category, "_name", name);
            SetField(category, "_ids", new List<string>(ids));
            return category;
        }

        /// <summary>
        /// Создаёт привязку вида поля к категориям для тестового каталога идентификаторов.
        /// </summary>
        public static IdFieldBinding MakeBinding(IdFieldKind field, params string[] categories)
        {
            var binding = new IdFieldBinding();
            SetField(binding, "_field", field);
            SetField(binding, "_categories", new List<string>(categories));
            return binding;
        }

        /// <summary>
        /// Устанавливает приватное поле экземпляра через рефлексию (для тестовых данных без изменения боевого API).
        /// </summary>
        public static void SetField(object target, string fieldName, object value)
        {
            const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

            for (var type = target.GetType(); type != null; type = type.BaseType)
            {
                var field = type.GetField(fieldName, Flags | BindingFlags.DeclaredOnly);

                if (field != null)
                {
                    field.SetValue(target, value);
                    return;
                }
            }

            throw new MissingFieldException(target.GetType().FullName, fieldName);
        }

        /// <summary>
        /// Уничтожает все созданные тестовые объекты Unity.
        /// </summary>
        public void Dispose()
        {
            for (var index = _created.Count - 1; index >= 0; index--)
            {
                if (_created[index] != null)
                    UnityEngine.Object.DestroyImmediate(_created[index]);
            }

            _created.Clear();
        }
    }

    /// <summary>
    /// Набор связанных тестовых ассетов кампании, экономики и внешности Хорни.
    /// </summary>
    internal sealed class FullCampaignBundle
    {
        /// <summary>
        /// Тестовый каталог идентификаторов.
        /// </summary>
        public IdCatalog IdCatalog;

        /// <summary>
        /// Тестовый каталог гостей.
        /// </summary>
        public GuestCatalog GuestCatalog;

        /// <summary>
        /// Тестовый конфиг кампании.
        /// </summary>
        public CampaignConfig Campaign;

        /// <summary>
        /// Тестовый конфиг биома.
        /// </summary>
        public BiomeConfig Biome;

        /// <summary>
        /// Тестовый конфиг дня.
        /// </summary>
        public ShopDayConfig Day;

        /// <summary>
        /// Тестовый ассет гостя.
        /// </summary>
        public GuestAsset Guest;

        /// <summary>
        /// Тестовый ассет заказа.
        /// </summary>
        public OrderAsset Order;

        /// <summary>
        /// Тестовый ассет товара.
        /// </summary>
        public ProductAsset Product;

        /// <summary>
        /// Тестовый каталог ингредиентов.
        /// </summary>
        public IngredientCatalog IngredientCatalog;

        /// <summary>
        /// Тестовый конфиг экономики.
        /// </summary>
        public EconomyConfig EconomyConfig;

        /// <summary>
        /// Тестовый каталог внешности Хорни.
        /// </summary>
        public HorneyAppearanceCatalog AppearanceCatalog;

        /// <summary>
        /// Тестовый каталог вида биомов.
        /// </summary>
        public BiomeLookCatalog BiomeLooks;

        /// <summary>
        /// Тестовый каталог вида гостей.
        /// </summary>
        public GuestLookCatalog GuestLooks;

        /// <summary>
        /// Тестовый каталог вида товаров.
        /// </summary>
        public ProductLookCatalog ProductLooks;

        /// <summary>
        /// Тестовый каталог вида вариантов товаров.
        /// </summary>
        public ProductVariantLookCatalog VariantLooks;

        /// <summary>
        /// Тестовый каталог вида ингредиентов.
        /// </summary>
        public IngredientLookCatalog IngredientLooks;

        /// <summary>
        /// Тестовый каталог вида скинов Хорни.
        /// </summary>
        public HorneySkinLookCatalog HorneySkinLooks;

        /// <summary>
        /// Тестовый каталог вида аутфитов Хорни.
        /// </summary>
        public HorneyOutfitLookCatalog HorneyOutfitLooks;

        /// <summary>
        /// Тестовые стартовые данные игрока.
        /// </summary>
        public PlayerStartingDataAsset StartingData;
    }
}
