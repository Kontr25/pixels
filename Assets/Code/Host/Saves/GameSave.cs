using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Host
{
    /// <summary>
    /// Сохранение игры: какая сцена идёт и какими были переменные сценария в её начале.
    /// </summary>
    [Serializable]
    public sealed class GameSave
    {
        /// <summary>
        /// Имя сцены в файле сохранения.
        /// </summary>
        [SerializeField] private string _scene;

        /// <summary>
        /// Переменные сценария в файле сохранения.
        /// </summary>
        [SerializeField] private List<SceneVariable> _variables;

        /// <summary>
        /// Складывает сохранение начала сцены.
        /// </summary>
        public GameSave(string scene, IReadOnlyList<SceneVariable> variables)
        {
            _scene = scene;
            _variables = new List<SceneVariable>(variables);
        }

        /// <summary>
        /// Сцена, с начала которой игра продолжится.
        /// </summary>
        public string Scene => _scene;

        /// <summary>
        /// Переменные сценария, какими они были в начале сцены.
        /// </summary>
        public IReadOnlyList<SceneVariable> Variables => _variables;
    }
}
