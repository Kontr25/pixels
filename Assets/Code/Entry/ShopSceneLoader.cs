using System;
using System.Threading;
using Game.ShopView;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Entry
{
    /// <summary>
    /// Аддитивно загружает и выгружает сцену рабочего дня магазина и находит её корневой <see cref="ShopDayView"/>.
    /// </summary>
    internal sealed class ShopSceneLoader
    {
        /// <summary>
        /// Имя сцены рабочего дня в Build Settings.
        /// </summary>
        private readonly string _sceneName;

        /// <summary>
        /// Ссылка на загруженную аддитивную сцену дня.
        /// </summary>
        private Scene _loadedScene;

        /// <summary>
        /// Создаёт загрузчик для указанного имени сцены.
        /// </summary>
        public ShopSceneLoader(string sceneName)
        {
            _sceneName = sceneName ?? string.Empty;
        }

        /// <summary>
        /// Аддитивно загружает сцену рабочего дня и возвращает найденный <see cref="ShopDayView"/> или пусто при сбое.
        /// </summary>
        public async Awaitable<ShopDayView> LoadAsync(CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
                return null;

            if (string.IsNullOrWhiteSpace(_sceneName))
            {
                Debug.LogError("Не задано имя сцены рабочего дня (ShopDaySceneName) в GameEntry.");
                return null;
            }

            var operation = SceneManager.LoadSceneAsync(_sceneName, LoadSceneMode.Additive);

            if (operation == null)
            {
                Debug.LogError($"Не удалось начать загрузку сцены '{_sceneName}'. Проверьте Build Settings.");
                return null;
            }

            await operation;

            _loadedScene = SceneManager.GetSceneByName(_sceneName);

            if (!_loadedScene.IsValid() || !_loadedScene.isLoaded)
            {
                Debug.LogError($"Сцена '{_sceneName}' не загрузилась корректно.");
                return null;
            }

            if (cancellationToken.IsCancellationRequested)
            {
                await UnloadAsync();
                return null;
            }

            var view = FindView(_loadedScene);

            if (view == null)
            {
                Debug.LogError($"В сцене '{_sceneName}' не найден корневой компонент ShopDayView.");
                await UnloadAsync();
                return null;
            }

            return view;
        }

        /// <summary>
        /// Выгружает сцену рабочего дня, если она загружена.
        /// </summary>
        public async Awaitable UnloadAsync()
        {
            if (!_loadedScene.IsValid() || !_loadedScene.isLoaded)
            {
                _loadedScene = default;
                return;
            }

            var sceneToUnload = _loadedScene;
            _loadedScene = default;
            var operation = SceneManager.UnloadSceneAsync(sceneToUnload);

            if (operation != null)
                await operation;
        }

        /// <summary>
        /// Ищет компонент <see cref="ShopDayView"/> среди корневых объектов загруженной сцены.
        /// </summary>
        private static ShopDayView FindView(Scene scene)
        {
            var roots = scene.GetRootGameObjects();

            for (var index = 0; index < roots.Length; index++)
            {
                var view = roots[index].GetComponentInChildren<ShopDayView>(true);

                if (view != null)
                    return view;
            }

            return null;
        }
    }
}
