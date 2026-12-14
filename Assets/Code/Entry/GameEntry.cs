using System;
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
    /// Точка сборки и запуска игры на стартовой сцене: ждёт подъёма Naninovel, собирает хозяина игры,
    /// подключает разделы данных игрока и связывает хозяина с контроллерами меню, паузы и рабочего дня магазина.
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
        /// Конфиг рабочего дня магазина.
        /// </summary>
        [SerializeField] private ShopDayConfig _dayConfig;

        /// <summary>
        /// Каталог внешности и имён гостей.
        /// </summary>
        [SerializeField] private GuestLookCatalog _guestLooks;

        /// <summary>
        /// Каталог внешности и подсказок товаров.
        /// </summary>
        [SerializeField] private ProductLookCatalog _productLooks;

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
        /// Слушатель Escape.
        /// </summary>
        [SerializeField] private EscapeListener _escape;

        /// <summary>
        /// Контроллер главного меню.
        /// </summary>
        private MainMenuController _mainMenuController;

        /// <summary>
        /// Контроллер паузы.
        /// </summary>
        private PauseController _pauseController;

        /// <summary>
        /// Контроллер рабочего дня магазина.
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

                var player = await NovelScenePlayer.Create(destroyCancellationToken);
                var host = new GameHost(player, _startingData);
                host.AttachSection(new ShopNoRepeatSection());

                _mainMenuController = new MainMenuController(host, _mainMenu);
                _pauseController = new PauseController(host, _pause, _escape);
                _shopDayController = new ShopDayController(
                    host,
                    _idCatalog,
                    _guestCatalog,
                    _dayConfig,
                    _guestLooks,
                    _productLooks,
                    _shopDaySceneName);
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
        }
    }
}
