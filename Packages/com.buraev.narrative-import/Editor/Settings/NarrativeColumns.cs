using System;
using UnityEngine;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Заголовки обязательных столбцов листа нарратива. Столбцы ищутся по заголовку первой строки без учёта
    /// регистра и порядка; лишние столбцы не читаются. Заполнены заголовками по правилам листа нарратива.
    /// </summary>
    [Serializable]
    public sealed class NarrativeColumns
    {
        /// <summary>
        /// Столбец ключа реплики.
        /// </summary>
        [SerializeField, Tooltip("Столбец ключа реплики: латиница, цифры, _ и -.")]
        private string _key = "KEY";

        /// <summary>
        /// Столбец имени сцены.
        /// </summary>
        [SerializeField, Tooltip("Столбец имени сцены: строки одной сцены идут подряд.")]
        private string _scriptName = "SCRIPT NAME";

        /// <summary>
        /// Столбец описания: попадает в сцену комментарием над строкой.
        /// </summary>
        [SerializeField, Tooltip("Столбец описания: попадает в сцену комментарием над строкой.")]
        private string _description = "DESCRIPTION";

        /// <summary>
        /// Столбец команд постановки.
        /// </summary>
        [SerializeField, Tooltip("Столбец команд постановки: строки ячейки идут в сцену как есть, с отступами.")]
        private string _commands = "COMMANDS BEFORE ROW";

        /// <summary>
        /// Столбец того, кто говорит.
        /// </summary>
        [SerializeField, Tooltip("Столбец того, кто говорит: персонаж Naninovel, рассказчик, подставной или команда.")]
        private string _person = "PERSON";

        /// <summary>
        /// Столбец эмоции.
        /// </summary>
        [SerializeField, Tooltip("Столбец эмоции: облик персонажа в Naninovel.")]
        private string _emotion = "EMOTION";

        /// <summary>
        /// Возвращает заголовок столбца ключа.
        /// </summary>
        public string Key => _key;

        /// <summary>
        /// Возвращает заголовок столбца имени сцены.
        /// </summary>
        public string ScriptName => _scriptName;

        /// <summary>
        /// Возвращает заголовок столбца описания.
        /// </summary>
        public string Description => _description;

        /// <summary>
        /// Возвращает заголовок столбца команд.
        /// </summary>
        public string Commands => _commands;

        /// <summary>
        /// Возвращает заголовок столбца того, кто говорит.
        /// </summary>
        public string Person => _person;

        /// <summary>
        /// Возвращает заголовок столбца эмоции.
        /// </summary>
        public string Emotion => _emotion;
    }
}
