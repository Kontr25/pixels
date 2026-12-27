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
    public sealed class GameHost : IDisposable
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
        /// Пока восстанавливается начало финала, выход в меню ждёт завершения записи.
        /// </summary>
        private bool _restoringFinalDay;

        /// <summary>
        /// Игрок запросил выход во время восстановления финала.
        /// </summary>
        private bool _exitAfterFinalDay;

        /// <summary>
        /// Освобождён ли хозяин игры.
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// Создаёт хозяина с проигрывателем сцен, стартовыми данными игрока и носителем сохранений.
        /// Сразу запускает фоновую проверку наличия валидного автосохранения.
        /// </summary>
        public GameHost(
            IScenePlayer scenePlayer,
            PlayerStartingDataAsset startingData,
            IPlayerStateStorage storage,
            params IPlayerStateSection[] sections)
        {
            _scenePlayer = scenePlayer ?? throw new ArgumentNullException(nameof(scenePlayer));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _player = new PlayerState(startingData);
            _player.CurrenciesChanged += OnCurrenciesChanged;
            _save = new GameSave(
                _player,
                _storage,
                _scenePlayer,
                OnAutosaveWritten,
                OnSaveFailedChanged,
                OnSavesBlockedChanged);
            foreach (var section in sections)
                _player.Attach(section);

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
        /// Изменился признак блокировки сохранений после сбоя изменения данных.
        /// </summary>
        public event Action<bool> SavesBlockedChanged;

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
        public bool CanContinue => AutosaveStatus == PlayerStateReadResult.Ok;

        /// <summary>
        /// Последний результат проверки файла, включая возможность повторить неудачное чтение.
        /// </summary>
        public PlayerStateReadResult AutosaveStatus { get; private set; }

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

        /// <summary>Единый источник баланса для подписчиков без доступа к хозяину.</summary>
        public PlayerCurrencies Currencies => _player.Currencies;

        /// <summary>
        /// Текущая похоть игрока.
        /// </summary>
        public int Lust => _player.Lust;

        /// <summary>
        /// Снимает подписки хозяина с внутренней модели игрока.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _player.CurrenciesChanged -= OnCurrenciesChanged;
            _save.Dispose();
        }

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
            if (_disposed)
                return;

            BeginAutosaveCheck();

            try
            {
                var generation = _canContinueGeneration;
                var read = await _save.EnqueueRead(() => _storage.ReadAutosaveAsync());

                if (!_disposed && generation == _canContinueGeneration)
                    SetAutosaveStatus(read.Result, advanceGeneration: false);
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
        /// Запрашивает продолжение сохранённой игры. Принимается только в главном меню при наличии сохранения или повторной попытке чтения.
        /// </summary>
        public void Continue()
        {
            if (Stage != GameStage.Menu || IsCheckingAutosave || _rollbackInProgress || AutosaveStatus == PlayerStateReadResult.Missing)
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
            if (_disposed)
                return false;

            var cleared = await _save.EnqueueOperation(() => _storage.ClearAllAsync());

            if (_disposed)
                return false;

            if (!cleared)
            {
                await RefreshCanContinueAsync();
                return false;
            }

            try
            {
                await _scenePlayer.Reset();
            }
            catch
            {
                if (!_disposed)
                    SetAutosaveStatus(PlayerStateReadResult.Missing, advanceGeneration: true);

                throw;
            }

            if (_disposed)
                return false;

            _player.StartNewGame();
            _save.Unblock();
            SetAutosaveStatus(PlayerStateReadResult.Missing, advanceGeneration: true);
            return true;
        }

        /// <summary>
        /// Читает и проверяет активное автосохранение через единую очередь без изменения состояния в памяти.
        /// При отсутствии или повреждении файла обновляет <see cref="CanContinue"/>.
        /// </summary>
        public async Awaitable<PlayerStateRead> TryLoadAutosaveAsync()
        {
            if (_disposed)
                return PlayerStateRead.Missing();

            var read = await _save.EnqueueRead(() => _storage.ReadAutosaveAsync());

            if (!_disposed)
                SetAutosaveStatus(read.Result, advanceGeneration: true);

            return read;
        }

        /// <summary>
        /// Сбрасывает проигрыватель сцен и применяет ранее проверенный снимок к состоянию игрока и переменным сценария.
        /// </summary>
        public async Awaitable ApplyLoadedSnapshotAsync(PlayerStateSnapshot snapshot)
        {
            if (snapshot == null)
                throw new ArgumentNullException(nameof(snapshot));

            if (_disposed)
                return;

            var problem = PlayerSnapshotCheck.FindProblem(snapshot) ?? _player.FindPayloadProblem(snapshot);
            if (problem != null)
                throw new ArgumentException(problem, nameof(snapshot));

            await _scenePlayer.Reset();

            if (_disposed)
                return;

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
            if (Stage != GameStage.ShopDay || _rollbackInProgress)
                return;

            if (_restoringFinalDay)
            {
                _exitAfterFinalDay = true;
                return;
            }

            StopDayForTransition();

            ExitRequested?.Invoke();
        }

        /// <summary>Закрывает активную сцену и снимает паузу при выходе или откате.</summary>
        private void StopDayForTransition()
        {
            var wasPaused = IsPaused;
            IsPaused = false;
            SetStage(GameStage.Transition);
            _scenePlayer.Stop();

            if (wasPaused)
            {
                _scenePlayer.Hold(false);
                PauseChanged?.Invoke(false);
            }
        }

        /// <summary>
        /// Завершает выход в главное меню после очистки дня: дожидается фоновой записи, сбрасывает сцены и открывает меню.
        /// </summary>
        public async Awaitable CompleteExitToMenuAsync()
        {
            if (_disposed)
                return;

            await _save.WhenIdle();

            if (_disposed || Stage != GameStage.Transition)
                return;

            try
            {
                await _scenePlayer.Reset();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
            finally
            {
                if (!_disposed && Stage == GameStage.Transition)
                    SetStage(GameStage.Menu);
            }
        }

        /// <summary>
        /// Группирует несколько изменений валют и разделов игрока в одну атомарную операцию с одной записью
        /// автосохранения в конце. При исключении внутри группы блокирует дальнейшие сохранения до новой игры или загрузки.
        /// </summary>
        public bool ChangeTogether(Action changes, bool writeAutosave = true)
        {
            if (changes == null)
                throw new ArgumentNullException(nameof(changes));

            if (_disposed || Stage != GameStage.ShopDay || _rollbackInProgress || _restoringFinalDay)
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

            if (writeAutosave)
                WriteCalmPointIfOutsideGroup();

            return true;
        }

        /// <summary>
        /// Применяет изменение монет и похоти к состоянию игрока одной операцией.
        /// Синхронный учёт фактической разницы подписчиками входит в ту же спокойную точку.
        /// </summary>
        public void ApplyCurrenciesDelta(int coinsDelta, int lustDelta)
        {
            ChangeTogether(() => _player.ApplyCurrenciesDelta(coinsDelta, lustDelta));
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
            if (_disposed || Stage != GameStage.ShopDay || _rollbackInProgress || _restoringFinalDay)
                return;

            _save.WriteCalmPoint();
        }

        /// <summary>Сохраняет служебную точку начала финального дня в общей очереди.</summary>
        public Awaitable<bool> SaveFinalDayStartAsync()
        {
            return SaveFinalDayAsync(includeAutosave: false);
        }

        /// <summary>Публикует автосохранение только после успешной записи точки финала.</summary>
        public Awaitable<bool> SaveFinalDayStartAndAutosaveAsync()
        {
            return SaveFinalDayAsync(includeAutosave: true);
        }

        /// <summary>При продолжении сохранённого утра проверяет служебный файл без перезаписи исправной пары.</summary>
        public Awaitable<bool> EnsureFinalDayStartSavedAsync()
        {
            if (!CanSaveDay || !TryTakeSnapshot(out var snapshot, reportFailure: false))
                return CompletedBool(false);

            return _save.EnqueueOperation(() => EnsureFinalDayAsync(snapshot));
        }

        /// <summary>Разрешает запись начала дня только в активной сессии вне отката.</summary>
        private bool CanSaveDay => !_disposed && Stage == GameStage.ShopDay && !SavesBlocked
            && !_rollbackInProgress && !_restoringFinalDay;

        /// <summary>Ошибку подготовки финала обрабатывает один диалог повтора.</summary>
        private Awaitable<bool> SaveFinalDayAsync(bool includeAutosave)
        {
            if (!CanSaveDay)
                return CompletedBool(false);

            if (!TryTakeSnapshot(out var snapshot, reportFailure: !includeAutosave))
                return CompletedBool(false);

            return _save.EnqueueOperation(() => WriteFinalDayAsync(snapshot, includeAutosave));
        }

        /// <summary>Защищает восстановление от выхода в меню и записи итоговых наград.</summary>
        public async Awaitable<bool> RestoreFinalDayStartToAutosaveAsync()
        {
            if (!CanSaveDay)
                return false;

            _restoringFinalDay = true;
            try
            {
                var restored = await _save.EnqueueOperation(RestoreFinalDayStartIfActiveAsync);
                if (_disposed)
                    return false;

                _save.SetSaveFailed(!restored);
                OnAutosaveWritten(restored);
                return restored;
            }
            finally
            {
                _restoringFinalDay = false;

                if (!_disposed && _exitAfterFinalDay)
                {
                    _exitAfterFinalDay = false;
                    ExitToMenu();
                }
            }
        }

        /// <summary>
        /// Сохраняет защищённую именованную контрольную точку в спокойной точке рабочего дня через общую очередь.
        /// </summary>
        public Awaitable<bool> SaveCheckpointAsync(string checkpointId)
        {
            if (!CanSaveDay)
                return CompletedBool(false);

            if (!PlayerSaveLayout.IsValidCheckpointId(checkpointId))
            {
                Debug.LogError($"Недопустимый идентификатор контрольной точки '{checkpointId}': сохранение отклонено.");
                return CompletedBool(false);
            }

            if (!TryTakeSnapshot(out var snapshot))
                return CompletedBool(false);

            return _save.EnqueueOperation(() => WriteCheckpointIfActiveAsync(checkpointId, snapshot));
        }

        /// <summary>
        /// Выполняет одноразовый откат к контрольной точке: проверяет файл точки, перезаписывает автосохранение
        /// до смены стадии, затем сбрасывает сцены, восстанавливает данные, удаляет точку
        /// и уведомляет через <see cref="RollbackRequested"/>. При ошибке чтения или записи текущее состояние не меняется.
        /// </summary>
        public async Awaitable<bool> RollbackToCheckpointAsync(string checkpointId)
        {
            if (_disposed || Stage == GameStage.Transition || _rollbackInProgress || _restoringFinalDay)
                return false;

            if (!PlayerSaveLayout.IsValidCheckpointId(checkpointId))
            {
                Debug.LogError($"Недопустимый идентификатор контрольной точки '{checkpointId}': откат отклонён.");
                return false;
            }

            var initialStage = Stage;
            _rollbackInProgress = true;

            try
            {
                var read = await _save.EnqueueRead(() => _storage.ReadCheckpointAsync(checkpointId));

                if (_disposed)
                    return false;

                if (read.Result != PlayerStateReadResult.Ok)
                {
                    Debug.LogError(
                        $"Откат к контрольной точке '{checkpointId}' невозможен ({read.Result}: {read.Reason}).");
                    return false;
                }

                if (Stage != initialStage || Stage == GameStage.Transition)
                    return false;

                _save.DiscardPendingAutosave();
                var written = await _save.EnqueueOperation(() => _storage.WriteAutosaveAsync(read.Snapshot));

                if (_disposed)
                    return false;

                if (!written)
                {
                    Debug.LogError(
                        $"Откат к контрольной точке '{checkpointId}' отменён: не удалось перезаписать автосохранение.");
                    _save.SetSaveFailed(true);
                    return false;
                }

                StopDayForTransition();

                SetAutosaveStatus(PlayerStateReadResult.Ok, advanceGeneration: true);

                try
                {
                    await _scenePlayer.Reset();

                    if (_disposed)
                        return false;

                    _save.Restore(read.Snapshot);
                }
                catch
                {
                    if (!_disposed)
                        AbortToMenu();

                    throw;
                }

                var deleted = await _save.EnqueueOperation(() => _storage.DeleteCheckpointAsync(checkpointId));

                if (_disposed)
                    return false;

                if (!deleted)
                    Debug.LogWarning(
                        $"Одноразовая контрольная точка '{checkpointId}' не удалена после отката: откат продолжен.");

                _rollbackInProgress = false;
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
                return false;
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
            if (_changeGroupDepth == 0 && Stage == GameStage.ShopDay && !_rollbackInProgress && !_restoringFinalDay)
                _save.WriteCalmPoint();
        }

        /// <summary>
        /// Обновляет флаг доступности продолжения после успешной фоновой записи автосохранения.
        /// </summary>
        private void OnAutosaveWritten(bool success)
        {
            if (_disposed)
                return;

            if (success)
                SetAutosaveStatus(PlayerStateReadResult.Ok, advanceGeneration: true);
        }

        /// <summary>
        /// Пробрасывает изменение флага сбоя записи подписчикам хозяина.
        /// </summary>
        private void OnSaveFailedChanged(bool failed)
        {
            if (!_disposed)
                SaveFailedChanged?.Invoke(failed);
        }

        /// <summary>
        /// Пробрасывает изменение флага блокировки сохранений подписчикам хозяина.
        /// </summary>
        private void OnSavesBlockedChanged(bool blocked)
        {
            if (!_disposed)
                SavesBlockedChanged?.Invoke(blocked);
        }

        /// <summary>
        /// Безопасно снимает текущий снимок игрока и переменных сценария, переводя исключение в лог и флаг сбоя записи.
        /// </summary>
        private bool TryTakeSnapshot(out PlayerStateSnapshot snapshot, bool reportFailure = true)
        {
            try
            {
                snapshot = _save.TakeCurrentSnapshot();
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                if (reportFailure)
                    _save.SetSaveFailed(true);
                snapshot = null;
                return false;
            }
        }

        /// <summary>
        /// Обновляет <see cref="CanContinue"/> и уведомляет подписчиков при изменении.
        /// </summary>
        private void SetAutosaveStatus(PlayerStateReadResult value, bool advanceGeneration)
        {
            if (advanceGeneration)
                _canContinueGeneration++;

            if (AutosaveStatus == value)
                return;

            var wasAvailable = CanContinue;
            AutosaveStatus = value;

            if (wasAvailable != CanContinue)
                CanContinueChanged?.Invoke(CanContinue);
        }

        /// <summary>
        /// Переводит событие изменения валют из модели игрока наружу.
        /// </summary>
        private void OnCurrenciesChanged(int coins, int lust)
        {
            var handlers = CurrenciesChanged;

            if (handlers == null)
                return;

            var listeners = handlers.GetInvocationList();

            for (var index = 0; index < listeners.Length; index++)
            {
                try
                {
                    ((Action<int, int>)listeners[index]).Invoke(coins, lust);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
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

            if (!_disposed)
                CheckingAutosaveChanged?.Invoke(false);
        }

        /// <summary>Сверяет точку с загруженным утром, включая ресурсы, колоды и очередь визитов.</summary>
        private async Awaitable<bool> EnsureFinalDayAsync(PlayerStateSnapshot snapshot)
        {
            if (!CanSaveDay)
                return false;

            var saved = _save.Validate(await _storage.ReadFinalDayStartAsync());
            if (!CanSaveDay)
                return false;

            if (saved.Result == PlayerStateReadResult.Ok && snapshot.HasSameContents(saved.Snapshot))
                return true;

            return await WriteFinalDayAsync(snapshot, includeAutosave: true);
        }

        /// <summary>Записывает один снимок в заданном порядке без промежуточного изменения статуса меню.</summary>
        private async Awaitable<bool> WriteFinalDayAsync(PlayerStateSnapshot snapshot, bool includeAutosave)
        {
            if (_disposed || Stage != GameStage.ShopDay || SavesBlocked)
                return false;

            if (!await _storage.WriteFinalDayStartAsync(snapshot) || _disposed || Stage != GameStage.ShopDay || SavesBlocked)
                return false;

            if (includeAutosave)
            {
                if (!await _storage.WriteAutosaveAsync(snapshot) || _disposed)
                    return false;

                OnAutosaveWritten(true);
            }

            _save.SetSaveFailed(false);
            return true;
        }

        /// <summary>При любом отказе сохраняет последнюю успешную спокойную точку.</summary>
        private async Awaitable<bool> RestoreFinalDayStartIfActiveAsync()
        {
            if (_disposed || Stage != GameStage.ShopDay)
                return false;

            var read = _save.Validate(await _storage.ReadFinalDayStartAsync());
            if (read.Result != PlayerStateReadResult.Ok)
            {
                Debug.LogWarning(
                    $"Служебная точка начала финального дня недоступна ({read.Result}: {read.Reason}).");
                return false;
            }

            return !_disposed && Stage == GameStage.ShopDay && await _storage.WriteAutosaveAsync(read.Snapshot);
        }

        /// <summary>
        /// Пишет контрольную точку, если игра всё ещё находится в рабочем дне и сохранения не заблокированы.
        /// </summary>
        private async Awaitable<bool> WriteCheckpointIfActiveAsync(string checkpointId, PlayerStateSnapshot snapshot)
        {
            if (Stage != GameStage.ShopDay || SavesBlocked)
                return false;

            var written = await _storage.WriteCheckpointAsync(checkpointId, snapshot);

            if (!written)
                _save.SetSaveFailed(true);

            return written;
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
