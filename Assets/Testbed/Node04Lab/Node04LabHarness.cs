using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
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

namespace Game.Testbed.Node04Lab
{
    /// <summary>
    /// Временный интерактивный стенд Узла 04 для ручной проверки в Play Mode:
    /// запускает рабочий день с таймером (база 25 сек), имитацией сцены диалога (прерываемой по таймауту
    /// без потери сюжетной переменной), понижаемым стартовым Mood, добавлением и снятием модификаторов на лету,
    /// паузой таймера и вероятностной/детерминированной экономией ингредиентов.
    /// </summary>
    public sealed class Node04LabHarness : MonoBehaviour
    {
        /// <summary>
        /// Экран рабочего дня магазина на сцене стенда.
        /// </summary>
        [SerializeField] private ShopDayView _shopDayView;

        /// <summary>
        /// Префаб стандартной подсказки для валидации каталогов вида стенда.
        /// </summary>
        [SerializeField] private StandardTooltipView _tooltipPrefab;

        /// <summary>
        /// Кнопка переключения паузы игры (проверка заморозки таймера).
        /// </summary>
        [SerializeField] private StateButton _togglePauseButton;

        /// <summary>
        /// Кнопка завершения имитации активной сцены диалога.
        /// </summary>
        [SerializeField] private StateButton _finishFakeDialogButton;

        /// <summary>
        /// Кнопка переключения модификатора времени (-10 сек: быстрее дойти до Warning и таймаута).
        /// </summary>
        [SerializeField] private StateButton _toggleShortTimerButton;

        /// <summary>
        /// Кнопка переключения пониженного стартового Mood (-50 Mood: 50% на входе).
        /// </summary>
        [SerializeField] private StateButton _toggleLowMoodButton;

        /// <summary>
        /// Кнопка переключения модификатора награды (+50% и +15 монет).
        /// </summary>
        [SerializeField] private StateButton _toggleRewardBuffButton;

        /// <summary>
        /// Кнопка переключения детерминированной скидки расхода (-50%).
        /// </summary>
        [SerializeField] private StateButton _toggleDiscountButton;

        /// <summary>
        /// Кнопка переключения 100% шанса экономии 1 случайного ингредиента при крафте.
        /// </summary>
        [SerializeField] private StateButton _toggleFreeChanceButton;

        /// <summary>
        /// Кнопка снятия всех активных стендовых модификаторов.
        /// </summary>
        [SerializeField] private StateButton _clearModifiersButton;

        /// <summary>
        /// Поле статуса стенда (пауза, модификаторы, склад, сюжетная переменная, переносы).
        /// </summary>
        [SerializeField] private TMP_Text _statusText;

        /// <summary>
        /// Созданные в памяти временные ScriptableObject стенда.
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
        /// Источник модификатора короткого таймера (-10 сек).
        /// </summary>
        private LabToggleModifierSource _shortTimerSource;

        /// <summary>
        /// Источник модификатора пониженного стартового Mood (-50).
        /// </summary>
        private LabToggleModifierSource _lowMoodSource;

        /// <summary>
        /// Источник модификатора награды (+50% +15 монет).
        /// </summary>
        private LabToggleModifierSource _rewardBuffSource;

        /// <summary>
        /// Источник модификатора детерминированной скидки расхода (-50%).
        /// </summary>
        private LabToggleModifierSource _discountSource;

        /// <summary>
        /// Источник модификатора 100% шанса экономии 1 ингредиента.
        /// </summary>
        private LabToggleModifierSource _freeChanceSource;

        /// <summary>
        /// Поднимает in-memory конфиги, контроллер дня и подключает кнопки стенда.
        /// </summary>
        private void Start()
        {
            if (_shopDayView == null)
            {
                Debug.LogError("Node04LabHarness: не назначен ShopDayView.");
                return;
            }

            var idCatalog = CreateAsset<IdCatalog>();
            idCatalog.Configure(
                new[]
                {
                    new IdCategory("Biome", new[] { "lab_biome" }),
                    new IdCategory("Day", new[] { "lab_day_1", "lab_day_2" }),
                    new IdCategory("Guest", new[] { "lab_regular", "lab_scripted" }),
                    new IdCategory("GuestSkin", new[] { "lab_skin_reg", "lab_skin_scr" }),
                    new IdCategory("Order", new[] { "lab_order_dialog", "lab_order_stub" }),
                    new IdCategory("Product", new[] { "lab_potion", "lab_potion_prio" }),
                    new IdCategory("ProductVariant", Array.Empty<string>()),
                    new IdCategory("Ingredient", new[] { "lab_herb", "lab_oil" }),
                    new IdCategory("ScriptedVisit", new[] { "lab_sv_1" })
                },
                new[]
                {
                    new IdFieldBinding(IdFieldKind.Biome, new[] { "Biome" }),
                    new IdFieldBinding(IdFieldKind.Day, new[] { "Day" }),
                    new IdFieldBinding(IdFieldKind.Guest, new[] { "Guest" }),
                    new IdFieldBinding(IdFieldKind.GuestSkin, new[] { "GuestSkin" }),
                    new IdFieldBinding(IdFieldKind.Order, new[] { "Order" }),
                    new IdFieldBinding(IdFieldKind.Product, new[] { "Product" }),
                    new IdFieldBinding(IdFieldKind.ProductVariant, new[] { "ProductVariant" }),
                    new IdFieldBinding(IdFieldKind.Ingredient, new[] { "Ingredient" }),
                    new IdFieldBinding(IdFieldKind.ScriptedVisit, new[] { "ScriptedVisit" })
                });

            var startingData = CreateAsset<PlayerStartingDataAsset>();
            startingData.Configure(100, 20);

            var ingredientCatalog = CreateAsset<IngredientCatalog>();
            ingredientCatalog.Configure(new[]
            {
                new IngredientDefinition("lab_herb", 10, 0, IngredientAvailabilityMode.Always),
                new IngredientDefinition("lab_oil", 15, 0, IngredientAvailabilityMode.Always)
            });

            var economyConfig = CreateAsset<EconomyConfig>();
            economyConfig.Configure(
                new[]
                {
                    new IngredientAmount("lab_herb", 6),
                    new IngredientAmount("lab_oil", 4)
                },
                currencyExchangeEnabledByDefault: true,
                new CurrencyExchangeRate(10, 1),
                new CurrencyExchangeRate(1, 5),
                consumeRecipeOnCraftFailure: false);

            var product = CreateAsset<ProductAsset>();
            product.Configure(
                "lab_potion",
                new[]
                {
                    new RecipeIngredient("lab_herb", 2),
                    new RecipeIngredient("lab_oil", 1)
                },
                Array.Empty<ProductVariantDefinition>());

            var priorityProduct = CreateAsset<ProductAsset>();
            priorityProduct.Configure(
                "lab_potion_prio",
                new[]
                {
                    new RecipeIngredient("lab_herb", 2),
                    new RecipeIngredient("lab_oil", 1)
                },
                Array.Empty<ProductVariantDefinition>());

            var orderWithDialog = CreateAsset<OrderAsset>();
            orderWithDialog.Configure(
                "lab_order_dialog",
                dialogScene: "lab_fake_dialog_scene",
                canRefuse: true,
                refuseCoinsPenalty: 5,
                refuseLustPenalty: 0,
                failCoinsPenalty: 10,
                failLustPenalty: 0,
                leaveScenes: Array.Empty<string>(),
                hypotheses: new[]
                {
                    new OrderHypothesis("Wrong Hypothesis (-Mood)", DeductionOptionRole.Wrong),
                    new OrderHypothesis("Valid Hypothesis", DeductionOptionRole.Acceptable),
                    new OrderHypothesis("Priority Hypothesis (x2)", DeductionOptionRole.Priority)
                },
                defaultProducts: new[]
                {
                    new OrderProductOption(product, DeductionOptionRole.Acceptable, 40, 5),
                    new OrderProductOption(priorityProduct, DeductionOptionRole.Priority, 40, 5)
                });

            var orderStub = CreateAsset<OrderAsset>();
            orderStub.Configure(
                "lab_order_stub",
                dialogScene: string.Empty,
                canRefuse: true,
                refuseCoinsPenalty: 5,
                refuseLustPenalty: 0,
                failCoinsPenalty: 10,
                failLustPenalty: 0,
                leaveScenes: Array.Empty<string>(),
                hypotheses: new[]
                {
                    new OrderHypothesis("Wrong Hypothesis (-Mood)", DeductionOptionRole.Wrong),
                    new OrderHypothesis("Valid Hypothesis", DeductionOptionRole.Acceptable)
                },
                defaultProducts: new[]
                {
                    new OrderProductOption(product, DeductionOptionRole.Acceptable, 40, 5)
                });

            var regularGuest = CreateAsset<GuestAsset>();
            regularGuest.Configure(
                "lab_regular",
                GuestClientType.Regular,
                new[] { orderStub, orderWithDialog },
                new[] { "lab_skin_reg" },
                Array.Empty<string>(),
                new[] { "Гость недовольно ушёл." });

            var scriptedGuest = CreateAsset<GuestAsset>();
            scriptedGuest.Configure(
                "lab_scripted",
                GuestClientType.Scripted,
                new[] { orderWithDialog },
                new[] { "lab_skin_scr" },
                Array.Empty<string>(),
                new[] { "Заскриптованный гость вернётся завтра!" });

            var guestCatalog = CreateAsset<GuestCatalog>();
            guestCatalog.Configure(new[] { regularGuest, scriptedGuest });

            var day1 = CreateAsset<ShopDayConfig>();
            day1.Configure(
                "lab_day_1",
                string.Empty,
                new[]
                {
                    new FixedVisitSlot(
                        "lab_scripted",
                        orderWithDialog,
                        "lab_skin_scr",
                        VisitQueuePlacement.First,
                        1,
                        "lab_sv_1",
                        maxRetries: 2,
                        retryWindowDays: 1)
                },
                2,
                2);

            var day2 = CreateAsset<ShopDayConfig>();
            day2.Configure("lab_day_2", string.Empty, Array.Empty<FixedVisitSlot>(), 2, 2);

            var biome = CreateAsset<BiomeConfig>();
            biome.Configure("lab_biome", new[] { "lab_regular" }, new[] { day1, day2 }, serviceTimeSeconds: 25f);

            var campaign = CreateAsset<CampaignConfig>();
            campaign.Configure(
                new[] { biome },
                "refuse_flag",
                moodMax: 100,
                wrongChoiceMoodPenalty: 25,
                priorityRewardMultiplier: 2f,
                fallbackLeaveScenes: Array.Empty<string>(),
                fallbackLeaveTextKeys: new[] { "Время вышло!" },
                disableTimerForStoryGuests: true,
                minServiceTimeSeconds: 5f,
                maxTimerTickDeltaSeconds: 0.25f);

            _scenePlayer = new LabScenePlayer(RefreshStatus);
            _host = new GameHost(_scenePlayer, startingData, new LabMemoryStorage());
            _host.AttachSection(new ShopNoRepeatSection());
            _host.AttachSection(new ProgressionSection());
            _host.AttachSection(new InventorySection(economyConfig.CreateStartingSnapshot()));

            var stubTex = new Texture2D(16, 16);
            _runtimeAssets.Add(stubTex);
            var stubSprite = Sprite.Create(stubTex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f));
            _runtimeAssets.Add(stubSprite);

            var biomeLooks = CreateAsset<BiomeLookCatalog>();
            biomeLooks.Configure(new[] { new BiomeLookEntry("lab_biome", "Lab Biome") });

            var guestLooks = CreateAsset<GuestLookCatalog>();
            guestLooks.Configure(new[]
            {
                new GuestLookEntry("lab_regular", new[] { new GuestSkinLook("lab_skin_reg", stubSprite, "Regular Guest") }),
                new GuestLookEntry("lab_scripted", new[] { new GuestSkinLook("lab_skin_scr", stubSprite, "Scripted Guest") })
            });

            var productLooks = CreateAsset<ProductLookCatalog>();
            ConfigureTooltipCatalog(productLooks, new List<ProductLookEntry>
            {
                MakeProductLook("lab_potion", stubSprite, "Lab Potion", "Herb x2, Oil x1"),
                MakeProductLook("lab_potion_prio", stubSprite, "Lab Potion (Priority)", "Herb x2, Oil x1")
            });

            var variantLooks = CreateAsset<ProductVariantLookCatalog>();
            ConfigureTooltipCatalog(variantLooks, new List<ProductVariantLookEntry>());

            var ingredientLooks = CreateAsset<IngredientLookCatalog>();
            ConfigureTooltipCatalog(ingredientLooks, new List<IngredientLookEntry>
            {
                MakeIngredientLook("lab_herb", stubSprite, "Herb", "Test herb"),
                MakeIngredientLook("lab_oil", stubSprite, "Oil", "Test oil")
            });

            _dayController = new ShopDayController(
                _host,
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
                _ => CompletedView(_shopDayView),
                () => CompletedVoid(),
                view => new StubCraftMode(view, economyConfig, new System.Random(42)),
                new System.Random(42));

            _shortTimerSource = new LabToggleModifierSource(
                "Time -10s",
                new ModifierEntry(ModifierTarget.ServiceTime, ModifierOperation.Flat, -10f, "lab:time"));
            _lowMoodSource = new LabToggleModifierSource(
                "Mood -50",
                new ModifierEntry(ModifierTarget.StartMood, ModifierOperation.Flat, -50f, "lab:mood"));
            _rewardBuffSource = new LabToggleModifierSource(
                "Coins +50%+15",
                new ModifierEntry(ModifierTarget.CoinsReward, ModifierOperation.Percent, 50f, "lab:coins"),
                new ModifierEntry(ModifierTarget.CoinsReward, ModifierOperation.Flat, 15f, "lab:coins"));
            _discountSource = new LabToggleModifierSource(
                "Cost -50%",
                new ModifierEntry(ModifierTarget.ResourceConsumption, ModifierOperation.Percent, -50f, "lab:cost"));
            _freeChanceSource = new LabToggleModifierSource(
                "Free1 100%",
                new ModifierEntry(ModifierTarget.FreeIngredientChance, ModifierOperation.Flat, 100f, "lab:free"));

            WireButtons();
            _host.StageChanged += OnStageChanged;
            _host.CurrenciesChanged += OnCurrenciesChanged;
            _host.PauseChanged += OnPauseChanged;
            _host.StartNewGame();
            RefreshStatus();
        }

        /// <summary>
        /// Освобождает контроллер, подписки и временные in-memory ассеты.
        /// </summary>
        private void OnDestroy()
        {
            UnwireButtons();

            if (_host != null)
            {
                _host.StageChanged -= OnStageChanged;
                _host.CurrenciesChanged -= OnCurrenciesChanged;
                _host.PauseChanged -= OnPauseChanged;
            }

            _dayController?.Dispose();

            for (var index = 0; index < _runtimeAssets.Count; index++)
                if (_runtimeAssets[index] != null)
                    Destroy(_runtimeAssets[index]);

            _runtimeAssets.Clear();
        }

        /// <summary>
        /// Подписывается на кнопки панели управления стенда.
        /// </summary>
        private void WireButtons()
        {
            if (_togglePauseButton != null) _togglePauseButton.Clicked += OnTogglePause;
            if (_finishFakeDialogButton != null) _finishFakeDialogButton.Clicked += OnFinishFakeDialog;
            if (_toggleShortTimerButton != null) _toggleShortTimerButton.Clicked += OnToggleShortTimer;
            if (_toggleLowMoodButton != null) _toggleLowMoodButton.Clicked += OnToggleLowMood;
            if (_toggleRewardBuffButton != null) _toggleRewardBuffButton.Clicked += OnToggleRewardBuff;
            if (_toggleDiscountButton != null) _toggleDiscountButton.Clicked += OnToggleDiscount;
            if (_toggleFreeChanceButton != null) _toggleFreeChanceButton.Clicked += OnToggleFreeChance;
            if (_clearModifiersButton != null) _clearModifiersButton.Clicked += OnClearModifiers;
        }

        /// <summary>
        /// Снимает подписки с кнопок панели управления стенда.
        /// </summary>
        private void UnwireButtons()
        {
            if (_togglePauseButton != null) _togglePauseButton.Clicked -= OnTogglePause;
            if (_finishFakeDialogButton != null) _finishFakeDialogButton.Clicked -= OnFinishFakeDialog;
            if (_toggleShortTimerButton != null) _toggleShortTimerButton.Clicked -= OnToggleShortTimer;
            if (_toggleLowMoodButton != null) _toggleLowMoodButton.Clicked -= OnToggleLowMood;
            if (_toggleRewardBuffButton != null) _toggleRewardBuffButton.Clicked -= OnToggleRewardBuff;
            if (_toggleDiscountButton != null) _toggleDiscountButton.Clicked -= OnToggleDiscount;
            if (_toggleFreeChanceButton != null) _toggleFreeChanceButton.Clicked -= OnToggleFreeChance;
            if (_clearModifiersButton != null) _clearModifiersButton.Clicked -= OnClearModifiers;
        }

        /// <summary>
        /// Переключает паузу хозяина для проверки заморозки таймера.
        /// </summary>
        private void OnTogglePause(StateButton button)
        {
            _host.SetPause(!_host.IsPaused);
            RefreshStatus();
        }

        /// <summary>
        /// Завершает активную имитацию диалога Naninovel.
        /// </summary>
        private void OnFinishFakeDialog(StateButton button)
        {
            _scenePlayer.CompleteActiveDialog();
            RefreshStatus();
        }

        /// <summary>
        /// Включает или выключает модификатор короткого таймера (-10с).
        /// </summary>
        private void OnToggleShortTimer(StateButton button) => ToggleSource(_shortTimerSource);

        /// <summary>
        /// Включает или выключает модификатор пониженного стартового Mood (-50).
        /// </summary>
        private void OnToggleLowMood(StateButton button) => ToggleSource(_lowMoodSource);

        /// <summary>
        /// Включает или выключает модификатор награды монетами.
        /// </summary>
        private void OnToggleRewardBuff(StateButton button) => ToggleSource(_rewardBuffSource);

        /// <summary>
        /// Включает или выключает детерминированную скидку расхода (-50%).
        /// </summary>
        private void OnToggleDiscount(StateButton button) => ToggleSource(_discountSource);

        /// <summary>
        /// Включает или выключает 100% шанс бесплатной экономии 1 ингредиента.
        /// </summary>
        private void OnToggleFreeChance(StateButton button) => ToggleSource(_freeChanceSource);

        /// <summary>
        /// Снимает все подключённые стендовые источники модификаторов.
        /// </summary>
        private void OnClearModifiers(StateButton button)
        {
            _shortTimerSource.Active = false;
            _lowMoodSource.Active = false;
            _rewardBuffSource.Active = false;
            _discountSource.Active = false;
            _freeChanceSource.Active = false;
            _dayController.VisitModifiers.Clear();
            RefreshStatus();
        }

        /// <summary>
        /// Переключает регистрацию источника в VisitModifierRegistry (вступает в силу со следующего гостя).
        /// </summary>
        private void ToggleSource(LabToggleModifierSource source)
        {
            source.Active = !source.Active;

            if (source.Active)
                _dayController.VisitModifiers.Register(source);
            else
                _dayController.VisitModifiers.Unregister(source);

            RefreshStatus();
        }

        /// <summary>
        /// Выставляет тестовую сюжетную переменную при входе в рабочий день после стартового сброса сцен.
        /// </summary>
        private void OnStageChanged(GameStage stage)
        {
            if (stage == GameStage.ShopDay)
                _host.WriteSceneVariable(new SceneVariable("story_flag", SceneVariableKind.Flag, bool.TrueString));

            RefreshStatus();
        }

        /// <summary>
        /// Обновляет статус при изменении валют.
        /// </summary>
        private void OnCurrenciesChanged(int coins, int lust) => RefreshStatus();

        /// <summary>
        /// Обновляет статус при переключении паузы.
        /// </summary>
        private void OnPauseChanged(bool paused) => RefreshStatus();

        /// <summary>
        /// Перерисовывает текстовую сводку стенда.
        /// </summary>
        private void RefreshStatus()
        {
            if (_statusText == null || _host == null)
                return;

            var inv = _host.ReadSection<InventorySection, InventorySection>(s => s);
            var prog = _host.ReadSection<ProgressionSection, ProgressionSection>(s => s);
            var hasPlot = _host.TryReadSceneVariable("story_flag", out var plotVar) ? plotVar.Value : "MISSING";
            var mods = new List<string>();
            if (_shortTimerSource.Active) mods.Add(_shortTimerSource.Label);
            if (_lowMoodSource.Active) mods.Add(_lowMoodSource.Label);
            if (_rewardBuffSource.Active) mods.Add(_rewardBuffSource.Label);
            if (_discountSource.Active) mods.Add(_discountSource.Label);
            if (_freeChanceSource.Active) mods.Add(_freeChanceSource.Label);
            var modsText = mods.Count > 0 ? string.Join(", ", mods) : "none";

            _statusText.text =
                $"Paused: {_host.IsPaused} | FakeDialog: {_scenePlayer.IsPlaying} (interrupted={_scenePlayer.InterruptCount}) | "
                + $"story_flag={hasPlot} | Stock: Herb={inv.CountOf("lab_herb")}, Oil={inv.CountOf("lab_oil")} | "
                + $"Failed={prog.FailedCount}, Retries={prog.PendingRetries.Count} | NextMods: [{modsText}]";
        }

        /// <summary>
        /// Создаёт и регистрирует временный ScriptableObject для очистки при выходе.
        /// </summary>
        private T CreateAsset<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _runtimeAssets.Add(asset);
            return asset;
        }

        /// <summary>
        /// Записывает приватное сериализуемое поле in-memory ассета стенда с поиском по базовым классам.
        /// </summary>
        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var type = target.GetType();

            while (type != null)
            {
                var field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);

                if (field != null)
                {
                    field.SetValue(target, value);
                    return;
                }

                type = type.BaseType;
            }
        }

        /// <summary>
        /// Настраивает префаб и записи временного каталога подсказок стенда.
        /// </summary>
        private void ConfigureTooltipCatalog<TEntry>(object catalog, List<TEntry> entries)
        {
            SetPrivateField(catalog, "_prefab", _tooltipPrefab);
            SetPrivateField(catalog, "_entries", entries);
        }

        /// <summary>
        /// Создаёт запись внешнего вида товара для стенда.
        /// </summary>
        private static ProductLookEntry MakeProductLook(string id, Sprite icon, string nameKey, string descKey)
        {
            var entry = new ProductLookEntry();
            SetPrivateField(entry, "_id", id);
            SetPrivateField(entry, "_icon", icon);
            SetPrivateField(entry, "_nameKey", nameKey);
            SetPrivateField(entry, "_descriptionKey", descKey);
            return entry;
        }

        /// <summary>
        /// Создаёт запись внешнего вида ингредиента для стенда.
        /// </summary>
        private static IngredientLookEntry MakeIngredientLook(string id, Sprite icon, string nameKey, string descKey)
        {
            var entry = new IngredientLookEntry();
            SetPrivateField(entry, "_id", id);
            SetPrivateField(entry, "_icon", icon);
            SetPrivateField(entry, "_nameKey", nameKey);
            SetPrivateField(entry, "_descriptionKey", descKey);
            return entry;
        }

        /// <summary>
        /// Возвращает завершённый Awaitable со ссылкой на экран дня.
        /// </summary>
        private static Awaitable<ShopDayView> CompletedView(ShopDayView view)
        {
            var source = new AwaitableCompletionSource<ShopDayView>();
            source.SetResult(view);
            return source.Awaitable;
        }

        /// <summary>
        /// Возвращает завершённый пустой Awaitable.
        /// </summary>
        private static Awaitable CompletedVoid()
        {
            var source = new AwaitableCompletionSource();
            source.SetResult();
            return source.Awaitable;
        }

        /// <summary>
        /// Переключаемый источник модификаторов для кнопок стенда.
        /// </summary>
        private sealed class LabToggleModifierSource : IVisitModifierSource
        {
            /// <summary>
            /// Записи модификаторов этого источника.
            /// </summary>
            private readonly ModifierEntry[] _entries;

            /// <summary>
            /// Короткая подпись для строки статуса стенда.
            /// </summary>
            public string Label { get; }

            /// <summary>
            /// Включён ли источник на стенде.
            /// </summary>
            public bool Active { get; set; }

            /// <summary>
            /// Создаёт переключаемый источник модификаторов.
            /// </summary>
            public LabToggleModifierSource(string label, params ModifierEntry[] entries)
            {
                Label = label;
                _entries = entries;
            }

            /// <summary>
            /// Добавляет записи в целевой список визита.
            /// </summary>
            public void CollectModifiers(in VisitModifierContext context, List<ModifierEntry> target)
            {
                for (var index = 0; index < _entries.Length; index++)
                    target.Add(_entries[index]);
            }
        }

        /// <summary>
        /// Имитация проигрывателя сцен диалога на стенде: удерживает сцену до нажатия кнопки стенда или таймаута,
        /// проверяя сохранение сюжетных переменных при StopAndHideAsync.
        /// </summary>
        private sealed class LabScenePlayer : IScenePlayer
        {
            /// <summary>
            /// Буфер переменных сценария.
            /// </summary>
            private readonly Dictionary<string, SceneVariable> _variables =
                new Dictionary<string, SceneVariable>(StringComparer.OrdinalIgnoreCase);

            /// <summary>
            /// Коллбэк обновления строки статуса стенда.
            /// </summary>
            private readonly Action _onChanged;

            /// <summary>
            /// Текущее ожидание активного диалога.
            /// </summary>
            private AwaitableCompletionSource<bool> _active;

            /// <summary>
            /// Идёт ли сейчас имитация сцены диалога.
            /// </summary>
            public bool IsPlaying => _active != null;

            /// <summary>
            /// Сколько раз диалог был прерван по таймауту.
            /// </summary>
            public int InterruptCount { get; private set; }

            /// <summary>
            /// Создаёт проигрыватель сцен стенда.
            /// </summary>
            public LabScenePlayer(Action onChanged)
            {
                _onChanged = onChanged;
            }

            /// <summary>
            /// Запускает имитацию сцены и ждёт нажатия кнопки «Завершить диалог» или прерывания по таймауту.
            /// </summary>
            public Awaitable<bool> Play(string scene)
            {
                _active = new AwaitableCompletionSource<bool>();
                _onChanged?.Invoke();
                return _active.Awaitable;
            }

            /// <summary>
            /// Завершает активную имитацию диалога естественно (по кнопке стенда).
            /// </summary>
            public void CompleteActiveDialog()
            {
                var current = _active;
                _active = null;
                current?.TrySetResult(true);
                _onChanged?.Invoke();
            }

            /// <summary>
            /// Обрывает активную сцену.
            /// </summary>
            public void Stop()
            {
                var current = _active;
                _active = null;
                current?.TrySetResult(false);
                _onChanged?.Invoke();
            }

            /// <summary>
            /// Прерывает сцену при таймауте без сброса переменных сценария.
            /// </summary>
            public Awaitable StopAndHideAsync()
            {
                InterruptCount++;
                Stop();
                var done = new AwaitableCompletionSource();
                done.SetResult();
                return done.Awaitable;
            }

            /// <summary>
            /// Придерживает сцену.
            /// </summary>
            public void Hold(bool pause)
            {
            }

            /// <summary>
            /// Сбрасывает состояние проигрывателя и очищает переменные.
            /// </summary>
            public Awaitable Reset()
            {
                _variables.Clear();
                Stop();
                var done = new AwaitableCompletionSource();
                done.SetResult();
                return done.Awaitable;
            }

            /// <summary>
            /// Читает переменную сценария.
            /// </summary>
            public bool TryReadVariable(string name, out SceneVariable variable) => _variables.TryGetValue(name, out variable);

            /// <summary>
            /// Записывает переменную сценария.
            /// </summary>
            public void WriteVariable(SceneVariable variable) => _variables[variable.Name] = variable;

            /// <summary>
            /// Снимает список переменных сценария.
            /// </summary>
            public IReadOnlyList<SceneVariable> TakeVariables() => new List<SceneVariable>(_variables.Values);

            /// <summary>
            /// Восстанавливает переменные сценария.
            /// </summary>
            public void RestoreVariables(IReadOnlyList<SceneVariable> variables)
            {
                _variables.Clear();

                if (variables == null)
                    return;

                for (var index = 0; index < variables.Count; index++)
                    _variables[variables[index].Name] = variables[index];
            }
        }

        /// <summary>
        /// Хранилище сохранений стенда в памяти.
        /// </summary>
        private sealed class LabMemoryStorage : IPlayerStateStorage
        {
            /// <summary>
            /// Текущий снимок автосохранения в памяти.
            /// </summary>
            private PlayerStateSnapshot _autosave;

            /// <summary>
            /// Проверяет наличие автосохранения.
            /// </summary>
            public Awaitable<bool> HasAutosaveAsync() => Done(_autosave != null);

            /// <summary>
            /// Читает автосохранение.
            /// </summary>
            public Awaitable<PlayerStateRead> ReadAutosaveAsync() => Done(
                _autosave != null
                    ? PlayerStateRead.Ok(_autosave)
                    : PlayerStateRead.Missing());

            /// <summary>
            /// Записывает автосохранение.
            /// </summary>
            public Awaitable<bool> WriteAutosaveAsync(PlayerStateSnapshot snapshot)
            {
                _autosave = snapshot;
                return Done(true);
            }

            /// <summary>
            /// Читает точку финала.
            /// </summary>
            public Awaitable<PlayerStateRead> ReadFinalDayStartAsync() =>
                Done(PlayerStateRead.Missing());

            /// <summary>
            /// Пишет точку финала.
            /// </summary>
            public Awaitable<bool> WriteFinalDayStartAsync(PlayerStateSnapshot snapshot) => Done(true);

            /// <summary>
            /// Читает контрольную точку.
            /// </summary>
            public Awaitable<PlayerStateRead> ReadCheckpointAsync(string checkpointId) =>
                Done(PlayerStateRead.Missing());

            /// <summary>
            /// Пишет контрольную точку.
            /// </summary>
            public Awaitable<bool> WriteCheckpointAsync(string checkpointId, PlayerStateSnapshot snapshot) => Done(true);

            /// <summary>
            /// Удаляет контрольную точку.
            /// </summary>
            public Awaitable<bool> DeleteCheckpointAsync(string checkpointId) => Done(true);

            /// <summary>
            /// Очищает все сохранения.
            /// </summary>
            public Awaitable<bool> ClearAllAsync()
            {
                _autosave = null;
                return Done(true);
            }

            /// <summary>
            /// Возвращает завершённый Awaitable.
            /// </summary>
            private static Awaitable<T> Done<T>(T value)
            {
                var source = new AwaitableCompletionSource<T>();
                source.SetResult(value);
                return source.Awaitable;
            }
        }
    }
}
