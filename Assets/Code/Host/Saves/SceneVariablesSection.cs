using System;
using System.Collections.Generic;
using Game.Player;
using UnityEngine;

namespace Game.Host
{
    /// <summary>
    /// Раздел переменных сценария внутри модели игрока: хранит локальные переменные Naninovel
    /// для единого атомарного снимка состояния игры. При восстановлении выправляет недоверенные данные:
    /// пустые и повторяющиеся имена отбрасываются, неизвестный род значения приводится к тексту.
    /// </summary>
    public sealed class SceneVariablesSection : IPlayerStateSection
    {
        /// <summary>
        /// Постоянный ключ раздела в сохранении игрока.
        /// </summary>
        public const string SectionKey = "scene_variables";

        /// <summary>
        /// Стартовое плоское состояние раздела для новой игры (переменных нет).
        /// </summary>
        private static readonly string EmptyPayload = JsonUtility.ToJson(new SceneVariablesSnapshot());

        /// <summary>
        /// Переменные сценария, запомненные перед записью или восстановленные из снимка.
        /// </summary>
        private readonly List<SceneVariable> _variables = new List<SceneVariable>();

        /// <summary>
        /// Постоянный ключ раздела в сохранении.
        /// </summary>
        public string Key => SectionKey;

        /// <summary>Тип снимка для проверки полей до восстановления раздела.</summary>
        public System.Type PayloadType => typeof(SceneVariablesSnapshot);

        /// <summary>
        /// Стартовое состояние раздела для новой игры.
        /// </summary>
        public string StartingPayload => EmptyPayload;

        /// <summary>
        /// Текущий список переменных сценария только на чтение.
        /// </summary>
        public IReadOnlyList<SceneVariable> Variables => _variables;

        /// <summary>
        /// Запоминает снимок переменных, снятый с проигрывателя сцен перед сохранением.
        /// </summary>
        public void Keep(IReadOnlyList<SceneVariable> variables)
        {
            _variables.Clear();

            if (variables == null)
                return;

            for (var index = 0; index < variables.Count; index++)
                _variables.Add(variables[index]);
        }

        /// <summary>
        /// Сериализует переменные сценария в плоскую строку JSON.
        /// </summary>
        public string WritePayload()
        {
            var snapshot = new SceneVariablesSnapshot();

            for (var index = 0; index < _variables.Count; index++)
            {
                var variable = _variables[index];
                snapshot.Variables.Add(new SceneVariableSnapshot
                {
                    Name = variable.Name,
                    Kind = (int)variable.Kind,
                    Value = variable.Value
                });
            }

            return JsonUtility.ToJson(snapshot);
        }

        /// <summary>
        /// Восстанавливает переменные сценария из плоской строки JSON с проверкой имён и родов.
        /// </summary>
        public void ReadPayload(string payload)
        {
            _variables.Clear();

            if (string.IsNullOrWhiteSpace(payload))
                return;

            SceneVariablesSnapshot snapshot;

            try
            {
                snapshot = JsonUtility.FromJson<SceneVariablesSnapshot>(payload);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Раздел '{SectionKey}': не удалось прочитать переменные сценария ({exception.Message}).");
                return;
            }

            if (snapshot?.Variables == null)
                return;

            for (var index = 0; index < snapshot.Variables.Count; index++)
                Accept(snapshot.Variables[index]);
        }

        /// <summary>
        /// Принимает одну строку переменной, отбрасывая пустые и повторяющиеся имена.
        /// </summary>
        private void Accept(SceneVariableSnapshot line)
        {
            if (line == null || string.IsNullOrEmpty(line.Name))
            {
                Debug.LogWarning($"Раздел '{SectionKey}': строка без имени переменной отброшена.");
                return;
            }

            if (Contains(line.Name))
            {
                Debug.LogWarning($"Раздел '{SectionKey}': переменная '{line.Name}' повторяется, повтор отброшен.");
                return;
            }

            _variables.Add(new SceneVariable(line.Name, ReadKind(line), line.Value ?? string.Empty));
        }

        /// <summary>
        /// Проверяет род значения переменной; неизвестный род приводится к тексту с предупреждением.
        /// </summary>
        private static SceneVariableKind ReadKind(SceneVariableSnapshot line)
        {
            if (Enum.IsDefined(typeof(SceneVariableKind), line.Kind))
                return (SceneVariableKind)line.Kind;

            Debug.LogWarning(
                $"Раздел '{SectionKey}': у переменной '{line.Name}' неизвестный род {line.Kind}, взят текст.");
            return SceneVariableKind.Text;
        }

        /// <summary>
        /// Проверяет наличие переменной с таким именем без учёта регистра.
        /// </summary>
        private bool Contains(string name)
        {
            for (var index = 0; index < _variables.Count; index++)
                if (string.Equals(_variables[index].Name, name, StringComparison.OrdinalIgnoreCase))
                    return true;

            return false;
        }

        /// <summary>
        /// Плоская обёртка списка переменных для сериализации через <see cref="JsonUtility"/>.
        /// </summary>
        [Serializable]
        private sealed class SceneVariablesSnapshot
        {
            /// <summary>
            /// Сериализуемый список переменных.
            /// </summary>
            public List<SceneVariableSnapshot> Variables = new List<SceneVariableSnapshot>();
        }

        /// <summary>
        /// Плоская запись одной переменной сценария для сериализации через <see cref="JsonUtility"/>.
        /// </summary>
        [Serializable]
        private sealed class SceneVariableSnapshot
        {
            /// <summary>
            /// Имя переменной.
            /// </summary>
            public string Name;

            /// <summary>
            /// Числовой код рода значения.
            /// </summary>
            public int Kind;

            /// <summary>
            /// Значение переменной строкой.
            /// </summary>
            public string Value;
        }
    }
}
