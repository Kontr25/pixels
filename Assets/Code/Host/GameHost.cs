using System;
using Game.Player;
using UnityEngine;

namespace Game.Host
{
    /// <summary>
    /// Хозяин игры: управляет верхними стадиями (меню, переход, день магазина), паузой,
    /// состоянием игрока и доступом к проигрывателю сцен. Не знает внутренних правил магазина,
    /// интерфейса и типов движка новеллы.
    /// </summary>
    public sealed class GameHost
    {
        /// <summary>
        /// Проигрыватель сцен новеллы.
        /// </summary>
        private readonly IScenePlayer _scenePlayer;

        /// <summary>
        /// Единственный экземпляр состояния игрока, принадлежащий хозяину.
        /// </summary>
        private readonly PlayerState _player;

        /// <summary>
        /// Создаёт хозяина с проигрывателем сцен и стартовыми данными игрока. Игра начинается в главном меню.
        /// </summary>
        public GameHost(IScenePlayer scenePlayer, PlayerStartingDataAsset startingData)
        {
            _scenePlayer = scenePlayer ?? throw new ArgumentNullException(nameof(scenePlayer));
            _player = new PlayerState(startingData);
            _player.CurrenciesChanged += OnCurrenciesChanged;
        }

        /// <summary>
        /// Сменилась текущая стадия игры.
        /// </summary>
        public event Action<GameStage> StageChanged;

        /// <summary>
        /// Пауза включилась или снялась.
        /// </summary>
        public event Action<bool> PauseChanged;

        /// <summary>
        /// Изменились монеты или похоть игрока.
        /// </summary>
        public event Action<int, int> CurrenciesChanged;

        /// <summary>
        /// Запрошен старт новой игры из главного меню: стадия уже переведена в переход.
        /// </summary>
        public event Action NewGameRequested;

        /// <summary>
        /// Запрошен выход в главное меню из рабочего дня: пауза снята, стадия в переходе, сцена остановлена.
        /// </summary>
        public event Action ExitRequested;

        /// <summary>
        /// Текущая стадия игры.
        /// </summary>
        public GameStage Stage { get; private set; } = GameStage.Menu;

        /// <summary>
        /// Стоит ли рабочий день на паузе.
        /// </summary>
        public bool IsPaused { get; private set; }

        /// <summary>
        /// Доступно ли продолжение сохранённой игры (в узле 01 сохранения на диск отключены).
        /// </summary>
        public bool CanContinue => false;

        /// <summary>
        /// Текущие монеты игрока.
        /// </summary>
        public int Coins => _player.Coins;

        /// <summary>
        /// Текущая похоть игрока.
        /// </summary>
        public int Lust => _player.Lust;

        /// <summary>
        /// Подключает раздел данных механики к модели игрока.
        /// </summary>
        public void AttachSection(IPlayerStateSection section)
        {
            _player.Attach(section);
        }

        /// <summary>
        /// Запрашивает старт новой игры. Принимается только в стадии главного меню.
        /// </summary>
        public void StartNewGame()
        {
            if (Stage != GameStage.Menu)
                return;

            SetStage(GameStage.Transition);
            NewGameRequested?.Invoke();
        }

        /// <summary>
        /// Запрашивает продолжение игры. В узле 01 ничего не делает, так как сохранений нет.
        /// </summary>
        public void Continue()
        {
            if (Stage != GameStage.Menu || !CanContinue)
                return;
        }

        /// <summary>
        /// Подготавливает данные новой игры в стадии перехода: сбрасывает проигрыватель сцен и данные игрока.
        /// </summary>
        public async Awaitable PrepareNewGameAsync()
        {
            await _scenePlayer.Reset();
            _player.StartNewGame();
        }

        /// <summary>
        /// Завершает переход и открывает рабочий день магазина.
        /// </summary>
        public void EnterShopDay()
        {
            if (Stage != GameStage.Transition)
                return;

            SetStage(GameStage.ShopDay);
        }

        /// <summary>
        /// Отменяет несостоявшийся переход и возвращает игру в главное меню.
        /// </summary>
        public void AbortToMenu()
        {
            if (Stage != GameStage.Transition)
                return;

            SetStage(GameStage.Menu);
        }

        /// <summary>
        /// Ставит рабочий день магазина на паузу или снимает её. Работает только в стадии <see cref="GameStage.ShopDay"/>.
        /// </summary>
        public void SetPause(bool pause)
        {
            if (Stage != GameStage.ShopDay || IsPaused == pause)
                return;

            IsPaused = pause;
            _scenePlayer.Hold(pause);
            PauseChanged?.Invoke(pause);
        }

        /// <summary>
        /// Запрашивает немедленный выход из рабочего дня в главное меню: снимает паузу и обрывает идущую сцену.
        /// </summary>
        public void ExitToMenu()
        {
            if (Stage != GameStage.ShopDay)
                return;

            SetPause(false);
            SetStage(GameStage.Transition);
            _scenePlayer.Stop();
            ExitRequested?.Invoke();
        }

        /// <summary>
        /// Завершает выход в главное меню после очистки дня: сбрасывает проигрыватель сцен и открывает меню.
        /// </summary>
        public async Awaitable CompleteExitToMenuAsync()
        {
            await _scenePlayer.Reset();

            if (Stage == GameStage.Transition)
                SetStage(GameStage.Menu);
        }

        /// <summary>
        /// Применяет изменение монет и похоти к состоянию игрока одной операцией.
        /// </summary>
        public void ApplyCurrenciesDelta(int coinsDelta, int lustDelta)
        {
            if (Stage != GameStage.ShopDay)
                return;

            _player.ApplyCurrenciesDelta(coinsDelta, lustDelta);
        }

        /// <summary>
        /// Читает данные подключённого раздела игрока без раскрытия самой модели игрока.
        /// </summary>
        public TResult ReadSection<TSection, TResult>(Func<TSection, TResult> reader)
            where TSection : class, IPlayerStateSection
        {
            if (reader == null)
                throw new ArgumentNullException(nameof(reader));

            return reader(_player.RequireSection<TSection>());
        }

        /// <summary>
        /// Выполняет изменение подключённого раздела игрока и возвращает результат операции.
        /// </summary>
        public TResult ChangeSection<TSection, TResult>(Func<TSection, TResult> mutator)
            where TSection : class, IPlayerStateSection
        {
            if (mutator == null)
                throw new ArgumentNullException(nameof(mutator));

            return mutator(_player.RequireSection<TSection>());
        }

        /// <summary>
        /// Выполняет изменение подключённого раздела игрока.
        /// </summary>
        public void ChangeSection<TSection>(Action<TSection> mutator)
            where TSection : class, IPlayerStateSection
        {
            if (mutator == null)
                throw new ArgumentNullException(nameof(mutator));

            mutator(_player.RequireSection<TSection>());
        }

        /// <summary>
        /// Проигрывает сцену новеллы в рамках рабочего дня. Исключение движка перехватывается и уходит в лог.
        /// </summary>
        public async Awaitable<bool> PlayScene(string scene)
        {
            if (Stage != GameStage.ShopDay || string.IsNullOrEmpty(scene))
                return false;

            try
            {
                return await _scenePlayer.Play(scene);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return Stage == GameStage.ShopDay;
            }
        }

        /// <summary>
        /// Читает переменную сценария через проигрыватель сцен.
        /// </summary>
        public bool TryReadSceneVariable(string name, out SceneVariable variable)
        {
            return _scenePlayer.TryReadVariable(name, out variable);
        }

        /// <summary>
        /// Записывает переменную сценария через проигрыватель сцен.
        /// </summary>
        public void WriteSceneVariable(SceneVariable variable)
        {
            _scenePlayer.WriteVariable(variable);
        }

        /// <summary>
        /// Переводит событие изменения валют из модели игрока наружу.
        /// </summary>
        private void OnCurrenciesChanged(int coins, int lust)
        {
            CurrenciesChanged?.Invoke(coins, lust);
        }

        /// <summary>
        /// Меняет стадию игры и уведомляет подписчиков.
        /// </summary>
        private void SetStage(GameStage stage)
        {
            Stage = stage;
            StageChanged?.Invoke(stage);
        }
    }
}
