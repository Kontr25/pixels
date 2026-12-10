using System;
using UnityEngine;

namespace Game.Host
{
    /// <summary>
    /// Переменная сценария: имя, род значения и само значение строкой. Переменные заводит сценарист; игра только
    /// переносит их между сохранением и проигрывателем сцен и внутрь значения не заглядывает.
    /// </summary>
    [Serializable]
    public struct SceneVariable
    {
        /// <summary>
        /// Имя переменной в файле сохранения.
        /// </summary>
        [SerializeField] private string _name;

        /// <summary>
        /// Род значения в файле сохранения.
        /// </summary>
        [SerializeField] private SceneVariableKind _kind;

        /// <summary>
        /// Значение в файле сохранения.
        /// </summary>
        [SerializeField] private string _value;

        /// <summary>
        /// Складывает переменную сценария.
        /// </summary>
        public SceneVariable(string name, SceneVariableKind kind, string value)
        {
            _name = name;
            _kind = kind;
            _value = value;
        }

        /// <summary>
        /// Имя переменной, как она названа в сценарии.
        /// </summary>
        public string Name => _name;

        /// <summary>
        /// Род значения.
        /// </summary>
        public SceneVariableKind Kind => _kind;

        /// <summary>
        /// Значение строкой. Число и флаг записаны так, как их понимает проигрыватель сцен.
        /// </summary>
        public string Value => _value;
    }
}
