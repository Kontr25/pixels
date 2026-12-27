using System;
using System.Threading;
using Game.Appearance;
using Game.Economy;
using Game.Host;
using Game.Ids;
using Game.Shop;
using Game.ShopView;
using StarterKit.UI;
using UnityEngine;

namespace Game.Entry
{
    /// <summary>Конструкторы игрового режима и лабораторий с общей инициализацией.</summary>
    public sealed partial class ShopDayController
    {
        /// <summary>
        /// Создаёт контроллер кампании со стандартным аддитивным загрузчиком сцены и заглушкой крафта.
        /// </summary>
        public ShopDayController(
            GameHost host,
            IdCatalog idCatalog,
            GuestCatalog guestCatalog,
            CampaignConfig campaignConfig,
            IngredientCatalog ingredientCatalog,
            EconomyConfig economyConfig,
            HorneyAppearanceCatalog appearanceCatalog,
            BiomeLookCatalog biomeLooks,
            GuestLookCatalog guestLooks,
            ProductLookCatalog productLooks,
            ProductVariantLookCatalog variantLooks,
            IngredientLookCatalog ingredientLooks,
            HorneySkinLookCatalog horneySkinLooks,
            HorneyOutfitLookCatalog horneyOutfitLooks,
            string shopDaySceneName,
            ErrorDialog errorDialog = null,
            string errorSaveUnreadableKey = null,
            string errorContentInvalidKey = null,
            string errorSaveClearFailedKey = null,
            string errorSaveFailedKey = null,
            ConfirmDialog confirmDialog = null,
            string retryFinalDayKey = null,
            string errorSavesBlockedKey = null,
            Func<string, string> dialogText = null,
            Action<bool> setBusy = null)
            : this(
                host,
                idCatalog,
                guestCatalog,
                campaignConfig,
                ingredientCatalog,
                economyConfig,
                appearanceCatalog,
                new ShopLookCatalogs(
                    biomeLooks,
                    guestLooks,
                    productLooks,
                    variantLooks,
                    ingredientLooks,
                    horneySkinLooks,
                    horneyOutfitLooks),
                true, null, null, null, null,
                errorDialog, errorSaveUnreadableKey, errorContentInvalidKey, errorSaveClearFailedKey,
                errorSaveFailedKey, new ShopSceneLoader(shopDaySceneName), confirmDialog, retryFinalDayKey,
                errorSavesBlockedKey, dialogText, setBusy)
        {
        }

        /// <summary>
        /// Создаёт контроллер кампании без подсистемы внешности Хорни (совместимость со стендами узлов 03–04).
        /// </summary>
        public ShopDayController(
            GameHost host,
            IdCatalog idCatalog,
            GuestCatalog guestCatalog,
            CampaignConfig campaignConfig,
            IngredientCatalog ingredientCatalog,
            EconomyConfig economyConfig,
            BiomeLookCatalog biomeLooks,
            GuestLookCatalog guestLooks,
            ProductLookCatalog productLooks,
            ProductVariantLookCatalog variantLooks,
            IngredientLookCatalog ingredientLooks,
            Func<CancellationToken, Awaitable<ShopDayView>> loadView,
            Func<Awaitable> unloadView,
            Func<ShopDayView, ICraftMode> craftModeFactory,
            System.Random random = null,
            ErrorDialog errorDialog = null,
            string errorSaveUnreadableKey = null,
            string errorContentInvalidKey = null,
            string errorSaveClearFailedKey = null,
            string errorSaveFailedKey = null)
            : this(
                host,
                idCatalog,
                guestCatalog,
                campaignConfig,
                ingredientCatalog,
                economyConfig,
                appearanceCatalog: null,
                new ShopLookCatalogs(
                    biomeLooks,
                    guestLooks,
                    productLooks,
                    variantLooks,
                    ingredientLooks,
                    horneySkins: null,
                    horneyOutfits: null),
                appearanceEnabled: false,
                loadView,
                unloadView,
                craftModeFactory,
                random,
                errorDialog,
                errorSaveUnreadableKey,
                errorContentInvalidKey,
                errorSaveClearFailedKey,
                errorSaveFailedKey)
        {
        }

        /// <summary>
        /// Создаёт контроллер кампании с настраиваемыми загрузчиком экрана и фабрикой крафта (для автопроверок).
        /// </summary>
        public ShopDayController(
            GameHost host,
            IdCatalog idCatalog,
            GuestCatalog guestCatalog,
            CampaignConfig campaignConfig,
            IngredientCatalog ingredientCatalog,
            EconomyConfig economyConfig,
            HorneyAppearanceCatalog appearanceCatalog,
            BiomeLookCatalog biomeLooks,
            GuestLookCatalog guestLooks,
            ProductLookCatalog productLooks,
            ProductVariantLookCatalog variantLooks,
            IngredientLookCatalog ingredientLooks,
            HorneySkinLookCatalog horneySkinLooks,
            HorneyOutfitLookCatalog horneyOutfitLooks,
            Func<CancellationToken, Awaitable<ShopDayView>> loadView,
            Func<Awaitable> unloadView,
            Func<ShopDayView, ICraftMode> craftModeFactory,
            System.Random random = null,
            ErrorDialog errorDialog = null,
            string errorSaveUnreadableKey = null,
            string errorContentInvalidKey = null,
            string errorSaveClearFailedKey = null,
            string errorSaveFailedKey = null)
            : this(
                host,
                idCatalog,
                guestCatalog,
                campaignConfig,
                ingredientCatalog,
                economyConfig,
                appearanceCatalog,
                new ShopLookCatalogs(
                    biomeLooks,
                    guestLooks,
                    productLooks,
                    variantLooks,
                    ingredientLooks,
                    horneySkinLooks,
                    horneyOutfitLooks),
                appearanceEnabled: true,
                loadView,
                unloadView,
                craftModeFactory,
                random,
                errorDialog,
                errorSaveUnreadableKey,
                errorContentInvalidKey,
                errorSaveClearFailedKey,
                errorSaveFailedKey)
        {
        }

        /// <summary>
        /// Внутренний конструктор инициализации контроллера кампании и всех его подконтроллеров.
        /// </summary>
        private ShopDayController(
            GameHost host,
            IdCatalog idCatalog,
            GuestCatalog guestCatalog,
            CampaignConfig campaignConfig,
            IngredientCatalog ingredientCatalog,
            EconomyConfig economyConfig,
            HorneyAppearanceCatalog appearanceCatalog,
            ShopLookCatalogs looks,
            bool appearanceEnabled,
            Func<CancellationToken, Awaitable<ShopDayView>> loadView,
            Func<Awaitable> unloadView,
            Func<ShopDayView, ICraftMode> craftModeFactory,
            System.Random random,
            ErrorDialog errorDialog,
            string errorSaveUnreadableKey,
            string errorContentInvalidKey,
            string errorSaveClearFailedKey,
            string errorSaveFailedKey,
            ShopSceneLoader loader = null,
            ConfirmDialog confirmDialog = null,
            string retryFinalDayKey = null,
            string errorSavesBlockedKey = null,
            Func<string, string> dialogText = null,
            Action<bool> setBusy = null)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _campaignConfig = campaignConfig;
            _looks = looks;
            if (loader != null)
            {
                loadView = loader.LoadAsync;
                unloadView = loader.UnloadAsync;
            }

            _loadView = loadView ?? throw new ArgumentNullException(nameof(loadView));
            _unloadView = unloadView ?? throw new ArgumentNullException(nameof(unloadView));
            var dialogs = new ShopDayDialogs(host, errorDialog, errorSaveUnreadableKey, errorContentInvalidKey,
                errorSaveClearFailedKey, errorSaveFailedKey, confirmDialog, retryFinalDayKey, errorSavesBlockedKey, dialogText);
            _parts = new ShopDayComposition(host, idCatalog, guestCatalog, campaignConfig, ingredientCatalog,
                economyConfig, appearanceCatalog, looks, appearanceEnabled, craftModeFactory, random, dialogs, setBusy);

            if (Wardrobe != null)
                Wardrobe.AppearanceChanged += OnHorneyAppearanceChanged;

            _host.NewGameRequested += OnNewGameRequested;
            _host.ContinueRequested += OnContinueRequested;
            _host.RollbackRequested += OnRollbackRequested;
            _host.ExitRequested += OnExitRequested;
            _host.PauseChanged += OnPauseChanged;
        }
    }
}
