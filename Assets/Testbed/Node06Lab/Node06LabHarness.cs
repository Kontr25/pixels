using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Game.Appearance;
using Game.Economy;
using Game.Entry;
using Game.Host;
using Game.Ids;
using Game.Modifiers;
using Game.Player;
using Game.Shop;
using Game.ShopView;
using StarterKit.Tooltips;
using StarterKit.UI;
using TMPro;
using UnityEngine;

namespace Game.Testbed.Node06Lab
{
    /// <summary>
    /// Временный интерактивный стенд Узла 06 для ручной проверки в Play Mode:
    /// несколько скинов и аутфитов Хорни (стартовый, платный, FromBiomeDay, бесплатный 0/0, сюжетный),
    /// покупка без автонадевания, память последнего аутфита, отображение Хорни, особый скин NPC,
    /// грин- и ред-флаги, проброс 4 переменных в имитацию Naninovel и откат контрольной точки.
    /// </summary>
    public sealed class Node06LabHarness : MonoBehaviour
    {
        /// <summary>
        /// Экран рабочего дня магазина на сцене стенда.
        /// </summary>
        [SerializeField] private ShopDayView _shopDayView;

        /// <summary>
        /// Префаб стандартной подсказки для каталогов вида стенда.
        /// </summary>
        [SerializeField] private StandardTooltipView _tooltipPrefab;

        /// <summary>
        /// Хост подсказок сцены стенда.
        /// </summary>
        [SerializeField] private TooltipHost _tooltipHost;

        /// <summary>
        /// Кнопка начисления тестовых валют (+200 монет, +50 похоти).
        /// </summary>
        [SerializeField] private StateButton _addCurrencyButton;

        /// <summary>
        /// Кнопка сюжетного открытия скина 3 и сюжетного аутфита к покупке.
        /// </summary>
        [SerializeField] private StateButton _storyUnlockButton;

        /// <summary>
        /// Кнопка программной выдачи аутфита с автооткрытием родительского скина (GrantOutfit).
        /// </summary>
        [SerializeField] private StateButton _grantOutfitButton;

        /// <summary>
        /// Кнопка сохранения контрольной точки стенда.
        /// </summary>
        [SerializeField] private StateButton _saveCheckpointButton;

        /// <summary>
        /// Кнопка отката к сохранённой контрольной точке стенда.
        /// </summary>
        [SerializeField] private StateButton _rollbackCheckpointButton;

        /// <summary>
        /// Текстовое поле живого статуса стенда (гардероб, валюты, 4 переменные Naninovel, подсказки проверки).
        /// </summary>
        [SerializeField] private TMP_Text _statusText;

        /// <summary>
        /// Временные созданные в памяти ассеты для освобождения при уничтожении.
        /// </summary>
        private readonly List<UnityEngine.Object> _runtimeAssets = new List<UnityEngine.Object>();

        /// <summary>
        /// Хозяин игры стенда.
        /// </summary>
        private GameHost _host;

        /// <summary>
        /// Имитация проигрывателя сцен стенда.
        /// </summary>
        private LabScenePlayer _scenePlayer;

        /// <summary>
        /// Контроллер рабочего дня стенда.
        /// </summary>
        private ShopDayController _dayController;

        /// <summary>
        /// Последнее сообщение о выполненной кнопке стенда.
        /// </summary>
        private string _lastAction = "Стенд запущен: откройте Гардероб в пустом магазине.";

        /// <summary>
        /// Собирает временные конфиги, подключает контроллеры и запускает рабочий день стенда.
        /// </summary>
        private void Start()
        {
            if (_shopDayView == null)
            {
                Debug.LogError("Node06LabHarness: не назначен ShopDayView.");
                return;
            }

            var startingData = CreateAsset<PlayerStartingDataAsset>("LabStartingData");
            SetField(startingData, "_startingCoins", 120);
            SetField(startingData, "_startingLust", 25);

            var idCatalog = BuildIdCatalog();
            var ingredientCatalog = BuildIngredientCatalog();
            var economyConfig = BuildEconomyConfig();
            var appearanceCatalog = BuildAppearanceCatalog();
            BuildCampaignAndGuests(out var guestCatalog, out var campaign);

            var biomeLooks = BuildBiomeLooks();
            var guestLooks = BuildGuestLooks();
            var productLooks = BuildProductLooks();
            var variantLooks = BuildVariantLooks();
            var ingredientLooks = BuildIngredientLooks();
            var horneySkinLooks = BuildHorneySkinLooks();
            var horneyOutfitLooks = BuildHorneyOutfitLooks();

            RegisterTooltips(productLooks, variantLooks, ingredientLooks, horneySkinLooks, horneyOutfitLooks);

            _scenePlayer = new LabScenePlayer(RefreshStatus);
            _host = new GameHost(_scenePlayer, startingData, new LabMemoryStorage());
            _host.AttachSection(new ShopNoRepeatSection());
            _host.AttachSection(new ProgressionSection());
            _host.AttachSection(new InventorySection(economyConfig.CreateStartingSnapshot()));
            _host.AttachSection(new WardrobeSection(appearanceCatalog.CreateStartingSnapshot()));

            _dayController = new ShopDayController(
                _host,
                idCatalog,
                guestCatalog,
                campaign,
                ingredientCatalog,
                economyConfig,
                appearanceCatalog,
                biomeLooks,
                guestLooks,
                productLooks,
                variantLooks,
                ingredientLooks,
                horneySkinLooks,
                horneyOutfitLooks,
                _ => Completed(_shopDayView),
                () => CompletedVoid(),
                view => new StubCraftMode(view, economyConfig, new System.Random(6)),
                new System.Random(6));

            _host.CurrenciesChanged += OnCurrenciesChanged;
            _dayController.Wardrobe.WardrobeStateChanged += RefreshStatus;
            WireButtons();
            StartAfterAutosaveCheckAsync();
        }

        /// <summary>
        /// Дожидается начальной проверки автосохранения и запускает новую игру на стенде.
        /// </summary>
        private async void StartAfterAutosaveCheckAsync()
        {
            while (_host != null && _host.IsCheckingAutosave)
                await Awaitable.NextFrameAsync();

            if (_host == null)
                return;

            _host.StartNewGame();
            RefreshStatus();
        }

        /// <summary>
        /// Подписывает кнопки управления стендом.
        /// </summary>
        private void WireButtons()
        {
            if (_addCurrencyButton != null)
                _addCurrencyButton.Clicked += OnAddCurrencyClicked;

            if (_storyUnlockButton != null)
                _storyUnlockButton.Clicked += OnStoryUnlockClicked;

            if (_grantOutfitButton != null)
                _grantOutfitButton.Clicked += OnGrantOutfitClicked;

            if (_saveCheckpointButton != null)
                _saveCheckpointButton.Clicked += OnSaveCheckpointClicked;

            if (_rollbackCheckpointButton != null)
                _rollbackCheckpointButton.Clicked += OnRollbackCheckpointClicked;
        }

        /// <summary>
        /// Освобождает контроллеры, подписки и временные ассеты стенда.
        /// </summary>
        private void OnDestroy()
        {
            if (_addCurrencyButton != null)
                _addCurrencyButton.Clicked -= OnAddCurrencyClicked;

            if (_storyUnlockButton != null)
                _storyUnlockButton.Clicked -= OnStoryUnlockClicked;

            if (_grantOutfitButton != null)
                _grantOutfitButton.Clicked -= OnGrantOutfitClicked;

            if (_saveCheckpointButton != null)
                _saveCheckpointButton.Clicked -= OnSaveCheckpointClicked;

            if (_rollbackCheckpointButton != null)
                _rollbackCheckpointButton.Clicked -= OnRollbackCheckpointClicked;

            if (_host != null)
                _host.CurrenciesChanged -= OnCurrenciesChanged;

            if (_dayController != null)
            {
                if (_dayController.Wardrobe != null)
                    _dayController.Wardrobe.WardrobeStateChanged -= RefreshStatus;

                _dayController.Dispose();
            }

            for (var index = _runtimeAssets.Count - 1; index >= 0; index--)
            {
                if (_runtimeAssets[index] != null)
                    Destroy(_runtimeAssets[index]);
            }

            _runtimeAssets.Clear();
        }

        /// <summary>
        /// Начисляет тестовые валюты игроку.
        /// </summary>
        private void OnAddCurrencyClicked(StateButton button)
        {
            _host.ApplyCurrenciesDelta(200, 50);
            _lastAction = "Начислено +200 монет и +50 похоти.";
            RefreshStatus();
        }

        /// <summary>
        /// Сюжетно открывает к покупке 3-й скин и сюжетный аутфит.
        /// </summary>
        private void OnStoryUnlockClicked(StateButton button)
        {
            var s = _dayController.Wardrobe.UnlockSkinForPurchase("lab_hskin_3");
            var o = _dayController.Wardrobe.UnlockOutfitForPurchase("lab_hout_story");
            _lastAction = $"StoryUnlock: skin3={s}, outfitStory={o}.";
            RefreshStatus();
        }

        /// <summary>
        /// Программно выдаёт аутфит 3-го скина (с автооткрытием родительского скина без автонадевания).
        /// </summary>
        private void OnGrantOutfitClicked(StateButton button)
        {
            var granted = _dayController.Wardrobe.GrantOutfit("lab_hout_story");
            _lastAction = $"GrantOutfit(lab_hout_story)={granted}.";
            RefreshStatus();
        }

        /// <summary>
        /// Сохраняет именованную контрольную точку стенда.
        /// </summary>
        private async void OnSaveCheckpointClicked(StateButton button)
        {
            var ok = await _host.SaveCheckpointAsync("lab_node06");
            _lastAction = $"SaveCheckpoint('lab_node06')={ok}.";
            RefreshStatus();
        }

        /// <summary>
        /// Откатывает состояние стенда к контрольной точке.
        /// </summary>
        private async void OnRollbackCheckpointClicked(StateButton button)
        {
            var ok = await _host.RollbackToCheckpointAsync("lab_node06");
            _lastAction = $"RollbackCheckpoint('lab_node06')={ok}.";
            RefreshStatus();
        }

        /// <summary>
        /// Обновляет статус при изменении валют.
        /// </summary>
        private void OnCurrenciesChanged(int coins, int lust)
        {
            RefreshStatus();
        }

        /// <summary>
        /// Обновляет диагностический текст на экране стенда.
        /// </summary>
        private void RefreshStatus()
        {
            if (_statusText == null || _host == null || _dayController == null)
                return;

            var sb = new StringBuilder();
            sb.AppendLine("<b>Стенд Узла 06 — Внешность Хорни и предпочтения NPC</b>");
            sb.AppendLine($"Валюты: {_host.Coins} монет / {_host.Lust} похоти");
            sb.AppendLine($"Надето: Skin='{_dayController.Wardrobe.EquippedSkinId}', Outfit='{_dayController.Wardrobe.EquippedOutfitId}'");

            var ownedSkins = _host.ReadSection<WardrobeSection, string>(s => string.Join(", ", s.OwnedSkinIds));
            var ownedOutfits = _host.ReadSection<WardrobeSection, string>(s => string.Join(", ", s.OwnedOutfitIds));
            sb.AppendLine($"Открыто скинов: [{ownedSkins}] | аутфитов: [{ownedOutfits}]");
            sb.AppendLine(
                $"Naninovel: HorneySkin='{ReadVar("HorneySkin")}', HorneyOutfit='{ReadVar("HorneyOutfit")}', "
                + $"Green='{ReadVar("GuestGreenFlag")}', Red='{ReadVar("GuestRedFlag")}'");
            sb.AppendLine("Подсказка: скин 2 (lab_hskin_2) = GreenFlag (+25% монет); аутфит lab_hout_bold = RedFlag (-25 Mood); VIP-скин орка = +50% монет.");
            sb.AppendLine($"Последнее действие: {_lastAction}");
            _statusText.text = sb.ToString();
        }

        /// <summary>
        /// Читает строковое значение переменной из имитации проигрывателя сцен.
        /// </summary>
        private string ReadVar(string name)
        {
            return _scenePlayer != null && _scenePlayer.TryReadVariable(name, out var v) ? v.Value : "-";
        }

        /// <summary>
        /// Создаёт тестовый справочник ключей стенда.
        /// </summary>
        private IdCatalog BuildIdCatalog()
        {
            var idCatalog = CreateAsset<IdCatalog>("LabIdCatalog");
            idCatalog.Configure(
                new[]
                {
                    MakeCategory("Guests", "lab_orc"),
                    MakeCategory("Products", "lab_whip"),
                    MakeCategory("Orders", "lab_ord_1"),
                    MakeCategory("GuestSkins", "lab_orc_regular", "lab_orc_vip"),
                    MakeCategory("Days", "lab_day_1"),
                    MakeCategory("Biomes", "lab_biome_1"),
                    MakeCategory("ScriptedVisits"),
                    MakeCategory("Ingredients", "lab_herb"),
                    MakeCategory("ProductVariants"),
                    MakeCategory("HorneySkins", "lab_hskin_1", "lab_hskin_2", "lab_hskin_3"),
                    MakeCategory("HorneyOutfits", "lab_hout_free", "lab_hout_bold", "lab_hout_story")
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
            return idCatalog;
        }

        /// <summary>
        /// Создаёт тестовый каталог ингредиентов стенда.
        /// </summary>
        private IngredientCatalog BuildIngredientCatalog()
        {
            var catalog = CreateAsset<IngredientCatalog>("LabIngredientCatalog");
            catalog.Configure(new[]
            {
                new IngredientDefinition("lab_herb", 10, 0, IngredientAvailabilityMode.Always)
            });
            return catalog;
        }

        /// <summary>
        /// Создаёт тестовый конфиг экономики стенда.
        /// </summary>
        private EconomyConfig BuildEconomyConfig()
        {
            var config = CreateAsset<EconomyConfig>("LabEconomyConfig");
            config.Configure(
                new[] { new IngredientAmount("lab_herb", 10) },
                false,
                new CurrencyExchangeRate(10, 1),
                new CurrencyExchangeRate(1, 5),
                false);
            return config;
        }

        /// <summary>
        /// Создаёт каталог внешности Хорни с 3 скинами и 3 аутфитами (стартовый, бесплатный 0/0, платный, сюжетный).
        /// </summary>
        private HorneyAppearanceCatalog BuildAppearanceCatalog()
        {
            var catalog = CreateAsset<HorneyAppearanceCatalog>("LabAppearanceCatalog");
            catalog.Configure(
                "lab_hskin_1",
                string.Empty,
                new[]
                {
                    new HorneySkinDefinition(
                        "lab_hskin_1",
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
                                "lab_hout_free",
                                0,
                                0,
                                AppearanceAvailabilityMode.Always,
                                1,
                                1,
                                new[] { new ModifierEntry(ModifierTarget.CoinsReward, ModifierOperation.Flat, 5f) }),
                            new HorneyOutfitDefinition(
                                "lab_hout_bold",
                                40,
                                5,
                                AppearanceAvailabilityMode.Always,
                                1,
                                1,
                                new[] { new ModifierEntry(ModifierTarget.LustReward, ModifierOperation.Percent, 50f) })
                        }),
                    new HorneySkinDefinition(
                        "lab_hskin_2",
                        60,
                        10,
                        AppearanceAvailabilityMode.Always,
                        1,
                        1,
                        "lab_hskin_1",
                        new[] { new ModifierEntry(ModifierTarget.CoinsReward, ModifierOperation.Percent, 20f) }),
                    new HorneySkinDefinition(
                        "lab_hskin_3",
                        100,
                        20,
                        AppearanceAvailabilityMode.StoryOnly,
                        1,
                        1,
                        "lab_hskin_2",
                        new[] { new ModifierEntry(ModifierTarget.FreeIngredientChance, ModifierOperation.Flat, 25f) },
                        new[]
                        {
                            new HorneyOutfitDefinition(
                                "lab_hout_story",
                                50,
                                0,
                                AppearanceAvailabilityMode.StoryOnly,
                                1,
                                1,
                                new[] { new ModifierEntry(ModifierTarget.CoinsReward, ModifierOperation.Percent, 35f) })
                        })
                });
            return catalog;
        }

        /// <summary>
        /// Собирает тестовую кампанию с особым скином NPC, грин-/ред-флагами и 4 переменными Naninovel.
        /// </summary>
        private void BuildCampaignAndGuests(out GuestCatalog guestCatalog, out CampaignConfig campaign)
        {
            var product = CreateAsset<ProductAsset>("LabProduct");
            product.Configure("lab_whip", new[] { new RecipeIngredient("lab_herb", 1) });

            var order = CreateAsset<OrderAsset>("LabOrder");
            order.Configure(
                "lab_ord_1",
                string.Empty,
                true,
                0,
                0,
                5,
                0,
                Array.Empty<string>(),
                new[]
                {
                    new OrderHypothesis("Гипотеза (верная)", DeductionOptionRole.Priority),
                    new OrderHypothesis("Гипотеза (ошибка)", DeductionOptionRole.Wrong)
                },
                new[] { new OrderProductOption(product, DeductionOptionRole.Priority, 40, 10) },
                appearancePreferences: new[]
                {
                    new GuestAppearancePreference(
                        string.Empty,
                        "lab_hout_bold",
                        AppearancePreferenceKind.RedFlag,
                        new[] { new ModifierEntry(ModifierTarget.StartMood, ModifierOperation.Flat, -25f) })
                });

            var guest = CreateAsset<GuestAsset>("LabGuest");
            guest.Configure(
                "lab_orc",
                GuestClientType.Regular,
                new[] { order },
                new[] { "lab_orc_regular", "lab_orc_vip" },
                defaultLeaveTextKeys: new[] { "Гость ушёл недовольным." },
                skinModifiers: new[]
                {
                    new GuestSkinModifierRule(
                        "lab_orc_vip",
                        new[] { new ModifierEntry(ModifierTarget.CoinsReward, ModifierOperation.Percent, 50f) })
                },
                appearancePreferences: new[]
                {
                    new GuestAppearancePreference("lab_hskin_2", string.Empty, AppearancePreferenceKind.GreenFlag)
                });

            guestCatalog = CreateAsset<GuestCatalog>("LabGuestCatalog");
            guestCatalog.Configure(new[] { guest });

            var day = CreateAsset<ShopDayConfig>("LabDay");
            day.Configure("lab_day_1", string.Empty, Array.Empty<FixedVisitSlot>(), 4, 4);

            var biome = CreateAsset<BiomeConfig>("LabBiome");
            biome.Configure("lab_biome_1", new[] { "lab_orc" }, new[] { day }, 45f);

            campaign = CreateAsset<CampaignConfig>("LabCampaign");
            campaign.Configure(
                new[] { biome },
                "Refused",
                100,
                25,
                2f,
                Array.Empty<string>(),
                new[] { "Гость ушёл." },
                defaultGreenFlagModifiers: new[]
                {
                    new ModifierEntry(ModifierTarget.CoinsReward, ModifierOperation.Percent, 25f),
                    new ModifierEntry(ModifierTarget.ServiceTime, ModifierOperation.Flat, 10f)
                },
                defaultRedFlagModifiers: new[]
                {
                    new ModifierEntry(ModifierTarget.StartMood, ModifierOperation.Flat, -15f)
                },
                horneySkinVariableName: "HorneySkin",
                horneyOutfitVariableName: "HorneyOutfit",
                guestGreenFlagVariableName: "GuestGreenFlag",
                guestRedFlagVariableName: "GuestRedFlag");
        }

        /// <summary>
        /// Создаёт каталог вида биомов стенда.
        /// </summary>
        private BiomeLookCatalog BuildBiomeLooks()
        {
            var catalog = CreateAsset<BiomeLookCatalog>("LabBiomeLooks");
            var entry = new BiomeLookEntry();
            SetField(entry, "_biomeId", "lab_biome_1");
            SetField(entry, "_displayNameKey", "Стенд Узла 06");
            SetField(catalog, "_biomes", new List<BiomeLookEntry> { entry });
            return catalog;
        }

        /// <summary>
        /// Создаёт каталог вида гостей стенда с двумя цветными спрайтами (обычный и VIP-скин).
        /// </summary>
        private GuestLookCatalog BuildGuestLooks()
        {
            var catalog = CreateAsset<GuestLookCatalog>("LabGuestLooks");
            var reg = new GuestSkinLook();
            SetField(reg, "_skinId", "lab_orc_regular");
            SetField(reg, "_sprite", CreateSolidSprite(new Color(0.45f, 0.72f, 0.45f)));
            SetField(reg, "_nameKey", "Орк (обычный)");

            var vip = new GuestSkinLook();
            SetField(vip, "_skinId", "lab_orc_vip");
            SetField(vip, "_sprite", CreateSolidSprite(new Color(0.95f, 0.78f, 0.2f)));
            SetField(vip, "_nameKey", "Орк VIP (+50% монет)");

            var entry = new GuestLookEntry();
            SetField(entry, "_guestId", "lab_orc");
            SetField(entry, "_skins", new List<GuestSkinLook> { reg, vip });
            SetField(catalog, "_guests", new List<GuestLookEntry> { entry });
            return catalog;
        }

        /// <summary>
        /// Создаёт каталог вида товаров стенда.
        /// </summary>
        private ProductLookCatalog BuildProductLooks()
        {
            var catalog = CreateAsset<ProductLookCatalog>("LabProductLooks");
            var entry = new ProductLookEntry();
            SetField(entry, "_id", "lab_whip");
            SetField(entry, "_icon", CreateSolidSprite(new Color(0.7f, 0.3f, 0.3f)));
            SetField(entry, "_nameKey", "Плётка");
            SetField(entry, "_descriptionKey", "Тестовый товар стенда.");
            ConfigureTooltipCatalog(catalog, new[] { entry });
            return catalog;
        }

        /// <summary>
        /// Создаёт пустой каталог вида вариантов товаров стенда.
        /// </summary>
        private ProductVariantLookCatalog BuildVariantLooks()
        {
            var catalog = CreateAsset<ProductVariantLookCatalog>("LabVariantLooks");
            ConfigureTooltipCatalog(catalog, Array.Empty<ProductVariantLookEntry>());
            return catalog;
        }

        /// <summary>
        /// Создаёт каталог вида ингредиентов стенда.
        /// </summary>
        private IngredientLookCatalog BuildIngredientLooks()
        {
            var catalog = CreateAsset<IngredientLookCatalog>("LabIngredientLooks");
            var entry = new IngredientLookEntry();
            SetField(entry, "_id", "lab_herb");
            SetField(entry, "_icon", CreateSolidSprite(new Color(0.3f, 0.8f, 0.4f)));
            SetField(entry, "_nameKey", "Трава");
            SetField(entry, "_descriptionKey", "Тестовый ингредиент.");
            ConfigureTooltipCatalog(catalog, new[] { entry });
            return catalog;
        }

        /// <summary>
        /// Создаёт каталог вида скинов Хорни с различными цветами для наглядного переключения.
        /// </summary>
        private HorneySkinLookCatalog BuildHorneySkinLooks()
        {
            var catalog = CreateAsset<HorneySkinLookCatalog>("LabHorneySkinLooks");
            ConfigureTooltipCatalog(catalog, new[]
            {
                MakeSkinLook("lab_hskin_1", new Color(0.88f, 0.52f, 0.62f), "Хорни Ур.1 (Старт)", "Базовый скин (+5с к таймеру)."),
                MakeSkinLook("lab_hskin_2", new Color(0.82f, 0.28f, 0.56f), "Хорни Ур.2 (Грин-флаг)", "Скин 2 (+20% монет, нравится орку)."),
                MakeSkinLook("lab_hskin_3", new Color(0.55f, 0.18f, 0.72f), "Хорни Ур.3 (Сюжет)", "Сюжетный скин (25% экономия ингредиента).")
            });
            return catalog;
        }

        /// <summary>
        /// Создаёт каталог вида аутфитов Хорни с различными цветами для наглядного переключения.
        /// </summary>
        private HorneyOutfitLookCatalog BuildHorneyOutfitLooks()
        {
            var catalog = CreateAsset<HorneyOutfitLookCatalog>("LabHorneyOutfitLooks");
            ConfigureTooltipCatalog(catalog, new[]
            {
                MakeOutfitLook("lab_hout_free", new Color(0.95f, 0.75f, 0.85f), "Домашний наряд (0/0)", "Бесплатный наряд (+5 монет)."),
                MakeOutfitLook("lab_hout_bold", new Color(0.92f, 0.15f, 0.25f), "Дерзкий наряд (Ред-флаг)", "+50% похоти, но ред-флаг заказа (-25 Mood)."),
                MakeOutfitLook("lab_hout_story", new Color(0.35f, 0.82f, 0.92f), "Сюжетный наряд", "Особый наряд 3-го скина (+35% монет).")
            });
            return catalog;
        }

        /// <summary>
        /// Регистрирует каталоги подсказок стенда в <see cref="TooltipHost"/>, если хост назначен на сцене.
        /// </summary>
        private void RegisterTooltips(
            ProductLookCatalog productLooks,
            ProductVariantLookCatalog variantLooks,
            IngredientLookCatalog ingredientLooks,
            HorneySkinLookCatalog horneySkinLooks,
            HorneyOutfitLookCatalog horneyOutfitLooks)
        {
            if (_tooltipHost == null)
                return;

            var config = CreateAsset<TooltipConfig>("LabTooltipConfig");
            SetField(config, "_catalogs", new TooltipCatalog[]
            {
                productLooks,
                variantLooks,
                ingredientLooks,
                horneySkinLooks,
                horneyOutfitLooks
            });
            _tooltipHost.enabled = false;
            SetField(_tooltipHost, "_config", config);
            _tooltipHost.enabled = true;
        }

        /// <summary>
        /// Создаёт запись внешнего вида скина Хорни с однотонным тестовым спрайтом.
        /// </summary>
        private HorneySkinLookEntry MakeSkinLook(string id, Color color, string nameKey, string descKey)
        {
            var entry = new HorneySkinLookEntry();
            SetField(entry, "_id", id);
            SetField(entry, "_shopSprite", CreateSolidSprite(color));
            SetField(entry, "_nameKey", nameKey);
            SetField(entry, "_descriptionKey", descKey);
            return entry;
        }

        /// <summary>
        /// Создаёт запись внешнего вида аутфита Хорни с однотонным тестовым спрайтом.
        /// </summary>
        private HorneyOutfitLookEntry MakeOutfitLook(string id, Color color, string nameKey, string descKey)
        {
            var entry = new HorneyOutfitLookEntry();
            SetField(entry, "_id", id);
            SetField(entry, "_shopSprite", CreateSolidSprite(color));
            SetField(entry, "_nameKey", nameKey);
            SetField(entry, "_descriptionKey", descKey);
            return entry;
        }

        /// <summary>
        /// Создаёт временный цветной спрайт в памяти.
        /// </summary>
        private Sprite CreateSolidSprite(Color color)
        {
            var texture = new Texture2D(32, 32);
            var pixels = new Color[32 * 32];

            for (var index = 0; index < pixels.Length; index++)
                pixels[index] = color;

            texture.SetPixels(pixels);
            texture.Apply();
            _runtimeAssets.Add(texture);
            var sprite = Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f));
            _runtimeAssets.Add(sprite);
            return sprite;
        }

        /// <summary>
        /// Настраивает префаб и записи каталога подсказок стенда.
        /// </summary>
        private void ConfigureTooltipCatalog<TEntry>(
            TooltipCatalog<TEntry, StandardTooltipData> catalog,
            TEntry[] entries)
            where TEntry : TooltipEntry
        {
            SetField(catalog, "_windowPrefab", _tooltipPrefab);
            SetField(catalog, "_entries", entries);
        }

        /// <summary>
        /// Создаёт временный ScriptableObject и регистрирует его для очистки.
        /// </summary>
        private T CreateAsset<T>(string assetName) where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            asset.name = assetName;
            _runtimeAssets.Add(asset);
            return asset;
        }

        /// <summary>
        /// Создаёт категорию ключей для тестового каталога идентификаторов.
        /// </summary>
        private static IdCategory MakeCategory(string categoryName, params string[] ids)
        {
            var category = new IdCategory();
            SetField(category, "_name", categoryName);
            SetField(category, "_ids", new List<string>(ids));
            return category;
        }

        /// <summary>
        /// Создаёт привязку вида поля для тестового каталога идентификаторов.
        /// </summary>
        private static IdFieldBinding MakeBinding(IdFieldKind field, params string[] categories)
        {
            var binding = new IdFieldBinding();
            SetField(binding, "_field", field);
            SetField(binding, "_categories", new List<string>(categories));
            return binding;
        }

        /// <summary>
        /// Устанавливает приватное поле тестового объекта через рефлексию.
        /// </summary>
        private static void SetField(object target, string fieldName, object value)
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
        }

        /// <summary>
        /// Создаёт мгновенно завершённый Awaitable со значением.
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

        /// <summary>
        /// Имитация проигрывателя сцен стенда с отображением записываемых переменных.
        /// </summary>
        private sealed class LabScenePlayer : IScenePlayer
        {
            /// <summary>
            /// Словарь переменных сценария.
            /// </summary>
            private readonly Dictionary<string, SceneVariable> _vars =
                new Dictionary<string, SceneVariable>(StringComparer.Ordinal);

            /// <summary>
            /// Коллбэк обновления текста статуса при записи переменной.
            /// </summary>
            private readonly Action _onChanged;

            /// <summary>
            /// Создаёт имитацию проигрывателя сцен стенда.
            /// </summary>
            public LabScenePlayer(Action onChanged)
            {
                _onChanged = onChanged;
            }

            /// <summary>
            /// Мгновенно завершает сцену с успехом.
            /// </summary>
            public Awaitable<bool> Play(string scene) => Completed(true);

            /// <summary>
            /// Останавливает сцену.
            /// </summary>
            public void Stop()
            {
            }

            /// <summary>
            /// Прерывает сцену без сброса переменных.
            /// </summary>
            public Awaitable StopAndHideAsync() => CompletedVoid();

            /// <summary>
            /// Управляет паузой.
            /// </summary>
            public void Hold(bool paused)
            {
            }

            /// <summary>
            /// Очищает переменные сценария.
            /// </summary>
            public Awaitable Reset()
            {
                _vars.Clear();
                _onChanged?.Invoke();
                return CompletedVoid();
            }

            /// <summary>
            /// Возвращает все текущие переменные.
            /// </summary>
            public IReadOnlyList<SceneVariable> TakeVariables() => new List<SceneVariable>(_vars.Values);

            /// <summary>
            /// Восстанавливает переменные после сброса.
            /// </summary>
            public void RestoreVariables(IReadOnlyList<SceneVariable> variables)
            {
                _vars.Clear();

                if (variables != null)
                {
                    for (var index = 0; index < variables.Count; index++)
                    {
                        var v = variables[index];

                        if (!string.IsNullOrEmpty(v.Name))
                            _vars[v.Name] = v;
                    }
                }

                _onChanged?.Invoke();
            }

            /// <summary>
            /// Читает переменную по имени.
            /// </summary>
            public bool TryReadVariable(string name, out SceneVariable variable)
            {
                if (string.IsNullOrEmpty(name))
                {
                    variable = default;
                    return false;
                }

                return _vars.TryGetValue(name, out variable);
            }

            /// <summary>
            /// Записывает переменную и уведомляет стенд.
            /// </summary>
            public void WriteVariable(SceneVariable variable)
            {
                if (string.IsNullOrEmpty(variable.Name))
                    return;

                _vars[variable.Name] = variable;
                _onChanged?.Invoke();
            }
        }

        /// <summary>
        /// Хранилище сохранений стенда в памяти (поддерживает автосохранения и контрольные точки).
        /// </summary>
        private sealed class LabMemoryStorage : IPlayerStateStorage
        {
            /// <summary>
            /// Сохранённое автосохранение в JSON.
            /// </summary>
            private string _autosave;

            /// <summary>
            /// Сохранённая точка начала финального дня в JSON.
            /// </summary>
            private string _finalDay;

            /// <summary>
            /// Сохранённые контрольные точки по ключам.
            /// </summary>
            private readonly Dictionary<string, string> _checkpoints =
                new Dictionary<string, string>(StringComparer.Ordinal);

            /// <summary>
            /// Проверяет наличие автосохранения.
            /// </summary>
            public Awaitable<bool> HasAutosaveAsync() => Completed(!string.IsNullOrWhiteSpace(_autosave));

            /// <summary>
            /// Читает автосохранение.
            /// </summary>
            public Awaitable<PlayerStateRead> ReadAutosaveAsync() => Completed(Parse(_autosave));

            /// <summary>
            /// Записывает автосохранение.
            /// </summary>
            public Awaitable<bool> WriteAutosaveAsync(PlayerStateSnapshot snapshot)
            {
                _autosave = JsonUtility.ToJson(snapshot);
                return Completed(true);
            }

            /// <summary>
            /// Читает точку начала финального дня.
            /// </summary>
            public Awaitable<PlayerStateRead> ReadFinalDayStartAsync() => Completed(Parse(_finalDay));

            /// <summary>
            /// Записывает точку начала финального дня.
            /// </summary>
            public Awaitable<bool> WriteFinalDayStartAsync(PlayerStateSnapshot snapshot)
            {
                _finalDay = JsonUtility.ToJson(snapshot);
                return Completed(true);
            }

            /// <summary>
            /// Читает контрольную точку.
            /// </summary>
            public Awaitable<PlayerStateRead> ReadCheckpointAsync(string checkpointId)
            {
                return Completed(_checkpoints.TryGetValue(checkpointId, out var json)
                    ? Parse(json)
                    : PlayerStateRead.Missing());
            }

            /// <summary>
            /// Записывает контрольную точку.
            /// </summary>
            public Awaitable<bool> WriteCheckpointAsync(string checkpointId, PlayerStateSnapshot snapshot)
            {
                _checkpoints[checkpointId] = JsonUtility.ToJson(snapshot);
                return Completed(true);
            }

            /// <summary>
            /// Удаляет контрольную точку.
            /// </summary>
            public Awaitable<bool> DeleteCheckpointAsync(string checkpointId)
            {
                _checkpoints.Remove(checkpointId);
                return Completed(true);
            }

            /// <summary>
            /// Очищает все сохранения.
            /// </summary>
            public Awaitable<bool> ClearAllAsync()
            {
                _autosave = null;
                _finalDay = null;
                _checkpoints.Clear();
                return Completed(true);
            }

            /// <summary>
            /// Разбирает JSON снимка игрока.
            /// </summary>
            private static PlayerStateRead Parse(string json)
            {
                if (string.IsNullOrWhiteSpace(json))
                    return PlayerStateRead.Missing();

                return PlayerSnapshotCheck.ParseAndCheck(json);
            }
        }
    }
}
