using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using Game.Economy;
using Game.Host;
using Game.Ids;
using Game.Modifiers;
using Game.Player;
using Game.Shop;
using Game.ShopView;
using UnityEngine;

namespace Game.Node04.Tests
{
    /// <summary>
    /// Временная фабрика in-memory ассетов и дублёров для EditMode-тестов Узла 04.
    /// Не трогает реальные ассеты в Assets/_Configs/.
    /// </summary>
    internal sealed class Node04Fixture : IDisposable
    {
        /// <summary>
        /// Список созданных ScriptableObject для гарантированного уничтожения после теста.
        /// </summary>
        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        /// <summary>
        /// Справочник идентификаторов теста.
        /// </summary>
        public IdCatalog IdCatalog { get; }

        /// <summary>
        /// Стартовые валюты игрока.
        /// </summary>
        public PlayerStartingDataAsset StartingData { get; }

        /// <summary>
        /// Каталог ингредиентов теста.
        /// </summary>
        public IngredientCatalog IngredientCatalog { get; }

        /// <summary>
        /// Конфиг экономики теста.
        /// </summary>
        public EconomyConfig EconomyConfig { get; }

        /// <summary>
        /// Товар с рецептом Трава x2, Масло x1.
        /// </summary>
        public ProductAsset Product { get; }

        /// <summary>
        /// Обычный заказ с приоритетной и допустимой гипотезами и товарами.
        /// </summary>
        public OrderAsset Order { get; }

        /// <summary>
        /// Рядовой гость теста.
        /// </summary>
        public GuestAsset RegularGuest { get; }

        /// <summary>
        /// Сюжетный гость теста.
        /// </summary>
        public GuestAsset StoryGuest { get; }

        /// <summary>
        /// Заскриптованный гость теста.
        /// </summary>
        public GuestAsset ScriptedGuest { get; }

        /// <summary>
        /// Реестр гостей теста.
        /// </summary>
        public GuestCatalog GuestCatalog { get; }

        /// <summary>
        /// Рабочий день 1.
        /// </summary>
        public ShopDayConfig Day1 { get; }

        /// <summary>
        /// Рабочий день 2.
        /// </summary>
        public ShopDayConfig Day2 { get; }

        /// <summary>
        /// Биом теста с базовым временем 60 секунд.
        /// </summary>
        public BiomeConfig Biome { get; }

        /// <summary>
        /// Кампания теста.
        /// </summary>
        public CampaignConfig Campaign { get; }

        /// <summary>
        /// Собирает полный валидный набор in-memory конфигов для тестов Узла 04.
        /// </summary>
        public Node04Fixture(float biomeServiceTimeSeconds = 60f, string dialogScene = "")
        {
            IdCatalog = CreateSO<IdCatalog>();
            var categories = new List<IdCategory>
            {
                new IdCategory("HorneySkin", System.Array.Empty<string>()),
                new IdCategory("HorneyOutfit", System.Array.Empty<string>()),
                new IdCategory("Biome", new[] { "biome_1" }),
                new IdCategory("Day", new[] { "day_1", "day_2" }),
                new IdCategory("Guest", new[] { "guest_reg", "guest_story", "guest_scripted" }),
                new IdCategory("GuestSkin", new[] { "skin_reg", "skin_story", "skin_scripted" }),
                new IdCategory("Order", new[] { "order_1" }),
                new IdCategory("Product", new[] { "prod_wrong", "prod_1", "prod_prio" }),
                new IdCategory("ProductVariant", Array.Empty<string>()),
                new IdCategory("Ingredient", new[] { "ing_herb", "ing_oil" }),
                new IdCategory("ScriptedVisit", new[] { "sv_1" })
            };
            var bindings = new List<IdFieldBinding>
            {
                new IdFieldBinding(IdFieldKind.HorneySkin, new[] { "HorneySkin" }),
                new IdFieldBinding(IdFieldKind.HorneyOutfit, new[] { "HorneyOutfit" }),
                new IdFieldBinding(IdFieldKind.Biome, new[] { "Biome" }),
                new IdFieldBinding(IdFieldKind.Day, new[] { "Day" }),
                new IdFieldBinding(IdFieldKind.Guest, new[] { "Guest" }),
                new IdFieldBinding(IdFieldKind.GuestSkin, new[] { "GuestSkin" }),
                new IdFieldBinding(IdFieldKind.Order, new[] { "Order" }),
                new IdFieldBinding(IdFieldKind.Product, new[] { "Product" }),
                new IdFieldBinding(IdFieldKind.ProductVariant, new[] { "ProductVariant" }),
                new IdFieldBinding(IdFieldKind.Ingredient, new[] { "Ingredient" }),
                new IdFieldBinding(IdFieldKind.ScriptedVisit, new[] { "ScriptedVisit" })
            };
            IdCatalog.Configure(categories, bindings);

            StartingData = CreateSO<PlayerStartingDataAsset>();
            StartingData.Configure(50, 10);

            IngredientCatalog = CreateSO<IngredientCatalog>();
            IngredientCatalog.Configure(new[]
            {
                new IngredientDefinition("ing_herb", 10, 0, IngredientAvailabilityMode.Always),
                new IngredientDefinition("ing_oil", 20, 0, IngredientAvailabilityMode.Always)
            });

            EconomyConfig = CreateSO<EconomyConfig>();
            EconomyConfig.Configure(
                new[] { new IngredientAmount("ing_herb", 4), new IngredientAmount("ing_oil", 2) },
                currencyExchangeEnabledByDefault: true,
                new CurrencyExchangeRate(10, 1),
                new CurrencyExchangeRate(1, 5),
                consumeRecipeOnCraftFailure: false);

            var wrongProduct = CreateSO<ProductAsset>();
            wrongProduct.Configure(
                "prod_wrong",
                new[] { new RecipeIngredient("ing_herb", 1) },
                Array.Empty<ProductVariantDefinition>());

            Product = CreateSO<ProductAsset>();
            Product.Configure(
                "prod_1",
                new[]
                {
                    new RecipeIngredient("ing_herb", 2),
                    new RecipeIngredient("ing_oil", 1)
                },
                Array.Empty<ProductVariantDefinition>());

            var prioProduct = CreateSO<ProductAsset>();
            prioProduct.Configure(
                "prod_prio",
                new[]
                {
                    new RecipeIngredient("ing_herb", 2),
                    new RecipeIngredient("ing_oil", 1)
                },
                Array.Empty<ProductVariantDefinition>());

            var wrongOption = new OrderProductOption(wrongProduct, DeductionOptionRole.Wrong, 0, 0);
            var validOption = new OrderProductOption(Product, DeductionOptionRole.Acceptable, 100, 20);
            var priorityOption = new OrderProductOption(prioProduct, DeductionOptionRole.Priority, 100, 20);

            Order = CreateSO<OrderAsset>();
            Order.Configure(
                "order_1",
                dialogScene,
                canRefuse: true,
                refuseCoinsPenalty: 15,
                refuseLustPenalty: 5,
                failCoinsPenalty: 25,
                failLustPenalty: 10,
                leaveScenes: Array.Empty<string>(),
                hypotheses: new[]
                {
                    new OrderHypothesis("hyp_wrong", DeductionOptionRole.Wrong),
                    new OrderHypothesis("hyp_ok", DeductionOptionRole.Acceptable),
                    new OrderHypothesis("hyp_prio", DeductionOptionRole.Priority)
                },
                defaultProducts: new[] { wrongOption, validOption, priorityOption });

            RegularGuest = CreateSO<GuestAsset>();
            RegularGuest.Configure(
                "guest_reg",
                GuestClientType.Regular,
                new[] { Order },
                new[] { "skin_reg" },
                Array.Empty<string>(),
                new[] { "leave_key" });

            StoryGuest = CreateSO<GuestAsset>();
            StoryGuest.Configure(
                "guest_story",
                GuestClientType.Story,
                new[] { Order },
                new[] { "skin_story" },
                Array.Empty<string>(),
                new[] { "leave_key" });

            ScriptedGuest = CreateSO<GuestAsset>();
            ScriptedGuest.Configure(
                "guest_scripted",
                GuestClientType.Scripted,
                new[] { Order },
                new[] { "skin_scripted" },
                Array.Empty<string>(),
                new[] { "leave_key" });

            GuestCatalog = CreateSO<GuestCatalog>();
            GuestCatalog.Configure(new[] { RegularGuest, StoryGuest, ScriptedGuest });

            Day1 = CreateSO<ShopDayConfig>();
            Day1.Configure("day_1", "", Array.Empty<FixedVisitSlot>(), 1, 1);

            Day2 = CreateSO<ShopDayConfig>();
            Day2.Configure("day_2", "", Array.Empty<FixedVisitSlot>(), 1, 1);

            Biome = CreateSO<BiomeConfig>();
            Biome.Configure("biome_1", new[] { "guest_reg" }, new[] { Day1, Day2 }, biomeServiceTimeSeconds);

            Campaign = CreateSO<CampaignConfig>();
            Campaign.Configure(
                new[] { Biome },
                "refuse_flag",
                moodMax: 100,
                wrongChoiceMoodPenalty: 25,
                priorityRewardMultiplier: 2f,
                fallbackLeaveScenes: Array.Empty<string>(),
                fallbackLeaveTextKeys: new[] { "fallback_leave" },
                disableTimerForStoryGuests: true,
                minServiceTimeSeconds: 5f,
                maxTimerTickDeltaSeconds: 0.25f);
        }

        /// <summary>
        /// Создаёт и регистрирует временный ScriptableObject для последующей очистки.
        /// </summary>
        public T CreateSO<T>() where T : ScriptableObject
        {
            var obj = ScriptableObject.CreateInstance<T>();
            _created.Add(obj);
            return obj;
        }

        /// <summary>
        /// Уничтожает все созданные в памяти ScriptableObject.
        /// </summary>
        public void Dispose()
        {
            for (var index = 0; index < _created.Count; index++)
                if (_created[index] != null)
                    UnityEngine.Object.DestroyImmediate(_created[index]);

            _created.Clear();
        }

        /// <summary>
        /// Записывает приватное сериализуемое поле объекта (только для создания тестовых фикстур).
        /// </summary>
        public static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);

            if (field == null)
                throw new MissingFieldException(target.GetType().Name, fieldName);

            field.SetValue(target, value);
        }
    }

    /// <summary>
    /// Управляемый тестовый источник модификаторов для проверки Inv-1.
    /// </summary>
    internal sealed class TestModifierSource : IVisitModifierSource
    {
        /// <summary>
        /// Записи модификаторов, отдаваемые этим источником.
        /// </summary>
        private readonly List<ModifierEntry> _entries;

        /// <summary>
        /// Последний полученный контекст визита.
        /// </summary>
        public VisitModifierContext LastContext { get; private set; }

        /// <summary>
        /// Сколько раз был вызван сбор модификаторов.
        /// </summary>
        public int CollectCount { get; private set; }

        /// <summary>
        /// Создаёт источник с заданным набором записей.
        /// </summary>
        public TestModifierSource(params ModifierEntry[] entries)
        {
            _entries = new List<ModifierEntry>(entries);
        }

        /// <summary>
        /// Переносит записи источника в целевой список и запоминает контекст.
        /// </summary>
        public void CollectModifiers(in VisitModifierContext context, List<ModifierEntry> target)
        {
            CollectCount++;
            LastContext = context;

            for (var index = 0; index < _entries.Count; index++)
                target.Add(_entries[index]);
        }
    }

    /// <summary>
    /// Тестовое хранилище сохранений в памяти.
    /// </summary>
    internal sealed class Node04MemoryStorage : IPlayerStateStorage
    {
        /// <summary>
        /// Снимок автосохранения.
        /// </summary>
        private PlayerStateSnapshot _autosave;

        /// <summary>
        /// Проверяет наличие автосохранения.
        /// </summary>
        public Awaitable<bool> HasAutosaveAsync() => Completed(_autosave != null);

        /// <summary>
        /// Читает автосохранение.
        /// </summary>
        public Awaitable<PlayerStateRead> ReadAutosaveAsync() => Completed(
            _autosave != null
                ? PlayerStateRead.Ok(_autosave)
                : PlayerStateRead.Missing());

        /// <summary>
        /// Записывает автосохранение.
        /// </summary>
        public Awaitable<bool> WriteAutosaveAsync(PlayerStateSnapshot snapshot)
        {
            _autosave = snapshot;
            return Completed(true);
        }

        /// <summary>
        /// Читает точку начала финального дня.
        /// </summary>
        public Awaitable<PlayerStateRead> ReadFinalDayStartAsync() =>
            Completed(PlayerStateRead.Missing());

        /// <summary>
        /// Пишет точку начала финального дня.
        /// </summary>
        public Awaitable<bool> WriteFinalDayStartAsync(PlayerStateSnapshot snapshot) => Completed(true);

        /// <summary>
        /// Читает контрольную точку.
        /// </summary>
        public Awaitable<PlayerStateRead> ReadCheckpointAsync(string checkpointId) =>
            Completed(PlayerStateRead.Missing());

        /// <summary>
        /// Пишет контрольную точку.
        /// </summary>
        public Awaitable<bool> WriteCheckpointAsync(string checkpointId, PlayerStateSnapshot snapshot) => Completed(true);

        /// <summary>
        /// Удаляет контрольную точку.
        /// </summary>
        public Awaitable<bool> DeleteCheckpointAsync(string checkpointId) => Completed(true);

        /// <summary>
        /// Очищает все сохранения.
        /// </summary>
        public Awaitable<bool> ClearAllAsync()
        {
            _autosave = null;
            return Completed(true);
        }

        /// <summary>
        /// Возвращает завершённый Awaitable со значением.
        /// </summary>
        private static Awaitable<T> Completed<T>(T value)
        {
            var source = new AwaitableCompletionSource<T>();
            source.SetResult(value);
            return source.Awaitable;
        }
    }

    /// <summary>
    /// Управляемый тестовый проигрыватель сцен для проверки прерывания диалога по таймауту (Inv-5).
    /// </summary>
    internal sealed class ControllableScenePlayer : IScenePlayer
    {
        /// <summary>
        /// Буфер переменных сценария.
        /// </summary>
        private readonly Dictionary<string, SceneVariable> _variables = new Dictionary<string, SceneVariable>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Текущее ожидание активной сцены.
        /// </summary>
        private AwaitableCompletionSource<bool> _activeScene;

        /// <summary>
        /// Нужно ли удерживать сцену открытой до явного завершения или прерывания.
        /// </summary>
        public bool HoldSceneOpen { get; set; } = true;

        /// <summary>
        /// Сколько раз вызывался StopAndHideAsync.
        /// </summary>
        public int StopAndHideCount { get; private set; }

        /// <summary>
        /// Сколько раз вызывался Reset.
        /// </summary>
        public int ResetCount { get; private set; }

        /// <summary>
        /// Последняя запущенная сцена.
        /// </summary>
        public string LastPlayedScene { get; private set; }

        /// <summary>
        /// Запускает сцену: при HoldSceneOpen ждёт явного завершения или StopAndHideAsync.
        /// </summary>
        public Awaitable<bool> Play(string scene)
        {
            LastPlayedScene = scene;
            var source = new AwaitableCompletionSource<bool>();

            if (!HoldSceneOpen)
            {
                source.SetResult(true);
                return source.Awaitable;
            }

            _activeScene = source;
            return source.Awaitable;
        }

        /// <summary>
        /// Завершает активную сцену с указанным флагом.
        /// </summary>
        public void CompleteActiveScene(bool completed)
        {
            var active = _activeScene;
            _activeScene = null;
            active?.TrySetResult(completed);
        }

        /// <summary>
        /// Обрывает сцену.
        /// </summary>
        public void Stop()
        {
            CompleteActiveScene(false);
        }

        /// <summary>
        /// Прерывает сцену и прячет актёров БЕЗ сброса переменных сценария (Inv-5).
        /// </summary>
        public Awaitable StopAndHideAsync()
        {
            StopAndHideCount++;
            CompleteActiveScene(false);
            var done = new AwaitableCompletionSource();
            done.SetResult();
            return done.Awaitable;
        }

        /// <summary>
        /// Придерживает сцену.
        /// </summary>
        public void Hold(bool hold)
        {
        }

        /// <summary>
        /// Сбрасывает состояние и очищает переменные сценария.
        /// </summary>
        public Awaitable Reset()
        {
            ResetCount++;
            _variables.Clear();
            CompleteActiveScene(false);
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
        /// Возвращает снимок всех переменных.
        /// </summary>
        public IReadOnlyList<SceneVariable> TakeVariables() => new List<SceneVariable>(_variables.Values);

        /// <summary>
        /// Восстанавливает переменные.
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
    /// Управляемая заглушка крафта для проверки отмены по таймауту (Inv-6) и проброса CraftRequest.
    /// </summary>
    internal sealed class ControllableCraftMode : ICraftMode
    {
        /// <summary>
        /// Ожидание результата крафта.
        /// </summary>
        private AwaitableCompletionSource<CraftResult> _pending;

        /// <summary>
        /// Последний полученный запрос крафта.
        /// </summary>
        public CraftRequest LastRequest { get; private set; }

        /// <summary>
        /// Была ли отменена последняя операция крафта.
        /// </summary>
        public bool WasCancelled { get; private set; }

        /// <summary>
        /// Запускает крафт и ждёт либо ручного завершения, либо отмены токена.
        /// </summary>
        public async Awaitable<CraftResult> Run(CraftRequest request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            WasCancelled = false;
            _pending = new AwaitableCompletionSource<CraftResult>();

            using (cancellationToken.Register(() =>
            {
                WasCancelled = true;
                _pending.TrySetResult(new CraftResult(CraftOutcomeKind.Cancelled));
            }))
            {
                return await _pending.Awaitable;
            }
        }

        /// <summary>
        /// Завершает ожидающий крафт с заданным результатом.
        /// </summary>
        public void Finish(CraftResult result)
        {
            _pending?.TrySetResult(result);
        }
    }
}
