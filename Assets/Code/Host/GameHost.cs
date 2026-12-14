using System;
using Game.Player;
using UnityEngine;

namespace Game.Host
{
    /// <summary>
    /// Хозяин игры: управляет верхними стадиями (меню, переход, день магазина), паузой, состоянием игрока,
    /// группировкой изменений, автосохранениями в спокойных точках, служебной точкой финала кампании
    /// и защищёнными контрольными точками с одноразовым откатом. Не знает правил магазина, окон и Naninovel.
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
        /// Носитель снимков состояния игрока.
        /// </summary>
        private readonly IPlayerStateStorage _storage;

        /// <summary>
        /// Координатор автосохранений, очереди записи и раздела переменных сценария.
        /// </summary>
        private readonly GameSave _save;

        /// <summary>
        /// Глубина вложенности активных групп <see cref="ChangeTogether"/>.
        /// </summary>
        private int _changeGroupDepth;

        /// <summary>
        /// Счётчик поколений состояния <see cref="CanContinue"/> для защиты от устаревших фоновых проверок.
        /// </summary>
        private int _canContinueGeneration;

        /// <summary>
        /// Создаёт хозяина с проигрывателем сцен, стартовыми данными игрока и носителем сохранений.
        /// Сразу запускает фоновую проверку наличия валидного автосохранения.
        /// </summary>
        public GameHost(
            IScenePlayer scenePlayer,
            PlayerStartingDataAsset startingData,
            IPlayerStateStorage storage)
        {
            _scenePlayer = scenePlayer ?? throw new ArgumentNullException(nameof(scenePlayer));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _player = new PlayerState(startingData);
            _player.CurrenciesChanged += OnCurrenciesChanged;
            _save = new GameSave(_player, _storage, _scenePlayer, OnAutosaveWritten, OnSaveFailedChanged);
            StartInitialCanContinueCheck();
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
        /// Изменилась доступность продолжения сохранённой игры.
        /// </summary>
        public event Action<bool> CanContinueChanged;

        /// <summary>
        /// Изменился признак сбоя последней записи сохранения.
        /// </summary>
        public event Action<bool> SaveFailedChanged;

        /// <summary>
        /// Запрошен старт новой игры из главного меню: стадия уже переведена в переход.
        /// </summary>
        public event Action NewGameRequested;

        /// <summary>
        /// Запрошено продолжение сохранённой игры из главного меню: стадия уже переведена в переход.
        /// </summary>
        public event Action ContinueRequested;

        /// <summary>
        /// Выполнен откат состояния к контрольной точке: стадия в переходе, память и переменные уже восстановлены.
        /// </summary>
        public event Action RollbackRequested;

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
        /// Доступно ли продолжение сохранённой игры на носителе.
        /// </summary>
        public bool CanContinue { get; private set; }

        /// <summary>
        /// Завершилась ли последняя попытка записи сохранения сбоем.
        /// </summary>
        public bool SaveFailed => _save.SaveFailed;

        /// <summary>
        /// Заблокированы ли сохранения после исключения посреди изменения данных.
        /// </summary>
        public bool SavesBlocked => _save.SavesBlocked;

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
        /// Повторно проверяет наличие целостного автосохранения на носителе и обновляет <see cref="CanContinue"/>.
        /// </summary>
        public async Awaitable RefreshCanContinueAsync()
        {
            var generation = _canContinueGeneration;
            var hasAutosave = await _storage.HasAutosaveAsync();

            if (generation == _canContinueGeneration)
                SetCanContinue(hasAutosave, advanceGeneration: false);
        }

        /// <summary>
        /// Ожидает завершения всех фоновых операций записи автосохранения.
        /// </summary>
        public Awaitable WaitSaveIdleAsync()
        {
            return _save.WhenIdle();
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
        /// Запрашивает продолжение сохранённой игры. Принимается только в главном меню при <see cref="CanContinue"/>.
        /// </summary>
        public void Continue()
        {
            if (Stage != GameStage.Menu || !CanContinue)
                return;

            SetStage(GameStage.Transition);
            ContinueRequested?.Invoke();
        }

        /// <summary>
        /// Подготавливает новую игру: ждёт окончания фоновой записи, сбрасывает проигрыватель сцен,
        /// очищает старые сохранения на носителе, возвращает данные игрока к стартовым и снимает блокировку сохранений.
        /// </summary>
        public async Awaitable PrepareNewGameAsync()
        {
            await _save.WhenIdle();
            await _scenePlayer.Reset();
            await _storage.ClearAllAsync();
            _player.StartNewGame();
            _save.Unblock();
            SetCanContinue(false, advanceGeneration: true);
        }

        /// <summary>
        /// Читает и проверяет активное автосохранение без изменения состояния в памяти.
        /// При отсутствии или повреждении файла обновляет <see cref="CanContinue"/>.
        /// </summary>
        public async Awaitable<PlayerStateRead> TryLoadAutosaveAsync()
        {
            await _save.WhenIdle();
            var read = await _storage.ReadAutosaveAsync();

            if (read.Result != PlayerStateReadResult.Ok)
                SetCanContinue(false, advanceGeneration: true);

            return read;
        }

        /// <summary>
        /// Сбрасывает проигрыватель сцен и применяет ранее проверенный снимок к состоянию игрока и переменным сценария.
        /// </summary>
        public async Awaitable ApplyLoadedSnapshotAsync(PlayerStateSnapshot snapshot)
        {
            if (snapshot == null)
                throw new ArgumentNullException(nameof(snapshot));

            await _scenePlayer.Reset();
            _save.Restore(snapshot);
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
        /// Завершает выход в главное меню после очистки дня: дожидается фоновой записи, сбрасывает сцены и открывает меню.
        /// </summary>
        public async Awaitable CompleteExitToMenuAsync()
        {
            await _save.WhenIdle();
            await _scenePlayer.Reset();

            if (Stage == GameStage.Transition)
                SetStage(GameStage.Menu);
        }

        /// <summary>
        /// Группирует несколько изменений валют и разделов игрока в одну атомарную операцию с одной записью
        /// автосохранения в конце. При исключении внутри группы блокирует дальнейшие сохранения до новой игры или загрузки.
        /// </summary>
        public bool ChangeTogether(Action changes, bool writeAutosave = true)
        {
            if (changes == null)
                throw new ArgumentNullException(nameof(changes));

            if (Stage != GameStage.ShopDay)
                return false;

            _changeGroupDepth++;

            try
            {
                ApplyChange(changes);
            }
            finally
            {
                _changeGroupDepth--;
            }

            if (writeAutosave && _changeGroupDepth == 0)
                _save.WriteCalmPoint();

            return true;
        }

        /// <summary>
        /// Применяет изменение монет и похоти к состоянию игрока одной операцией.
        /// Вне группы <see cref="ChangeTogether"/> сразу ставит снимок в очередь записи.
        /// </summary>
        public void ApplyCurrenciesDelta(int coinsDelta, int lustDelta)
        {
            if (Stage != GameStage.ShopDay)
                return;

            ApplyChange(() => _player.ApplyCurrenciesDelta(coinsDelta, lustDelta));
            WriteCalmPointIfOutsideGroup();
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
        /// Вне группы <see cref="ChangeTogether"/> в стадии рабочего дня сразу ставит снимок в очередь записи.
        /// </summary>
        public TResult ChangeSection<TSection, TResult>(Func<TSection, TResult> mutator)
            where TSection : class, IPlayerStateSection
        {
            if (mutator == null)
                throw new ArgumentNullException(nameof(mutator));

            var section = _player.RequireSection<TSection>();
            TResult result = default;
            ApplyChange(() => result = mutator(section));
            WriteCalmPointIfOutsideGroup();
            return result;
        }

        /// <summary>
        /// Выполняет изменение подключённого раздела игрока.
        /// Вне группы <see cref="ChangeTogether"/> в стадии рабочего дня сразу ставит снимок в очередь записи.
        /// </summary>
        public void ChangeSection<TSection>(Action<TSection> mutator)
            where TSection : class, IPlayerStateSection
        {
            if (mutator == null)
                throw new ArgumentNullException(nameof(mutator));

            var section = _player.RequireSection<TSection>();
            ApplyChange(() => mutator(section));
            WriteCalmPointIfOutsideGroup();
        }

        /// <summary>
        /// Явно записывает спокойную точку автосохранения в стадии <see cref="GameStage.ShopDay"/>.
        /// </summary>
        public void WriteCalmPoint()
        {
            if (Stage != GameStage.ShopDay)
                return;

            _save.WriteCalmPoint();
        }

        /// <summary>
        /// Сохраняет текущий снимок в служебную точку начала финального дня кампании.
        /// </summary>
        public async Awaitable<bool> SaveFinalDayStartAsync()
        {
            if (Stage != GameStage.ShopDay || SavesBlocked)
                return false;

            var snapshot = _save.TakeCurrentSnapshot();
            await _save.WhenIdle();
            return await _storage.WriteFinalDayStartAsync(snapshot);
        }

        /// <summary>
        /// Перезаписывает активное автосохранение сохранённой ранее служебной точкой начала финального дня.
        /// При отсутствии или порче служебной точки пишет предупреждение и не трогает автосохранение.
        /// </summary>
        public async Awaitable<bool> RestoreFinalDayStartToAutosaveAsync()
        {
            await _save.WhenIdle();
            var read = await _storage.ReadFinalDayStartAsync();

            if (read.Result != PlayerStateReadResult.Ok)
            {
                Debug.LogWarning(
                    $"Служебная точка начала финального дня недоступна ({read.Result}: {read.Reason}): автосохранение не перезаписано.");
                return false;
            }

            var written = await _storage.WriteAutosaveAsync(read.Snapshot);
            _save.SetSaveFailed(!written);

            if (written)
                SetCanContinue(true, advanceGeneration: true);

            return written;
        }

        /// <summary>
        /// Сохраняет защищённую именованную контрольную точку в спокойной точке рабочего дня.
        /// </summary>
        public async Awaitable<bool> SaveCheckpointAsync(string checkpointId)
        {
            if (Stage != GameStage.ShopDay || SavesBlocked)
                return false;

            if (!PlayerSaveLayout.IsValidCheckpointId(checkpointId))
            {
                Debug.LogError($"Недопустимый идентификатор контрольной точки '{checkpointId}': сохранение отклонено.");
                return false;
            }

            var snapshot = _save.TakeCurrentSnapshot();
            await _save.WhenIdle();
            return await _storage.WriteCheckpointAsync(checkpointId, snapshot);
        }

        /// <summary>
        /// Выполняет одноразовый откат к контрольной точке: проверяет файл точки, перезаписывает автосохранение,
        /// удаляет точку, сбрасывает текущий день и сцены, восстанавливает данные и уведомляет через
        /// <see cref="RollbackRequested"/>. При ошибке чтения текущее состояние и автосохранение не меняются.
        /// </summary>
        public async Awaitable<bool> RollbackToCheckpointAsync(string checkpointId)
        {
            if (Stage == GameStage.Transition)
                return false;

            if (!PlayerSaveLayout.IsValidCheckpointId(checkpointId))
            {
                Debug.LogError($"Недопустимый идентификатор контрольной точки '{checkpointId}': откат отклонён.");
                return false;
            }

            await _save.WhenIdle();
            var read = await _storage.ReadCheckpointAsync(checkpointId);

            if (read.Result != PlayerStateReadResult.Ok)
            {
                Debug.LogError(
                    $"Откат к контрольной точке '{checkpointId}' невозможен ({read.Result}: {read.Reason}).");
                return false;
            }

            var written = await _storage.WriteAutosaveAsync(read.Snapshot);

            if (!written)
            {
                Debug.LogError(
                    $"Откат к контрольной точке '{checkpointId}' отменён: не удалось перезаписать автосохранение.");
                _save.SetSaveFailed(true);
                return false;
            }

            var deleted = await _storage.DeleteCheckpointAsync(checkpointId);

            if (!deleted)
                Debug.LogWarning(
                    $"Одноразовая контрольная точка '{checkpointId}' не удалена после отката: откат продолжен.");

            SetCanContinue(true, advanceGeneration: true);

            if (Stage == GameStage.ShopDay)
                SetPause(false);

            SetStage(GameStage.Transition);
            _scenePlayer.Stop();
            await _scenePlayer.Reset();
            _save.Restore(read.Snapshot);
            RollbackRequested?.Invoke();
            return true;
        }

        /// <summary>
        /// Явно удаляет именованную контрольную точку на носителе.
        /// </summary>
        public async Awaitable<bool> DeleteCheckpointAsync(string checkpointId)
        {
            if (!PlayerSaveLayout.IsValidCheckpointId(checkpointId))
            {
                Debug.LogError($"Недопустимый идентификатор контрольной точки '{checkpointId}': удаление отклонено.");
                return false;
            }

            await _save.WhenIdle();
            return await _storage.DeleteCheckpointAsync(checkpointId);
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
        /// Запускает фоновую проверку автосохранения при создании хозяина.
        /// </summary>
        private async void StartInitialCanContinueCheck()
        {
            try
            {
                await RefreshCanContinueAsync();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        /// <summary>
        /// Выполняет изменение данных игрока и блокирует сохранения при исключении посреди операции.
        /// </summary>
        private void ApplyChange(Action change)
        {
            try
            {
                change();
            }
            catch (Exception exception)
            {
                _save.Block(exception);
                throw;
            }
        }

        /// <summary>
        /// Записывает спокойную точку, если изменение выполнено вне группы <see cref="ChangeTogether"/>.
        /// </summary>
        private void WriteCalmPointIfOutsideGroup()
        {
            if (_changeGroupDepth == 0 && Stage == GameStage.ShopDay)
                _save.WriteCalmPoint();
        }

        /// <summary>
        /// Обновляет флаг доступности продолжения после успешной фоновой записи автосохранения.
        /// </summary>
        private void OnAutosaveWritten(bool success)
        {
            if (success)
                SetCanContinue(true, advanceGeneration: true);
        }

        /// <summary>
        /// Пробрасывает изменение флага сбоя записи подписчикам хозяина.
        /// </summary>
        private void OnSaveFailedChanged(bool failed)
        {
            SaveFailedChanged?.Invoke(failed);
        }

        /// <summary>
        /// Обновляет <see cref="CanContinue"/> и уведомляет подписчиков при изменении.
        /// </summary>
        private void SetCanContinue(bool value, bool advanceGeneration)
        {
            if (advanceGeneration)
                _canContinueGeneration++;

            if (CanContinue == value)
                return;

            CanContinue = value;
            CanContinueChanged?.Invoke(value);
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
