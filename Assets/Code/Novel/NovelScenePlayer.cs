using System;
using System.Collections.Generic;
using System.Threading;
using Game.Host;
using Naninovel;
using Naninovel.UI;
using UnityEngine;

namespace Game.Novel
{
    /// <summary>
    /// Проигрыватель сцен на Naninovel: эта сборка — единственное место в игре, где видны его типы.
    /// Сцена кончилась, только если через кадр после остановки главного трека движок всё ещё не играет и выбор не показан.
    /// Движок слушает игрока только во время непридержанной сцены, а клавиши его собственных окон (пауза, журнал,
    /// скрытие интерфейса, консоль) заглушены всегда. Откат работает только внутри идущей сцены. После сцены пропуск
    /// и автопоказ выключаются, а скорость времени игры возвращается к прежней.
    /// </summary>
    public sealed class NovelScenePlayer : IScenePlayer, IDisposable
    {
        /// <summary>
        /// Клавиши движка, которые слышны во время сцены: «дальше», выбор, пропуск, автопоказ и откат.
        /// </summary>
        private static readonly string[] AllowedInputs =
        {
            Inputs.Continue, Inputs.Submit, Inputs.Navigate, Inputs.Skip, Inputs.ToggleSkip, Inputs.AutoPlay,
            Inputs.Rollback
        };

        /// <summary>
        /// Проигрыватель скриптов движка.
        /// </summary>
        private readonly IScriptPlayer _player;

        /// <summary>
        /// Ввод движка.
        /// </summary>
        private readonly IInputManager _input;

        /// <summary>
        /// Состояние движка: сброс и закрытие отката.
        /// </summary>
        private readonly IStateManager _state;

        /// <summary>
        /// Невидимая панель движка, которая ловит щелчок «дальше». Вне сцены спрятана, чтобы не забирать щелчки у игры.
        /// </summary>
        private readonly IManagedUI _continueInput;

        /// <summary>
        /// Переменные сценария.
        /// </summary>
        private readonly NovelSceneVariables _variables = new NovelSceneVariables();

        /// <summary>
        /// Актёры движка: показан ли выбор, сокрытие всех после сцены.
        /// </summary>
        private readonly NovelStage _stage = new NovelStage();

        /// <summary>
        /// Ожидание конца идущей сцены. Пусто, если сцены нет.
        /// </summary>
        private AwaitableCompletionSource<bool> _scene;

        /// <summary>
        /// Ожидание снятия паузы во время плавного завершения сцены.
        /// </summary>
        private AwaitableCompletionSource _unheld;

        /// <summary>
        /// Ожидание выполняющегося сейчас прерывания сцены со скрытием актёров.
        /// </summary>
        private AwaitableCompletionSource _interrupting;

        /// <summary>
        /// Скорость времени игры перед началом сцены.
        /// </summary>
        private float _timeScaleBeforeScene = 1f;

        /// <summary>
        /// Придержаны ли сцены.
        /// </summary>
        private bool _held;

        /// <summary>
        /// Шёл ли автопоказ, когда сцену придержали.
        /// </summary>
        private bool _autoPlayBeforeHold;

        /// <summary>
        /// Началось ли необратимое завершение и скрытие актёров текущей сцены.
        /// </summary>
        private bool _ending;

        /// <summary>
        /// Освобождён ли проигрыватель сцен.
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// Берёт службы поднятого движка и выключает всё, чем он слушает игрока.
        /// </summary>
        private NovelScenePlayer()
        {
            _player = Engine.GetServiceOrErr<IScriptPlayer>();
            _state = Engine.GetServiceOrErr<IStateManager>();
            _input = Engine.GetServiceOrErr<IInputManager>();
            _input.AddMuter(this, AllowedInputs);
            _continueInput = Engine.GetServiceOrErr<IUIManager>().GetUI<IContinueInputUI>()
                ?? throw new InvalidOperationException("В Naninovel нет интерфейса ContinueInputUI.");
            SetListening(false);
        }

        /// <summary>
        /// Ждёт, пока движок поднимется, и собирает проигрыватель.
        /// </summary>
        public static async Awaitable<NovelScenePlayer> Create(CancellationToken cancellation)
        {
            if (!Engine.Initialized)
                await WaitEngine(cancellation);

            return new NovelScenePlayer();
        }

        /// <summary>
        /// Обрывает активную сцену и снимает заглушку ввода с движка новеллы.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            Stop();
            _input.RemoveMuter(this);
        }

        /// <summary>
        /// Играет сцену и ждёт её конца. Сцену оборвали, пока она грузилась, — загрузившаяся сразу останавливается.
        /// </summary>
        public async Awaitable<bool> Play(string scene)
        {
            if (_scene != null)
                throw new InvalidOperationException($"Сцена '{scene}' не запущена: уже идёт другая сцена.");

            var ending = new AwaitableCompletionSource<bool>();
            _scene = ending;
            _ending = false;
            _timeScaleBeforeScene = Time.timeScale;
            _state.PurgeRollbackData();
            _player.OnStop += OnStop;
            SetListening(true);

            try
            {
                await _player.MainTrack.LoadAndPlay(scene);
            }
            catch
            {
                if (ending == _scene)
                    Finish(false);

                throw;
            }

            if (_scene != ending)
                _player.MainTrack.Stop();

            return await ending.Awaitable;
        }

        /// <summary>
        /// Обрывает идущую сцену.
        /// </summary>
        public void Stop()
        {
            if (_scene == null)
                return;

            _player.MainTrack.Stop();
            Finish(false);
        }

        /// <summary>
        /// Немедленно прерывает идущую сцену, отключает ввод, пропуск, автопоказ и откат,
        /// прячет всех актёров и интерфейс диалога без сброса переменных сценария и завершает ожидание сцены ложью.
        /// </summary>
        public async Awaitable StopAndHideAsync()
        {
            if (_interrupting != null)
            {
                await _interrupting.Awaitable;
                return;
            }

            if (_scene == null)
                return;

            var scene = _scene;
            var interrupting = new AwaitableCompletionSource();
            _interrupting = interrupting;
            _ending = true;
            _player.OnStop -= OnStop;
            _player.MainTrack.Stop();
            _player.SetSkip(false);
            _player.SetAutoPlay(false);
            SetListening(false);
            _state.PurgeRollbackData();
            ReleaseUnholdWaiter();
            Time.timeScale = _timeScaleBeforeScene;

            try
            {
                await _stage.HideAllActors(immediate: true);
            }
            finally
            {
                if (scene == _scene)
                    Finish(false);

                if (_interrupting == interrupting)
                    _interrupting = null;

                interrupting.TrySetResult();
            }
        }

        /// <summary>
        /// Придерживает сцены: выключает ввод движка, пропуск и автопоказ. Отпускает: возвращает идущей сцене ввод
        /// и автопоказ, если он шёл, либо разрешает завершение сцены, если она уже прячет актёров.
        /// </summary>
        public void Hold(bool hold)
        {
            if (_held == hold)
                return;

            _held = hold;

            if (hold)
            {
                _autoPlayBeforeHold = _player.AutoPlaying;
                _player.SetAutoPlay(false);
                _player.SetSkip(false);
            }
            else
            {
                ReleaseUnholdWaiter();
            }

            if (_scene == null || _ending)
                return;

            SetListening(true);

            if (!hold && _autoPlayBeforeHold)
                _player.SetAutoPlay(true);
        }

        /// <summary>
        /// Сбрасывает движок: актёров, выбор, звук и переменные сценария.
        /// </summary>
        public async Awaitable Reset()
        {
            await _state.ResetState();
            SetListening(false);
        }

        /// <summary>
        /// Читает переменную сценария по имени.
        /// </summary>
        public bool TryReadVariable(string name, out SceneVariable variable) => _variables.TryRead(name, out variable);

        /// <summary>
        /// Записывает переменную сценария.
        /// </summary>
        public void WriteVariable(SceneVariable variable) => _variables.Write(variable);

        /// <summary>
        /// Снимает все переменные сценария.
        /// </summary>
        public IReadOnlyList<SceneVariable> TakeVariables() => _variables.Take();

        /// <summary>
        /// Возвращает переменные сценария из сохранения.
        /// </summary>
        public void RestoreVariables(IReadOnlyList<SceneVariable> variables) => _variables.Restore(variables);

        /// <summary>
        /// Ждёт события движка «поднялся».
        /// </summary>
        private static async Awaitable WaitEngine(CancellationToken cancellation)
        {
            var ready = new AwaitableCompletionSource();
            Action onReady = () => ready.TrySetResult();
            Engine.OnInitializationFinished += onReady;

            try
            {
                using (cancellation.Register(() => ready.TrySetCanceled()))
                    await ready.Awaitable;
            }
            finally
            {
                Engine.OnInitializationFinished -= onReady;
            }
        }

        /// <summary>
        /// Главный трек движка остановился: конец сцены проверяется через кадр (вынужденно для переходов и выбора Naninovel).
        /// </summary>
        private void OnStop(IScriptTrack track)
        {
            if (track != _player.MainTrack || _ending || _scene == null)
                return;

            ConfirmEnd(_scene).Forget();
        }

        /// <summary>
        /// Через кадр фиксирует конец сцены, сразу закрывает ввод и откат, прячет актёров и при паузе ждёт её снятия.
        /// Сбой сокрытия сцену не подвешивает: она завершается, ошибка уходит в лог.
        /// </summary>
        private async Awaitable ConfirmEnd(AwaitableCompletionSource<bool> scene)
        {
            await Awaitable.NextFrameAsync();

            if (scene == null || scene != _scene || _ending || _player.Playing || _stage.IsChoiceShown())
                return;

            _ending = true;
            SetListening(false);
            _state.PurgeRollbackData();

            try
            {
                await _stage.HideAllActors();

                while (_held && scene == _scene)
                    await WaitUnhold();
            }
            finally
            {
                if (scene == _scene)
                    Finish(true);
            }
        }

        /// <summary>
        /// Завершает идущую сцену с указанным итогом и возвращает движок в покой.
        /// </summary>
        private void Finish(bool completed)
        {
            var scene = _scene;
            _scene = null;
            _ending = false;
            _autoPlayBeforeHold = false;
            ReleaseUnholdWaiter();
            _player.OnStop -= OnStop;
            _player.SetSkip(false);
            _player.SetAutoPlay(false);
            _state.PurgeRollbackData();
            SetListening(false);
            Time.timeScale = _timeScaleBeforeScene;
            scene.TrySetResult(completed);
        }

        /// <summary>
        /// Ожидает снятия паузы или прерывания сцены.
        /// </summary>
        private Awaitable WaitUnhold()
        {
            _unheld ??= new AwaitableCompletionSource();
            return _unheld.Awaitable;
        }

        /// <summary>
        /// Завершает активное ожидание снятия паузы, если оно есть.
        /// </summary>
        private void ReleaseUnholdWaiter()
        {
            if (_unheld == null)
                return;

            var waiter = _unheld;
            _unheld = null;
            waiter.TrySetResult();
        }

        /// <summary>
        /// Включает или выключает всё, чем движок слушает игрока: клавиши и щелчок «дальше». Придержанная сцена
        /// клавиш не слышит.
        /// </summary>
        private void SetListening(bool listening)
        {
            _input.Enabled = listening && !_held;
            _continueInput.Visible = listening;
        }
    }
}
