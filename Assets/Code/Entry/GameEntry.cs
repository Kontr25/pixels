using System;
using System.IO;
using Game.Appearance;
using Game.Economy;
using Game.Host;
using Game.Ids;
using Game.MainMenu;
using Game.Novel;
using Game.Player;
using Game.Shop;
using Game.ShopView;
using StarterKit.UI;
using UnityEngine;

namespace Game.Entry
{
    /// <summary>
    /// Точка сборки и запуска игры на стартовой сцене: ждёт подъёма Naninovel, собирает носитель сохранений
    /// и хозяина игры, подключает разделы игрока и связывает хозяина с контроллерами меню, паузы и кампании.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameEntry : MonoBehaviour
    {
        /// <summary>
        /// Справочник идентификаторов проекта.
        /// </summary>
        [SerializeField] private IdCatalog _idCatalog;

        /// <summary>
        /// Стартовые валюты игрока для новой игры.
        /// </summary>
        [SerializeField] private PlayerStartingDataAsset _startingData;

        /// <summary>
        /// Реестр типов гостей магазина.
        /// </summary>
        [SerializeField] private GuestCatalog _guestCatalog;

        /// <summary>
        /// Корневой конфиг кампании (биомы, дни и общие правила обслуживания).
        /// </summary>
        [SerializeField] private CampaignConfig _campaignConfig;

        /// <summary>
        /// Справочник ингредиентов экономики.
        /// </summary>
        [SerializeField] private IngredientCatalog _ingredientCatalog;

        /// <summary>
        /// Конфиг экономики (стартовый склад, курсы обмена валют и правило расхода при провале крафта).
        /// </summary>
        [SerializeField] private EconomyConfig _economyConfig;

        /// <summary>
        /// Каталог скинов и аутфитов Хорни в правилах.
        /// </summary>
        [SerializeField] private HorneyAppearanceCatalog _horneyAppearanceCatalog;

        /// <summary>
        /// Каталог внешнего вида и названий биомов.
        /// </summary>
        [SerializeField] private BiomeLookCatalog _biomeLooks;

        /// <summary>
        /// Каталог внешности и имён гостей.
        /// </summary>
        [SerializeField] private GuestLookCatalog _guestLooks;

        /// <summary>
        /// Каталог внешности и подсказок товаров.
        /// </summary>
        [SerializeField] private ProductLookCatalog _productLooks;

        /// <summary>
        /// Каталог внешности и подсказок визуальных вариантов товаров.
        /// </summary>
        [SerializeField] private ProductVariantLookCatalog _productVariantLooks;

        /// <summary>
        /// Каталог внешности и подсказок ингредиентов.
        /// </summary>
        [SerializeField] private IngredientLookCatalog _ingredientLooks;

        /// <summary>
        /// Каталог внешнего вида и подсказок скинов Хорни.
        /// </summary>
        [SerializeField] private HorneySkinLookCatalog _horneySkinLooks;

        /// <summary>
        /// Каталог внешнего вида и подсказок аутфитов Хорни.
        /// </summary>
        [SerializeField] private HorneyOutfitLookCatalog _horneyOutfitLooks;

        /// <summary>
        /// Имя аддитивной сцены рабочего дня магазина в Build Settings.
        /// </summary>
        [SerializeField] private string _shopDaySceneName;

        /// <summary>
        /// Окно главного меню.
        /// </summary>
        [SerializeField] private MainMenuView _mainMenu;

        /// <summary>
        /// Окно паузы.
        /// </summary>
        [SerializeField] private PauseView _pause;

        /// <summary>
        /// Окно подтверждения перезаписи сохранения при начале новой игры.
        /// </summary>
        [SerializeField] private ConfirmDialog _confirmDialog;

        /// <summary>
        /// Окно сообщения об ошибке загрузки сохранения или проверки контента.
        /// </summary>
        [SerializeField] private ErrorDialog _errorDialog;

        /// <summary>
        /// Слушатель Escape.
        /// </summary>
        [SerializeField] private EscapeListener _escape;

        /// <summary>
        /// Имя подпапки сохранений внутри <see cref="Application.persistentDataPath"/>.
        /// </summary>
        [SerializeField] private string _savesFolderName = "Saves";

        /// <summary>
        /// Число попыток подмены файла при кратковременной блокировке системой.
        /// </summary>
        [SerializeField, Min(1)] private int _saveWriteAttempts = 5;

        /// <summary>
        /// Пауза между попытками подмены файла в миллисекундах.
        /// </summary>
        [SerializeField, Min(0)] private int _saveRetryPauseMilliseconds = 40;

        /// <summary>
        /// Ключ локализации вопроса подтверждения начала новой игры.
        /// </summary>
        [SerializeField] private string _confirmNewGameKey = "ui_confirm_new_game";

        /// <summary>
        /// Ключ локализации ошибки повреждённого файла сохранения.
        /// </summary>
        [SerializeField] private string _errorSaveUnreadableKey = "ui_error_save_unreadable";

        /// <summary>
        /// Ключ локализации ошибки конфигурации контента.
        /// </summary>
        [SerializeField] private string _errorContentInvalidKey = "ui_error_content_invalid";

        /// <summary>
        /// Ключ локализации ошибки очистки старых файлов сохранений при старте новой игры.
        /// </summary>
        [SerializeField] private string _errorSaveClearFailedKey = "ui_error_save_clear_failed";

        /// <summary>
        /// Проигрыватель сцен новеллы.
        /// </summary>
        private NovelScenePlayer _scenePlayer;

        /// <summary>
        /// Контроллер главного меню.
        /// </summary>
        private MainMenuController _mainMenuController;

        /// <summary>
        /// Контроллер паузы.
        /// </summary>
        private PauseController _pauseController;

        /// <summary>
        /// Контроллер кампании и рабочего дня магазина.
        /// </summary>
        private ShopDayController _shopDayController;

        /// <summary>
        /// Собирает игру после инициализации движка новеллы.
        /// </summary>
        private async void Start()
        {
            try
            {
                if (_startingData == null)
                {
                    Debug.LogError("GameEntry: не задан ассет стартовых данных игрока (PlayerStartingDataAsset).", this);
                    return;
                }

                _scenePlayer = await NovelScenePlayer.Create(destroyCancellationToken);
                var savesFolder = Path.Combine(Application.persistentDataPath, _savesFolderName);
                var storage = new FilePlayerStateStorage(savesFolder, _saveWriteAttempts, _saveRetryPauseMilliseconds);
                var host = new GameHost(_scenePlayer, _startingData, storage);
                host.AttachSection(new ShopNoRepeatSection());
                host.AttachSection(new ProgressionSection());
                var startingInventory = _economyConfig != null
                    ? _economyConfig.CreateStartingSnapshot()
                    : new InventorySnapshot();
                host.AttachSection(new InventorySection(startingInventory));
                var startingWardrobe = _horneyAppearanceCatalog != null
                    ? _horneyAppearanceCatalog.CreateStartingSnapshot()
                    : new WardrobeSnapshot();
                host.AttachSection(new WardrobeSection(startingWardrobe));

                _mainMenuController = new MainMenuController(host, _mainMenu, _confirmDialog, _confirmNewGameKey);
                _pauseController = new PauseController(host, _pause, _escape);
                _shopDayController = new ShopDayController(
                    host,
                    _idCatalog,
                    _guestCatalog,
                    _campaignConfig,
                    _ingredientCatalog,
                    _economyConfig,
                    _horneyAppearanceCatalog,
                    _biomeLooks,
                    _guestLooks,
                    _productLooks,
                    _productVariantLooks,
                    _ingredientLooks,
                    _horneySkinLooks,
                    _horneyOutfitLooks,
                    _shopDaySceneName,
                    _errorDialog,
                    _errorSaveUnreadableKey,
                    _errorContentInvalidKey,
                    _errorSaveClearFailedKey);
            }
            catch (OperationCanceledException)
            {
            }
        }

        /// <summary>
        /// Освобождает все контроллеры и снимает подписки.
        /// </summary>
        private void OnDestroy()
        {
            _shopDayController?.Dispose();
            _pauseController?.Dispose();
            _mainMenuController?.Dispose();
            _scenePlayer?.Dispose();
        }
    }
}
