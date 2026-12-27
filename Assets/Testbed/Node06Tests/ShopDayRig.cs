using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using Game.Appearance;
using Game.Economy;
using Game.Entry;
using Game.Host;
using Game.Shop;
using Game.ShopView;
using NUnit.Framework;
using StarterKit.UI;
using TMPro;
using UnityEngine;
using static Game.Node06.Tests.Node06Fixture;

namespace Game.Node06.Tests
{
    /// <summary>Запускает настоящий режим на тестовой кампании с синхронным вводом и хранилищем в памяти.</summary>
    internal sealed class ShopDayRig : IDisposable
    {
        /// <summary>Только закрытые поля экземпляра.</summary>
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;

        /// <summary>Временные конфиги.</summary>
        public readonly Node06Fixture Fixture = new Node06Fixture();

        /// <summary>Настроенная кампания.</summary>
        public readonly FullCampaignBundle Data;

        /// <summary>Хранилище без обращения к диску.</summary>
        public readonly MemoryPlayerStateStorage Storage = new MemoryPlayerStateStorage();

        /// <summary>Прогресс, подключённый к хозяину до чтения.</summary>
        public readonly ProgressionSection Progress = new ProgressionSection();

        /// <summary>Склад игрока.</summary>
        public readonly InventorySection Inventory;

        /// <summary>Хозяин тестового прохождения.</summary>
        public readonly GameHost Host;

        /// <summary>Экран, общий для последовательных входов.</summary>
        public readonly ShopDayView View;

        /// <summary>Панель для проверки подписок.</summary>
        public readonly ShopHudView Hud;

        /// <summary>Число монет на экране.</summary>
        public readonly TMP_Text Coins;

        /// <summary>Похоть на экране.</summary>
        public readonly TMP_Text Lust;

        /// <summary>Текущий номер гостя.</summary>
        public readonly TMP_Text Counter;

        /// <summary>Изменения видимости блокировки.</summary>
        public readonly List<bool> Busy = new List<bool>();

        /// <summary>Созданный контроллер.</summary>
        public ShopDayController Controller { get; private set; }

        /// <summary>Число запросов экрана.</summary>
        public int Loads { get; private set; }

        /// <summary>Число освобождений сцены.</summary>
        public int Unloads { get; private set; }

        /// <summary>Число запусков подставленной фабрики.</summary>
        public int Crafts { get; private set; }

        /// <summary>Подмена результата загрузки при проверке сбоев.</summary>
        public Func<CancellationToken, Awaitable<ShopDayView>> LoadOverride;

        /// <summary>Создаёт временные объекты без сцены магазина и без обращения к сохранениям игрока.</summary>
        public ShopDayRig(int count = 1, bool hud = true, string autosave = null)
        {
            Data = Fixture.BuildValidCampaignBundle();
            Data.Day.Configure("day_01", "", Array.Empty<FixedVisitSlot>(), count, count);
            Inventory = new InventorySection(Data.EconomyConfig.CreateStartingSnapshot());
            Storage.AutosaveJson = autosave;
            Host = new GameHost(new MemoryScenePlayer(), Data.StartingData, Storage, new ShopNoRepeatSection(),
                Progress, Inventory, new WardrobeSection(Data.AppearanceCatalog.CreateStartingSnapshot()));
            View = new GameObject("Экран теста").AddComponent<ShopDayView>();
            AttachPanels(View);
            Hud = View.gameObject.AddComponent<ShopHudView>();
            Coins = Label("_coinsValueText");
            Lust = Label("_lustValueText");
            Counter = Label("_guestCounterText");
            if (hud)
                SetField(View, "_hud", Hud);
        }

        /// <summary>Проверяет все варианты конструктора, оставляя вход через публичные команды хозяина.</summary>
        public void Connect(bool game = false, bool wardrobe = true, ConfirmDialog confirm = null)
        {
            var b = Data;
            if (game)
            {
                Controller = new ShopDayController(Host, b.IdCatalog, b.GuestCatalog, b.Campaign,
                    b.IngredientCatalog, b.EconomyConfig, b.AppearanceCatalog, b.BiomeLooks, b.GuestLooks,
                    b.ProductLooks, b.VariantLooks, b.IngredientLooks, b.HorneySkinLooks, b.HorneyOutfitLooks,
                    "test", confirmDialog: confirm, retryFinalDayKey: "retry", dialogText: key => key, setBusy: Busy.Add);
                SetField(Controller, "_loadView", (Func<CancellationToken, Awaitable<ShopDayView>>)Load);
                SetField(Controller, "_unloadView", (Func<Awaitable>)Unload);
            }
            else if (wardrobe)
            {
                Controller = new ShopDayController(Host, b.IdCatalog, b.GuestCatalog, b.Campaign,
                    b.IngredientCatalog, b.EconomyConfig, b.AppearanceCatalog, b.BiomeLooks, b.GuestLooks,
                    b.ProductLooks, b.VariantLooks, b.IngredientLooks, b.HorneySkinLooks, b.HorneyOutfitLooks,
                    Load, Unload, Craft, new System.Random(5));
            }
            else
            {
                Controller = new ShopDayController(Host, b.IdCatalog, b.GuestCatalog, b.Campaign,
                    b.IngredientCatalog, b.EconomyConfig, b.BiomeLooks, b.GuestLooks, b.ProductLooks,
                    b.VariantLooks, b.IngredientLooks, Load, Unload, Craft, new System.Random(5));
            }
        }

        /// <summary>Добавляет второй день и следующий биом с одним днём.</summary>
        public void ExtendCampaign()
        {
            var second = Fixture.CreateAsset<ShopDayConfig>();
            var third = Fixture.CreateAsset<ShopDayConfig>();
            second.Configure("day_02", "morning", Array.Empty<FixedVisitSlot>(), 1, 1);
            third.Configure("day_03", "", Array.Empty<FixedVisitSlot>(), 1, 1);
            Data.Biome.Configure("biome_01", new[] { "g_orc" }, new[] { Data.Day, second }, 30f);
            var next = Fixture.CreateAsset<BiomeConfig>();
            next.Configure("biome_02", new[] { "g_orc" }, new[] { third }, 30f);
            SetField(Data.Campaign, "_biomes", new List<BiomeConfig> { Data.Biome, next });
            SetField(Data.IdCatalog.FindCategory("Days"), "_ids", new List<string> { "day_01", "day_02", "day_03" });
            SetField(Data.IdCatalog.FindCategory("Biomes"), "_ids", new List<string> { "biome_01", "biome_02" });
            var look = new BiomeLookEntry();
            SetField(look, "_biomeId", "biome_02");
            SetField(look, "_displayNameKey", "second");
            ((List<BiomeLookEntry>)Read(Data.BiomeLooks, "_biomes")).Add(look);
        }

        /// <summary>Читает закрытое поле без изменения контракта игры.</summary>
        public static object Read(object target, string field) =>
            target.GetType().GetField(field, Fields).GetValue(target);

        /// <summary>Назначает настоящие источники ввода без загрузки сцены.</summary>
        public static void AttachPanels(ShopDayView view)
        {
            SetField(view, "_dialogStub", view.gameObject.AddComponent<DialogStubPanelView>());
            SetField(view, "_hypothesisPanel", view.gameObject.AddComponent<HypothesisPanelView>());
            SetField(view, "_productPanel", view.gameObject.AddComponent<ProductPanelView>());
            SetField(view, "_craftStub", view.gameObject.AddComponent<CraftStubPanelView>());
            SetField(view, "_reactionStub", view.gameObject.AddComponent<ReactionStubPanelView>());
            SetField(view, "_dayEndPanel", view.gameObject.AddComponent<DayEndPanelView>());
        }

        /// <summary>Находит событие на панели текущей фазы.</summary>
        private Delegate Input(string name)
        {
            switch (name)
            {
                case "DialogContinueClicked": return (Delegate)Read(View.DialogStub, nameof(View.DialogStub.ContinueToHypothesesClicked));
                case "DialogRefuseClicked": return (Delegate)Read(View.DialogStub, nameof(View.DialogStub.RefuseClicked));
                case "HypothesisSlotClicked": return (Delegate)Read(View.HypothesisPanel, nameof(View.HypothesisPanel.SlotClicked));
                case "HypothesisConfirmClicked": return (Delegate)Read(View.HypothesisPanel, nameof(View.HypothesisPanel.ConfirmClicked));
                case "ProductSlotClicked": return (Delegate)Read(View.ProductPanel, nameof(View.ProductPanel.SlotClicked));
                case "ReleaseGuestClicked": return (Delegate)Read(View.ProductPanel, nameof(View.ProductPanel.ReleaseGuestClicked));
                case "CraftSucceedClicked": return (Delegate)Read(View.CraftStub, nameof(View.CraftStub.SucceedClicked));
                case "CraftFailClicked": return (Delegate)Read(View.CraftStub, nameof(View.CraftStub.FailClicked));
                case "ReactionContinueClicked": return (Delegate)Read(View.ReactionStub, nameof(View.ReactionStub.ContinueClicked));
                case "ContinueNextDayClicked": return (Delegate)Read(View.DayEndPanel, nameof(View.DayEndPanel.ContinueNextDayClicked));
                case "ExitToMenuClicked": return (Delegate)Read(View.DayEndPanel, nameof(View.DayEndPanel.ExitToMenuClicked));
                default: return (Delegate)Read(View, name);
            }
        }

        /// <summary>Считает подписки на событие ввода.</summary>
        public int Listeners(string name) => Input(name)?.GetInvocationList().Length ?? 0;

        /// <summary>Подаёт одно действие, проверяя отсутствие второго цикла.</summary>
        public void Click(string name, params object[] args)
        {
            Assert.AreEqual(1, Listeners(name), name);
            Input(name).DynamicInvoke(args);
        }

        /// <summary>Доводит один визит от приглашения до подтверждения реакции.</summary>
        public void Serve()
        {
            Click(nameof(View.NextGuestClicked));
            Click("DialogContinueClicked");
            Click("HypothesisSlotClicked", 0);
            Click("HypothesisConfirmClicked");
            Click("ProductSlotClicked", 0);
            Click("CraftSucceedClicked");
            Click("ReactionContinueClicked");
        }

        /// <summary>Освобождает временный экран и подписчиков.</summary>
        public void Dispose()
        {
            Controller?.Dispose();
            Host.Dispose();
            UnityEngine.Object.DestroyImmediate(View.gameObject);
            Fixture.Dispose();
        }

        /// <summary>Подключает текстовую метку к верхней панели.</summary>
        private TMP_Text Label(string field)
        {
            var label = new GameObject(field, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            label.transform.SetParent(View.transform, false);
            SetField(Hud, field, label);
            return label;
        }

        /// <summary>Возвращает экран без загрузки сцены.</summary>
        private Awaitable<ShopDayView> Load(CancellationToken token)
        {
            Loads++;
            if (LoadOverride != null)
                return LoadOverride(token);
            var source = new AwaitableCompletionSource<ShopDayView>();
            source.SetResult(View);
            return source.Awaitable;
        }

        /// <summary>Фиксирует выгрузку без уничтожения экрана стенда.</summary>
        private Awaitable Unload()
        {
            Unloads++;
            var source = new AwaitableCompletionSource();
            source.SetResult();
            return source.Awaitable;
        }

        /// <summary>Подставляет штатный режим крафта со стабильной случайностью.</summary>
        private ICraftMode Craft(ShopDayView view)
        {
            Crafts++;
            return new StubCraftMode(view, Data.EconomyConfig, new System.Random(2));
        }
    }
}
