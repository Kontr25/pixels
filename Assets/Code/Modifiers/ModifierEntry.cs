using System;
using UnityEngine;

namespace Game.Modifiers
{
    /// <summary>
    /// Атомарное описание одной правки параметра визита: целевой параметр, операция, числовое значение
    /// и необязательный ключ источника для диагностики и подсказок. В runtime неизменяем.
    /// </summary>
    [Serializable]
    public sealed class ModifierEntry
    {
        /// <summary>
        /// Целевой параметр визита.
        /// </summary>
        [SerializeField, Tooltip("Параметр визита, на который влияет модификатор.")]
        private ModifierTarget _target;

        /// <summary>
        /// Режим применения значения: процент от базы или плоская добавка.
        /// </summary>
        [SerializeField, Tooltip("Percent — проценты от базы (25 = +25%); Flat — плоская добавка поверх базы.")]
        private ModifierOperation _operation;

        /// <summary>
        /// Числовое значение правки (конечное число, может быть отрицательным).
        /// </summary>
        [SerializeField, Tooltip("Числовое значение модификатора (может быть отрицательным).")]
        private float _value;

        /// <summary>
        /// Необязательный идентификатор источника модификатора для диагностики и будущих подсказок.
        /// </summary>
        [SerializeField, Tooltip("Необязательный ключ источника (например, order:ord_01 или outfit:maid).")]
        private string _sourceKey = string.Empty;

        /// <summary>
        /// Создаёт пустую запись модификатора для сериализации Unity.
        /// </summary>
        public ModifierEntry()
        {
        }

        /// <summary>
        /// Создаёт настроенную запись модификатора.
        /// </summary>
        public ModifierEntry(
            ModifierTarget target,
            ModifierOperation operation,
            float value,
            string sourceKey = "")
        {
            _target = target;
            _operation = operation;
            _value = value;
            _sourceKey = sourceKey ?? string.Empty;
        }

        /// <summary>
        /// Целевой параметр визита.
        /// </summary>
        public ModifierTarget Target => _target;

        /// <summary>
        /// Способ применения значения (процент или плоская добавка).
        /// </summary>
        public ModifierOperation Operation => _operation;

        /// <summary>
        /// Числовое значение модификатора.
        /// </summary>
        public float Value => _value;

        /// <summary>
        /// Идентификатор источника модификатора (всегда не null).
        /// </summary>
        public string SourceKey => _sourceKey ?? string.Empty;

        /// <summary>
        /// Возвращает копию записи, подставляя запасной ключ источника, если собственный ключ не задан.
        /// </summary>
        public ModifierEntry WithFallbackSourceKey(string fallbackSourceKey)
        {
            var resolvedKey = !string.IsNullOrEmpty(_sourceKey)
                ? _sourceKey
                : fallbackSourceKey ?? string.Empty;
            return new ModifierEntry(_target, _operation, _value, resolvedKey);
        }

        /// <summary>
        /// Создаёт независимую копию записи модификатора.
        /// </summary>
        public ModifierEntry Clone()
        {
            return new ModifierEntry(_target, _operation, _value, SourceKey);
        }
    }
}
