using System.Collections.Generic;
using System.Globalization;
using Game.Host;
using Naninovel;
using UnityEngine;

namespace Game.Novel
{
    /// <summary>
    /// Переменные сценария на движке новеллы: снятие всех переменных одной игры и возврат их после сброса.
    /// Переводит значения движка в переменные сценария и обратно — род и значение строкой.
    /// </summary>
    internal sealed class NovelSceneVariables
    {
        /// <summary>
        /// Хозяин переменных сценария.
        /// </summary>
        private readonly ICustomVariableManager _variables;

        /// <summary>
        /// Берёт хозяина переменных у поднятого движка.
        /// </summary>
        public NovelSceneVariables()
        {
            _variables = Engine.GetServiceOrErr<ICustomVariableManager>();
        }

        /// <summary>
        /// Читает переменную сценария по имени.
        /// </summary>
        public bool TryRead(string name, out SceneVariable variable)
        {
            variable = default;

            if (string.IsNullOrEmpty(name) || !_variables.VariableExists(name))
                return false;

            variable = Convert(name, _variables.GetVariableValue(name));
            return true;
        }

        /// <summary>
        /// Пишет переменную сценария. Неизвестное имя заводит переменную.
        /// </summary>
        public void Write(SceneVariable variable)
        {
            if (string.IsNullOrEmpty(variable.Name))
            {
                Debug.LogError("Переменная сценария без имени не записана.");
                return;
            }

            _variables.SetVariableValue(variable.Name, Convert(variable));
        }

        /// <summary>
        /// Снимает все переменные сценария, живущие внутри одной игры.
        /// Глобальные остаются заботой движка и в сохранение игры не попадают.
        /// </summary>
        public IReadOnlyList<SceneVariable> Take()
        {
            var taken = new List<SceneVariable>();

            foreach (var variable in _variables.Variables)
                if (variable.Scope == CustomVariableScope.Local)
                    taken.Add(Convert(variable.Name, variable.Value));

            return taken.ToArray();
        }

        /// <summary>
        /// Возвращает переменные сценария после сброса.
        /// </summary>
        public void Restore(IReadOnlyList<SceneVariable> variables)
        {
            if (variables == null)
                return;

            for (var index = 0; index < variables.Count; index++)
                Write(variables[index]);
        }

        /// <summary>
        /// Переводит значение переменной движка в переменную сценария: род и значение строкой.
        /// </summary>
        private static SceneVariable Convert(string name, CustomVariableValue value)
        {
            switch (value.Type)
            {
                case CustomVariableValueType.Numeric:
                    return new SceneVariable(
                        name, SceneVariableKind.Number, value.Number.ToString(CultureInfo.InvariantCulture));
                case CustomVariableValueType.Boolean:
                    return new SceneVariable(
                        name, SceneVariableKind.Flag, value.Boolean.ToString(CultureInfo.InvariantCulture));
                default:
                    return new SceneVariable(name, SceneVariableKind.Text, value.String);
            }
        }

        /// <summary>
        /// Переводит переменную сценария в значение движка. Значение, не прочитавшееся своим родом,
        /// становится текстом с записью в лог: потерять переменную хуже, чем сохранить её как есть.
        /// </summary>
        private static CustomVariableValue Convert(SceneVariable variable)
        {
            var value = variable.Value ?? string.Empty;

            switch (variable.Kind)
            {
                case SceneVariableKind.Number:
                    if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
                        return new CustomVariableValue(number);

                    break;
                case SceneVariableKind.Flag:
                    if (bool.TryParse(value, out var flag))
                        return new CustomVariableValue(flag);

                    break;
                default:
                    return new CustomVariableValue(value);
            }

            Debug.LogError(
                $"Переменная сценария '{variable.Name}' не прочиталась как {variable.Kind} " +
                $"из значения '{value}': записана текстом.");
            return new CustomVariableValue(value);
        }
    }
}
