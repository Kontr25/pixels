using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarterKit.Tooltips
{
    /// <summary>
    /// Базовая запись каталога подсказок: хранит уникальный идентификатор подсказки.
    /// Конкретные типы подсказок наследуют этот класс и добавляют свои поля.
    /// </summary>
    [Serializable]
    public abstract class TooltipEntry
    {
        /// <summary>
        /// Уникальный идентификатор подсказки в пределах общего конфига подсказок.
        /// </summary>
        [SerializeField, Tooltip("Уникальный идентификатор подсказки. По нему триггер запрашивает показ.")]
        private string _id;

        /// <summary>
        /// Уникальный идентификатор подсказки.
        /// </summary>
        public string Id => _id;

        /// <summary>
        /// Проверяет корректность полей записи и дописывает найденные проблемы в список.
        /// </summary>
        public virtual void Validate(List<string> problems, string context)
        {
            if (string.IsNullOrWhiteSpace(_id))
                problems.Add($"{context}: пустой идентификатор подсказки");
        }
    }
}
