using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Подставной персонаж: имя, которое нарративщик пишет в таблице, и переменная сцены, в которую игра
    /// перед сценой кладёт настоящего персонажа Naninovel. В сцене вместо имени пишется переменная;
    /// эмоции проверяются у каждого варианта.
    /// </summary>
    [Serializable]
    public sealed class NarrativeStandIn
    {
        /// <summary>
        /// Имя в таблице: в столбце того, кто говорит, и в командах.
        /// </summary>
        [SerializeField, Tooltip("Имя в таблице: его пишут в столбце того, кто говорит, и в командах.")]
        private string _name;

        /// <summary>
        /// Переменная сцены, в которой лежит настоящий персонаж.
        /// </summary>
        [SerializeField, Tooltip("Переменная сцены: в сцене вместо имени пишется {переменная}, значение кладёт игра.")]
        private string _variable;

        /// <summary>
        /// Персонажи Naninovel, которыми может стать подставной.
        /// </summary>
        [SerializeField, ValueDropdown(nameof(CharacterOptions), IsUniqueList = true),
         Tooltip("Персонажи Naninovel, которыми может стать подставной: их эмоции проверяются.")]
        private List<string> _variants = new List<string>();

        /// <summary>
        /// Возвращает имя в таблице.
        /// </summary>
        public string Name => _name;

        /// <summary>
        /// Возвращает переменную сцены.
        /// </summary>
        public string Variable => _variable;

        /// <summary>
        /// Возвращает персонажей Naninovel, которыми может стать подставной.
        /// </summary>
        public IReadOnlyList<string> Variants => _variants;

        /// <summary>
        /// Пункты выпадающего списка вариантов: персонажи Naninovel.
        /// </summary>
        private IEnumerable<string> CharacterOptions()
        {
            return NaninovelCharacterIds.Collect();
        }
    }
}
