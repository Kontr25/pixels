using System.Collections.Generic;
using Game.Host;
using Game.Player;
using UnityEngine;

namespace Game.Node03.Tests
{
    /// <summary>
    /// Временный носитель снимков в памяти для EditMode-проверок Узла 03 без касания файловой системы.
    /// </summary>
    internal sealed class Node03MemoryStorage : IPlayerStateStorage
    {
        /// <summary>
        /// Последний записанный снимок автосохранения.
        /// </summary>
        private PlayerStateSnapshot _autosave;

        /// <summary>
        /// Служебный снимок начала финального дня.
        /// </summary>
        private PlayerStateSnapshot _finalDayStart;

        /// <summary>
        /// Записанные контрольные точки в памяти.
        /// </summary>
        private readonly Dictionary<string, PlayerStateSnapshot> _checkpoints =
            new Dictionary<string, PlayerStateSnapshot>();

        /// <summary>
        /// Сколько раз было записано автосохранение.
        /// </summary>
        public int AutosaveWriteCount { get; private set; }

        /// <summary>
        /// Последний записанный снимок автосохранения.
        /// </summary>
        public PlayerStateSnapshot LastAutosave => _autosave;

        /// <summary>
        /// Проверяет наличие автосохранения в памяти.
        /// </summary>
        public Awaitable<bool> HasAutosaveAsync() => Completed(_autosave != null);

        /// <summary>
        /// Возвращает записанный снимок автосохранения.
        /// </summary>
        public Awaitable<PlayerStateRead> ReadAutosaveAsync()
        {
            return Completed(_autosave == null
                ? PlayerStateRead.Missing()
                : PlayerStateRead.Ok(Clone(_autosave)));
        }

        /// <summary>
        /// Сохраняет снимок автосохранения в памяти и увеличивает счётчик записей.
        /// </summary>
        public Awaitable<bool> WriteAutosaveAsync(PlayerStateSnapshot snapshot)
        {
            _autosave = Clone(snapshot);
            AutosaveWriteCount++;
            return Completed(true);
        }

        /// <summary>
        /// Читает служебную точку начала финального дня.
        /// </summary>
        public Awaitable<PlayerStateRead> ReadFinalDayStartAsync()
        {
            return Completed(_finalDayStart == null
                ? PlayerStateRead.Missing()
                : PlayerStateRead.Ok(Clone(_finalDayStart)));
        }

        /// <summary>
        /// Записывает служебную точку начала финального дня.
        /// </summary>
        public Awaitable<bool> WriteFinalDayStartAsync(PlayerStateSnapshot snapshot)
        {
            _finalDayStart = Clone(snapshot);
            return Completed(true);
        }

        /// <summary>
        /// Читает именованную контрольную точку из памяти.
        /// </summary>
        public Awaitable<PlayerStateRead> ReadCheckpointAsync(string checkpointId)
        {
            if (!_checkpoints.TryGetValue(checkpointId, out var snapshot))
                return Completed(PlayerStateRead.Missing());

            return Completed(PlayerStateRead.Ok(Clone(snapshot)));
        }

        /// <summary>
        /// Записывает именованную контрольную точку в память.
        /// </summary>
        public Awaitable<bool> WriteCheckpointAsync(string checkpointId, PlayerStateSnapshot snapshot)
        {
            _checkpoints[checkpointId] = Clone(snapshot);
            return Completed(true);
        }

        /// <summary>
        /// Удаляет именованную контрольную точку из памяти.
        /// </summary>
        public Awaitable<bool> DeleteCheckpointAsync(string checkpointId)
        {
            _checkpoints.Remove(checkpointId);
            return Completed(true);
        }

        /// <summary>
        /// Очищает все сохранения в памяти.
        /// </summary>
        public Awaitable<bool> ClearAllAsync()
        {
            _autosave = null;
            _finalDayStart = null;
            _checkpoints.Clear();
            return Completed(true);
        }

        /// <summary>
        /// Возвращает завершённый <see cref="Awaitable{T}"/> с указанным значением.
        /// </summary>
        private static Awaitable<T> Completed<T>(T value)
        {
            var source = new AwaitableCompletionSource<T>();
            source.SetResult(value);
            return source.Awaitable;
        }

        /// <summary>
        /// Глубоко копирует снимок через JSON-сериализацию.
        /// </summary>
        private static PlayerStateSnapshot Clone(PlayerStateSnapshot snapshot)
        {
            return JsonUtility.FromJson<PlayerStateSnapshot>(JsonUtility.ToJson(snapshot));
        }
    }

    /// <summary>
    /// Минимальный фиктивный проигрыватель сцен для EditMode-проверок Узла 03.
    /// </summary>
    internal sealed class Node03FakeScenePlayer : IScenePlayer
    {
        /// <summary>
        /// Буфер переменных сценария в памяти.
        /// </summary>
        private readonly Dictionary<string, SceneVariable> _variables = new Dictionary<string, SceneVariable>();

        /// <summary>
        /// Немедленно завершает проигрывание сцены успешно.
        /// </summary>
        public Awaitable<bool> Play(string scene)
        {
            var source = new AwaitableCompletionSource<bool>();
            source.SetResult(true);
            return source.Awaitable;
        }

        /// <summary>
        /// Заглушка паузы сцены.
        /// </summary>
        public void Hold(bool pause)
        {
        }

        /// <summary>
        /// Заглушка остановки сцены.
        /// </summary>
        public void Stop()
        {
        }

        /// <summary>
        /// Мгновенно завершает прерывание сцены без очистки переменных.
        /// </summary>
        public Awaitable StopAndHideAsync()
        {
            var source = new AwaitableCompletionSource();
            source.SetResult();
            return source.Awaitable;
        }

        /// <summary>
        /// Очищает буфер переменных.
        /// </summary>
        public Awaitable Reset()
        {
            _variables.Clear();
            var source = new AwaitableCompletionSource();
            source.SetResult();
            return source.Awaitable;
        }

        /// <summary>
        /// Читает переменную сценария по имени.
        /// </summary>
        public bool TryReadVariable(string name, out SceneVariable variable)
        {
            return _variables.TryGetValue(name, out variable);
        }

        /// <summary>
        /// Записывает переменную сценария в память.
        /// </summary>
        public void WriteVariable(SceneVariable variable)
        {
            _variables[variable.Name] = variable;
        }

        /// <summary>
        /// Возвращает снимок всех записанных переменных.
        /// </summary>
        public IReadOnlyList<SceneVariable> TakeVariables()
        {
            return new List<SceneVariable>(_variables.Values);
        }

        /// <summary>
        /// Восстанавливает переменные из снимка.
        /// </summary>
        public void RestoreVariables(IReadOnlyList<SceneVariable> variables)
        {
            _variables.Clear();

            if (variables == null)
                return;

            for (var index = 0; index < variables.Count; index++)
                _variables[variables[index].Name] = variables[index];
        }
    }
}
