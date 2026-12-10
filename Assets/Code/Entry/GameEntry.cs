using System;
using Game.Host;
using Game.MainMenu;
using Game.Novel;
using StarterKit.UI;
using UnityEngine;

namespace Game.Entry
{
    /// <summary>
    /// Запуск игры: ждёт, пока поднимется Naninovel, собирает хозяина и связывает его с окнами. Один на первой сцене.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameEntry : MonoBehaviour
    {
        /// <summary>
        /// Сцены истории по порядку.
        /// </summary>
        [SerializeField, Tooltip("Сцены истории по порядку: файлы из Assets/Scenario без .nani. Игра сохраняется в начале каждой.")]
        private string[] _scenes = Array.Empty<string>();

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
        /// Контроллер главного меню. Пусто, пока движок не поднят.
        /// </summary>
        private MainMenuController _mainMenuController;

        /// <summary>
        /// Контроллер паузы. Пусто, пока движок не поднят.
        /// </summary>
        private PauseController _pauseController;

        /// <summary>
        /// Собирает игру, когда движок поднялся. Игру закрыли раньше — ничего не собирается.
        /// </summary>
        private async void Start()
        {
            try
            {
                var player = await NovelScenePlayer.Create(destroyCancellationToken);
                var host = new GameHost(player, new SaveFile(Application.persistentDataPath), _scenes);
                _mainMenuController = new MainMenuController(host, _mainMenu);
                _pauseController = new PauseController(host, _pause, _escape);
            }
            catch (OperationCanceledException)
            {
            }
        }

        /// <summary>
        /// Отвязывает окна от хозяина.
        /// </summary>
        private void OnDestroy()
        {
            _mainMenuController?.Dispose();
            _pauseController?.Dispose();
        }
    }
}
