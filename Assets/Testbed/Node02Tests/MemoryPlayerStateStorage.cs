using System;
using System.Collections.Generic;
using Game.Host;
using Game.Player;
using UnityEngine;

namespace Game.Node02.Tests
{
    /// <summary>
    /// Временная реализация носителя снимков в памяти для автопроверок без обращения к диску.
    /// Позволяет считать записи, задерживать первую запись для проверки схлопывания очереди
    /// и подкладывать повреждённый JSON контрольных точек.
    /// </summary>
    internal sealed class MemoryPlayerStateStorage : IPlayerStateStorage
    {
        /// <summary>
        /// Хранимые JSON-строки контрольных точек по идентификатору.
        /// </summary>
        private readonly Dictionary<string, string> _checkpoints =
            new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// JSON активного автосохранения.
        /// </summary>
        private string _autosaveJson;

        /// <summary>
        /// JSON служебной точки начала финального дня.
        /// </summary>
        private string _finalDayStartJson;

        /// <summary>
        /// Число выполненных записей автосохранения.
        /// </summary>
        public int AutosaveWriteCount { get; private set; }

        /// <summary>Имитирует отказ при записи защитной точки.</summary>
        public bool FailFinalWrite { get; set; }

        /// <summary>
        /// Принудительно проваливать следующую запись автосохранения.
        /// </summary>
        public bool FailNextAutosaveWrite { get; set; }

        /// <summary>
        /// Барьер для приостановки текущей записи автосохранения (для проверки очереди).
        /// </summary>
        public AwaitableCompletionSource AutosaveWriteGate { get; set; }

        /// <summary>
        /// Проверяет наличие валидного автосохранения в памяти.
        /// </summary>
        public Awaitable<bool> HasAutosaveAsync()
        {
            var valid = !string.IsNullOrEmpty(_autosaveJson)
                && PlayerSnapshotCheck.ParseAndCheck(_autosaveJson).Result == PlayerStateReadResult.Ok;
            return Completed(valid);
        }

        /// <summary>
        /// Записывает снимок автосохранения в память (с опциональной задержкой на барьере).
        /// </summary>
        public async Awaitable<bool> WriteAutosaveAsync(PlayerStateSnapshot snapshot)
        {
            if (snapshot == null)
                throw new ArgumentNullException(nameof(snapshot));

            var gate = AutosaveWriteGate;

            if (gate != null)
            {
                AutosaveWriteGate = null;
                await gate.Awaitable;
            }

            if (FailNextAutosaveWrite)
            {
                FailNextAutosaveWrite = false;
                return false;
            }

            AutosaveWriteCount++;
            _autosaveJson = JsonUtility.ToJson(snapshot);
            return true;
        }

        /// <summary>
        /// Читает и проверяет автосохранение из памяти.
        /// </summary>
        public Awaitable<PlayerStateRead> ReadAutosaveAsync()
        {
            if (string.IsNullOrEmpty(_autosaveJson))
                return Completed(PlayerStateRead.Missing());

            return Completed(PlayerSnapshotCheck.ParseAndCheck(_autosaveJson));
        }

        /// <summary>
        /// Записывает служебную точку начала финального дня в память.
        /// </summary>
        public Awaitable<bool> WriteFinalDayStartAsync(PlayerStateSnapshot snapshot)
        {
            if (snapshot == null)
                throw new ArgumentNullException(nameof(snapshot));

            if (FailFinalWrite)
                return Completed(false);

            _finalDayStartJson = JsonUtility.ToJson(snapshot);
            return Completed(true);
        }

        /// <summary>
        /// Читает и проверяет служебную точку начала финального дня из памяти.
        /// </summary>
        public Awaitable<PlayerStateRead> ReadFinalDayStartAsync()
        {
            if (string.IsNullOrEmpty(_finalDayStartJson))
                return Completed(PlayerStateRead.Missing());

            return Completed(PlayerSnapshotCheck.ParseAndCheck(_finalDayStartJson));
        }

        /// <summary>
        /// Записывает контрольную точку в память после проверки идентификатора.
        /// </summary>
        public Awaitable<bool> WriteCheckpointAsync(string checkpointId, PlayerStateSnapshot snapshot)
        {
            if (snapshot == null)
                throw new ArgumentNullException(nameof(snapshot));

            if (!PlayerSaveLayout.IsValidCheckpointId(checkpointId))
                return Completed(false);

            _checkpoints[checkpointId] = JsonUtility.ToJson(snapshot);
            return Completed(true);
        }

        /// <summary>
        /// Читает и проверяет контрольную точку из памяти.
        /// </summary>
        public Awaitable<PlayerStateRead> ReadCheckpointAsync(string checkpointId)
        {
            if (!PlayerSaveLayout.IsValidCheckpointId(checkpointId))
                return Completed(PlayerStateRead.Unreadable("недопустимый идентификатор"));

            if (!_checkpoints.TryGetValue(checkpointId, out var json))
                return Completed(PlayerStateRead.Missing());

            return Completed(PlayerSnapshotCheck.ParseAndCheck(json));
        }

        /// <summary>
        /// Удаляет контрольную точку из памяти.
        /// </summary>
        public Awaitable<bool> DeleteCheckpointAsync(string checkpointId)
        {
            if (!PlayerSaveLayout.IsValidCheckpointId(checkpointId))
                return Completed(false);

            _checkpoints.Remove(checkpointId);
            return Completed(true);
        }

        /// <summary>
        /// Очищает все сохранённые снимки в памяти.
        /// </summary>
        public Awaitable<bool> ClearAllAsync()
        {
            _autosaveJson = null;
            _finalDayStartJson = null;
            _checkpoints.Clear();
            return Completed(true);
        }

        /// <summary>
        /// Подкладывает произвольный сырой JSON в контрольную точку для проверки реакции на порчу.
        /// </summary>
        public void InjectRawCheckpoint(string checkpointId, string rawJson)
        {
            _checkpoints[checkpointId] = rawJson;
        }

        /// <summary>
        /// Подкладывает произвольный сырой JSON в автосохранение для проверки реакции на порчу.
        /// </summary>
        public void InjectRawAutosave(string rawJson)
        {
            _autosaveJson = rawJson;
        }

        /// <summary>
        /// Проверяет, хранится ли контрольная точка в памяти.
        /// </summary>
        public bool HasRawCheckpoint(string checkpointId)
        {
            return _checkpoints.ContainsKey(checkpointId);
        }

        /// <summary>
        /// Возвращает уже завершённое ожидание со значением.
        /// </summary>
        private static Awaitable<T> Completed<T>(T value)
        {
            var source = new AwaitableCompletionSource<T>();
            source.SetResult(value);
            return source.Awaitable;
        }
    }

    /// <summary>
    /// Временная заглушка проигрывателя сцен для проверки переноса переменных сценария через хозяина.
    /// </summary>
    internal sealed class FakeScenePlayer : IScenePlayer
    {
        /// <summary>
        /// Текущие локальные переменные сценария.
        /// </summary>
        private readonly List<SceneVariable> _variables = new List<SceneVariable>();

        /// <summary>
        /// Сколько раз вызывался сброс проигрывателя.
        /// </summary>
        public int ResetCount { get; private set; }

        /// <summary>
        /// Мгновенно завершает сцену успехом.
        /// </summary>
        public Awaitable<bool> Play(string scene)
        {
            var source = new AwaitableCompletionSource<bool>();
            source.SetResult(true);
            return source.Awaitable;
        }

        /// <summary>
        /// Ничего не делает для заглушки.
        /// </summary>
        public void Stop()
        {
        }

        /// <summary>
        /// Мгновенно завершает прерывание для заглушки без очистки переменных.
        /// </summary>
        public Awaitable StopAndHideAsync()
        {
            var source = new AwaitableCompletionSource();
            source.SetResult();
            return source.Awaitable;
        }

        /// <summary>
        /// Ничего не делает для заглушки.
        /// </summary>
        public void Hold(bool hold)
        {
        }

        /// <summary>
        /// Очищает переменные сценария и увеличивает счётчик сбросов.
        /// </summary>
        public Awaitable Reset()
        {
            ResetCount++;
            _variables.Clear();
            var source = new AwaitableCompletionSource();
            source.SetResult();
            return source.Awaitable;
        }

        /// <summary>
        /// Читает переменную сценария по имени без учёта регистра.
        /// </summary>
        public bool TryReadVariable(string name, out SceneVariable variable)
        {
            for (var index = 0; index < _variables.Count; index++)
            {
                if (string.Equals(_variables[index].Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    variable = _variables[index];
                    return true;
                }
            }

            variable = default;
            return false;
        }

        /// <summary>
        /// Записывает или обновляет переменную сценария.
        /// </summary>
        public void WriteVariable(SceneVariable variable)
        {
            for (var index = 0; index < _variables.Count; index++)
            {
                if (string.Equals(_variables[index].Name, variable.Name, StringComparison.OrdinalIgnoreCase))
                {
                    _variables[index] = variable;
                    return;
                }
            }

            _variables.Add(variable);
        }

        /// <summary>
        /// Возвращает копию списка текущих переменных.
        /// </summary>
        public IReadOnlyList<SceneVariable> TakeVariables()
        {
            return new List<SceneVariable>(_variables);
        }

        /// <summary>
        /// Восстанавливает переменные сценария из переданного списка.
        /// </summary>
        public void RestoreVariables(IReadOnlyList<SceneVariable> variables)
        {
            _variables.Clear();

            if (variables == null)
                return;

            for (var index = 0; index < variables.Count; index++)
                _variables.Add(variables[index]);
        }
    }
}
