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
        /// Количество выполняющихся сейчас фоновых проверок наличия автосохранения.
        /// </summary>
        private int _activeAutosaveChecks;

        /// <summary>
        /// Выполняется ли сейчас откат к контрольной точке.
        /// </summary>
        private bool _rollbackInProgress;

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
        /// Изменился признак выполнения фоновой проверки наличия автосохранения.
        /// </summary>
        public event Action<bool> CheckingAutosaveChanged;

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
        /// Выполняется ли сейчас фоновая проверка наличия валидного автосохранения.
        /// </summary>
        public bool IsCheckingAutosave { get; private set; }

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
            BeginAutosaveCheck();

            try
            {
                var generation = _canContinueGeneration;
                var hasAutosave = await _storage.HasAutosaveAsync();

                if (generation == _canContinueGeneration)
                    SetCanContinue(hasAutosave, advanceGeneration: false);
            }
            finally
            {
                EndAutosaveCheck();
            }
        }

        /// <summary>
        /// Ожидает завершения всех фоновых операций записи автосохранения и служебных файлов.
        /// </summary>
        public Awaitable WaitSaveIdleAsync()
        {
            return _save.WhenIdle();
        }

        /// <summary>
        /// Запрашивает старт новой игры. Принимается только в стадии главного меню вне фоновой проверки сейва.
        /// </summary>
        public void StartNewGame()
        {
            if (Stage != GameStage.Menu || IsCheckingAutosave || _rollbackInProgress)
                return;

            SetStage(GameStage.Transition);
            NewGameRequested?.Invoke();
        }

        /// <summary>
        /// Запрашивает продолжение сохранённой игры. Принимается только в главном меню при готовом <see cref="CanContinue"/>.
        /// </summary>
        public void Continue()
        {
            if (Stage != GameStage.Menu || IsCheckingAutosave || _rollbackInProgress || !CanContinue)
                return;

            SetStage(GameStage.Transition);
            ContinueRequested?.Invoke();
        }

        /// <summary>
        /// Подготавливает новую игру: ждёт окончания фоновой записи, очищает старые сохранения на носителе,
        /// сбрасывает проигрыватель сцен, возвращает данные игрока к стартовым и снимает блокировку сохранений.
        /// Возвращает ложь, если не удалось очистить старые файлы сохранений.
        /// </summary>
        public async Awaitable<bool> PrepareNewGameAsync()
        {
            await _save.WhenIdle();
            var cleared = await _storage.ClearAllAsync();

            if (!cleared)
            {
                await RefreshCanContinueAsync();
                return false;
            }

            await _scenePlayer.Reset();
            _player.StartNewGame();
            _save.Unblock();
            SetCanContinue(false, advanceGeneration: true);
            return true;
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
        /// Запрашивает немедленный выход из рабочего дня в главное меню: переводит в переход, обрывает идущую сцену
        /// и снимает паузу без кратковременного возврата ввода.
        /// </summary>
        public void ExitToMenu()
        {
            if (Stage != GameStage.ShopDay)
                return;

            var wasPaused = IsPaused;
            IsPaused = false;
            SetStage(GameStage.Transition);
            _scenePlayer.Stop();

            if (wasPaused)
            {
                _scenePlayer.Hold(false);
                PauseChanged?.Invoke(false);
            }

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
        /// Сохраняет текущий снимок в служебную точку начала финального дня кампании через общую защищённую очередь.
        /// </summary>
        public Awaitable<bool> SaveFinalDayStartAsync()
        {
            if (Stage != GameStage.ShopDay || SavesBlocked)
                return CompletedBool(false);

            var snapshot = _save.TakeCurrentSnapshot();
            return _save.EnqueueOperation(() => WriteFinalDayStartIfActiveAsync(snapshot));
        }

        /// <summary>
        /// Создаёт служебную точку начала финального дня, если на носителе её ещё нет (например, после сокращения кампании).
        /// </summary>
        public Awaitable<bool> EnsureFinalDayStartSavedAsync()
        {
            if (Stage != GameStage.ShopDay || SavesBlocked)
                return CompletedBool(false);

            var snapshot = _save.TakeCurrentSnapshot();
            return _save.EnqueueOperation(() => EnsureFinalDayStartIfActiveAsync(snapshot));
        }

        /// <summary>
        /// Перезаписывает активное автосохранение сохранённой ранее служебной точкой начала финального дня
        /// через общую защищённую очередь. При отсутствии или порче точки пишет предупреждение и не трогает автосохранение.
        /// </summary>
        public Awaitable<bool> RestoreFinalDayStartToAutosaveAsync()
        {
            if (Stage != GameStage.ShopDay)
                return CompletedBool(false);

            return _save.EnqueueOperation(RestoreFinalDayStartIfActiveAsync);
        }

        /// <summary>
        /// Сохраняет защищённую именованную контрольную точку в спокойной точке рабочего дня через общую очередь.
        /// </summary>
        public Awaitable<bool> SaveCheckpointAsync(string checkpointId)
        {
            if (Stage != GameStage.ShopDay || SavesBlocked)
                return CompletedBool(false);

            if (!PlayerSaveLayout.IsValidCheckpointId(checkpointId))
            {
                Debug.LogError($"Недопустимый идентификатор контрольной точки '{checkpointId}': сохранение отклонено.");
                return CompletedBool(false);
            }

            var snapshot = _save.TakeCurrentSnapshot();
            return _save.EnqueueOperation(() => WriteCheckpointIfActiveAsync(checkpointId, snapshot));
        }

        /// <summary>
        /// Выполняет одноразовый откат к контрольной точке: проверяет файл точки, блокирует переходы,
        /// перезаписывает автосохранение, удаляет точку, сбрасывает текущий день и сцены, восстанавливает данные
        /// и уведомляет через <see cref="RollbackRequested"/>. При ошибке чтения текущее состояние не меняется.
        /// </summary>
        public async Awaitable<bool> RollbackToCheckpointAsync(string checkpointId)
        {
            if (Stage == GameStage.Transition || _rollbackInProgress)
                return false;

            if (!PlayerSaveLayout.IsValidCheckpointId(checkpointId))
            {
                Debug.LogError($"Недопустимый идентификатор контрольной точки '{checkpointId}': откат отклонён.");
                return false;
            }

            _rollbackInProgress = true;

            try
            {
                await _save.WhenIdle();
                var read = await _storage.ReadCheckpointAsync(checkpointId);

                if (read.Result != PlayerStateReadResult.Ok)
                {
                    Debug.LogError(
                        $"Откат к контрольной точке '{checkpointId}' невозможен ({read.Result}: {read.Reason}).");
                    return false;
                }

                if (Stage == GameStage.Transition)
                    return false;

                var previousStage = Stage;
                SetStage(GameStage.Transition);

                var written = await _save.EnqueueOperation(() => _storage.WriteAutosaveAsync(read.Snapshot));

                if (!written)
                {
                    Debug.LogError(
                        $"Откат к контрольной точке '{checkpointId}' отменён: не удалось перезаписать автосохранение.");
                    _save.SetSaveFailed(true);
                    SetStage(previousStage);
                    return false;
                }

                var deleted = await _save.EnqueueOperation(() => _storage.DeleteCheckpointAsync(checkpointId));

                if (!deleted)
                    Debug.LogWarning(
                        $"Одноразовая контрольная точка '{checkpointId}' не удалена после отката: откат продолжен.");

                SetCanContinue(true, advanceGeneration: true);

                var wasPaused = IsPaused;
                IsPaused = false;
                _scenePlayer.Stop();

                if (wasPaused)
                {
                    _scenePlayer.Hold(false);
                    PauseChanged?.Invoke(false);
                }

                try
                {
                    await _scenePlayer.Reset();
                }
                catch
                {
                    AbortToMenu();
                    throw;
                }

                _save.Restore(read.Snapshot);
                RollbackRequested?.Invoke();
                return true;
            }
            finally
            {
                _rollbackInProgress = false;
            }
        }

        /// <summary>
        /// Явно удаляет именованную контрольную точку на носителе через общую защищённую очередь.
        /// </summary>
        public Awaitable<bool> DeleteCheckpointAsync(string checkpointId)
        {
            if (!PlayerSaveLayout.IsValidCheckpointId(checkpointId))
            {
                Debug.LogError($"Недопустимый идентификатор контрольной точки '{checkpointId}': удаление отклонено.");
                return CompletedBool(false);
            }

            return _save.EnqueueOperation(() => _storage.DeleteCheckpointAsync(checkpointId));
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
        /// Прерывает активную сцену диалога в рабочем дне со скрытием актёров и интерфейса новеллы
        /// без выхода в меню и без сброса переменных сценария.
        /// </summary>
        public async Awaitable InterruptSceneAsync()
        {
            if (Stage != GameStage.ShopDay)
                return;

            try
            {
                await _scenePlayer.StopAndHideAsync();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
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

        /// <summary>
        /// Фиксирует начало фоновой проверки автосохранения и поднимает событие при переходе из покоя.
        /// </summary>
        private void BeginAutosaveCheck()
        {
            _activeAutosaveChecks++;

            if (IsCheckingAutosave)
                return;

            IsCheckingAutosave = true;
            CheckingAutosaveChanged?.Invoke(true);
        }

        /// <summary>
        /// Фиксирует завершение фоновой проверки автосохранения и снимает индикатор при отсутствии активных проверок.
        /// </summary>
        private void EndAutosaveCheck()
        {
            _activeAutosaveChecks = Math.Max(0, _activeAutosaveChecks - 1);

            if (_activeAutosaveChecks > 0 || !IsCheckingAutosave)
                return;

            IsCheckingAutosave = false;
            CheckingAutosaveChanged?.Invoke(false);
        }

        /// <summary>
        /// Пишет служебную точку начала финального дня, если игра всё ещё в рабочем дне и сохранения не заблокированы.
        /// </summary>
        private async Awaitable<bool> WriteFinalDayStartIfActiveAsync(PlayerStateSnapshot snapshot)
        {
            if (Stage != GameStage.ShopDay || SavesBlocked)
                return false;

            return await _storage.WriteFinalDayStartAsync(snapshot);
        }

        /// <summary>
        /// Создаёт служебную точку начала финального дня, если файл отсутствует и игра всё ещё в рабочем дне.
        /// </summary>
        private async Awaitable<bool> EnsureFinalDayStartIfActiveAsync(PlayerStateSnapshot snapshot)
        {
            if (Stage != GameStage.ShopDay || SavesBlocked)
                return false;

            var existing = await _storage.ReadFinalDayStartAsync();

            if (existing.Result == PlayerStateReadResult.Ok)
                return true;

            if (Stage != GameStage.ShopDay || SavesBlocked)
                return false;

            return await _storage.WriteFinalDayStartAsync(snapshot);
        }

        /// <summary>
        /// Восстанавливает автосохранение из служебной точки финала, если игра всё ещё находится в рабочем дне.
        /// </summary>
        private async Awaitable<bool> RestoreFinalDayStartIfActiveAsync()
        {
            if (Stage != GameStage.ShopDay)
                return false;

            var read = await _storage.ReadFinalDayStartAsync();

            if (read.Result != PlayerStateReadResult.Ok)
            {
                Debug.LogWarning(
                    $"Служебная точка начала финального дня недоступна ({read.Result}: {read.Reason}): автосохранение не перезаписано.");
                return false;
            }

            if (Stage != GameStage.ShopDay)
                return false;

            var written = await _storage.WriteAutosaveAsync(read.Snapshot);
            _save.SetSaveFailed(!written);

            if (written && Stage == GameStage.ShopDay)
                SetCanContinue(true, advanceGeneration: true);

            return written;
        }

        /// <summary>
        /// Пишет контрольную точку, если игра всё ещё находится в рабочем дне и сохранения не заблокированы.
        /// </summary>
        private async Awaitable<bool> WriteCheckpointIfActiveAsync(string checkpointId, PlayerStateSnapshot snapshot)
        {
            if (Stage != GameStage.ShopDay || SavesBlocked)
                return false;

            return await _storage.WriteCheckpointAsync(checkpointId, snapshot);
        }

        /// <summary>
        /// Возвращает уже завершённый <see cref="Awaitable{T}"/> с указанным булевым результатом.
        /// </summary>
        private static Awaitable<bool> CompletedBool(bool value)
        {
            var completion = new AwaitableCompletionSource<bool>();
            completion.SetResult(value);
            return completion.Awaitable;
        }
    }
}
