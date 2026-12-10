using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Host
{
    /// <summary>
    /// Хозяин игры: знает, что открыто, ведёт историю по списку сцен, ставит её на паузу и сохраняет.
    /// Сохранение пишется в начале каждой сцены, и «продолжить» играет эту сцену с начала. Когда история пройдена,
    /// сохранение удаляется. Об изменениях сообщает событиями; окон и движка новеллы не знает.
    /// Команда не ко времени (пауза в меню, вторая «новая игра» подряд) ничего не делает.
    /// </summary>
    public sealed class GameHost
    {
        /// <summary>
        /// Проигрыватель сцен.
        /// </summary>
        private readonly IScenePlayer _player;

        /// <summary>
        /// Файл сохранения.
        /// </summary>
        private readonly SaveFile _file;

        /// <summary>
        /// Сцены истории по порядку.
        /// </summary>
        private readonly IReadOnlyList<string> _scenes;

        /// <summary>
        /// Последнее сохранение. Пусто, если продолжать нечего.
        /// </summary>
        private GameSave _save;

        /// <summary>
        /// Собирает хозяина и читает сохранение. Игра начинается с меню.
        /// </summary>
        public GameHost(IScenePlayer player, SaveFile file, IReadOnlyList<string> scenes)
        {
            if (scenes.Count == 0)
                throw new ArgumentException("В истории нет ни одной сцены.", nameof(scenes));

            _player = player;
            _file = file;
            _scenes = scenes;
            _save = ReadSave();
        }

        /// <summary>
        /// Сменилось то, что открыто в игре.
        /// </summary>
        public event Action<GameStage> StageChanged;

        /// <summary>
        /// Пауза включилась или снялась.
        /// </summary>
        public event Action<bool> PauseChanged;

        /// <summary>
        /// Что сейчас открыто.
        /// </summary>
        public GameStage Stage { get; private set; } = GameStage.Menu;

        /// <summary>
        /// Стоит ли сцена на паузе.
        /// </summary>
        public bool IsPaused { get; private set; }

        /// <summary>
        /// Есть ли что продолжать.
        /// </summary>
        public bool CanContinue => _save != null;

        /// <summary>
        /// Начинает историю сначала. Прежнее сохранение заменяется.
        /// </summary>
        public void StartNewGame()
        {
            if (Stage == GameStage.Menu)
                PlayStory(0, Array.Empty<SceneVariable>());
        }

        /// <summary>
        /// Продолжает историю с начала сохранённой сцены.
        /// </summary>
        public void Continue()
        {
            if (Stage == GameStage.Menu && CanContinue)
                PlayStory(IndexOf(_save.Scene), _save.Variables);
        }

        /// <summary>
        /// Ставит идущую сцену на паузу или снимает с неё.
        /// </summary>
        public void SetPause(bool pause)
        {
            if (Stage != GameStage.Scene || IsPaused == pause)
                return;

            IsPaused = pause;
            _player.Hold(pause);
            PauseChanged?.Invoke(pause);
        }

        /// <summary>
        /// Обрывает идущую сцену и возвращает в меню.
        /// </summary>
        public void ExitToMenu()
        {
            if (Stage != GameStage.Scene)
                return;

            LeaveScene();
            _player.Stop();
        }

        /// <summary>
        /// Играет историю от указанной сцены и возвращает в меню, чем бы она ни кончилась. Сбой сцены уходит в лог.
        /// </summary>
        private async void PlayStory(int sceneIndex, IReadOnlyList<SceneVariable> variables)
        {
            SetStage(GameStage.Transition);

            try
            {
                await _player.Reset();
                _player.RestoreVariables(variables);
                SetStage(GameStage.Scene);
                await PlayScenes(sceneIndex);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }

            if (Stage == GameStage.Scene)
                LeaveScene();

            await _player.Reset();
            SetStage(GameStage.Menu);
        }

        /// <summary>
        /// Играет сцены подряд, сохраняя игру в начале каждой. После последней удаляет сохранение.
        /// Оборванная сцена останавливает историю, сохранение её начала остаётся.
        /// </summary>
        private async Awaitable PlayScenes(int sceneIndex)
        {
            for (var index = sceneIndex; index < _scenes.Count; index++)
            {
                _save = new GameSave(_scenes[index], _player.TakeVariables());
                _file.Write(_save);

                if (!await _player.Play(_scenes[index]))
                    return;
            }

            _save = null;
            _file.Delete();
        }

        /// <summary>
        /// Уходит со сцены: снимает паузу и начинает переход.
        /// </summary>
        private void LeaveScene()
        {
            SetPause(false);
            SetStage(GameStage.Transition);
        }

        /// <summary>
        /// Меняет то, что открыто, и сообщает об этом.
        /// </summary>
        private void SetStage(GameStage stage)
        {
            Stage = stage;
            StageChanged?.Invoke(stage);
        }

        /// <summary>
        /// Читает сохранение. Сцены из него в истории нет — ошибка в лог, продолжать нечего.
        /// </summary>
        private GameSave ReadSave()
        {
            var save = _file.Read();

            if (save == null || IndexOf(save.Scene) >= 0)
                return save;

            Debug.LogError($"Сохранение не продолжить: сцены '{save.Scene}' нет в списке сцен истории.");
            return null;
        }

        /// <summary>
        /// Место сцены в истории или −1, если её там нет.
        /// </summary>
        private int IndexOf(string scene)
        {
            for (var index = 0; index < _scenes.Count; index++)
                if (_scenes[index] == scene)
                    return index;

            return -1;
        }
    }
}
