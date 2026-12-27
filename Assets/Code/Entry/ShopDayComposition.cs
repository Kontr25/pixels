using System;
using Game.Appearance;
using Game.Economy;
using Game.Host;
using Game.Ids;
using Game.Modifiers;
using Game.Shop;
using Game.ShopView;

namespace Game.Entry
{
    /// <summary>Собирает и освобождает связанные части режима магазина.</summary>
    internal sealed class ShopDayComposition : IDisposable
    {
        /// <summary>Проверка конфигурации перед входом.</summary>
        public ShopCampaignValidation Validation { get; }

        /// <summary>Цикл кампании для подключённого экрана.</summary>
        public ShopCampaignController Campaign { get; }

        /// <summary>Сообщения режима.</summary>
        public ShopDayDialogs Dialogs { get; }

        /// <summary>Блокировка ввода при переходах.</summary>
        private readonly ShopBusyController _busy;

        /// <summary>Магазин ресурсов.</summary>
        public ResourceShopController ResourceShop { get; }

        /// <summary>Необязательный гардероб.</summary>
        public WardrobeController Wardrobe { get; }

        /// <summary>Реестр, используемый обслуживанием и стендами.</summary>
        public VisitModifierRegistry VisitModifiers { get; } = new VisitModifierRegistry();

        /// <summary>Создаёт исполнителей с общим генератором случайных чисел и связывает окна.</summary>
        public ShopDayComposition(
            GameHost host, IdCatalog ids, GuestCatalog guests, CampaignConfig campaign,
            IngredientCatalog ingredients, EconomyConfig economy, HorneyAppearanceCatalog appearance,
            ShopLookCatalogs looks, bool appearanceEnabled, Func<ShopDayView, ICraftMode> craftModeFactory,
            System.Random random, ShopDayDialogs dialogs, Action<bool> setBusy)
        {
            var rng = random ?? new System.Random();
            Dialogs = dialogs;
            Validation = new ShopCampaignValidation(ids, guests, campaign, ingredients, economy,
                appearance, looks, appearanceEnabled, dialogs);
            VisitModifiers.Register(new GuestSkinModifierSource(guests));
            VisitModifiers.Register(new HorneyAppearanceModifierSource(appearance));
            VisitModifiers.Register(new GuestPreferenceModifierSource(campaign, guests));

            ResourceShop = new ResourceShopController(host, ingredients, economy);
            if (appearanceEnabled)
            {
                Wardrobe = new WardrobeController(host, appearance);
                ResourceShop.Opening += Wardrobe.Close;
                Wardrobe.Opening += ResourceShop.Close;
            }

            _busy = new ShopBusyController(host, setBusy);
            var service = new ServiceController(host, ingredients, economy, looks.Ingredients,
                ResourceShop, rng, VisitModifiers, Wardrobe);
            var preparer = new ShopCampaignDayPreparer(host, campaign != null ? campaign.Biomes : null, guests, rng);
            var interaction = new ShopDayInteraction(host, ResourceShop, Wardrobe);
            var finalDay = new ShopFinalDayController(host, _busy, dialogs);
            var visits = new ShopVisitLoop(host, campaign, interaction, finalDay, service);
            var flow = new ShopDayFlow(host, campaign, Wardrobe, finalDay, interaction, dialogs, visits);
            Campaign = new ShopCampaignController(host, campaign, Wardrobe, _busy, interaction, preparer, flow,
                craftModeFactory ?? (view => new StubCraftMode(view, economy, rng)));
        }

        /// <summary>Разрывает связи окон и освобождает подписчиков режима.</summary>
        public void Dispose()
        {
            if (Wardrobe != null)
            {
                ResourceShop.Opening -= Wardrobe.Close;
                Wardrobe.Opening -= ResourceShop.Close;
                Wardrobe.Dispose();
            }

            ResourceShop.Dispose();
            Dialogs.Dispose();
            _busy.Dispose();
        }
    }
}
