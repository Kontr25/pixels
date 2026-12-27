using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Ids
{
    /// <summary>
    /// Привязка вида поля к категориям каталога: определяет, из каких категорий поле берёт допустимые ключи.
    /// </summary>
    [Serializable]
    public sealed class IdFieldBinding
    {
        /// <summary>
        /// Вид поля, к которому относится привязка.
        /// </summary>
        [SerializeField, Tooltip("Вид поля: какую сущность называет ключ в этом поле.")]
        private IdFieldKind _field;

        /// <summary>
        /// Названия категорий, из которых поле берёт список допустимых ключей.
        /// </summary>
        [SerializeField, Tooltip("Названия категорий каталога, из которых поле берёт список.")]
        private List<string> _categories = new List<string>();

        /// <summary>
        /// Создаёт пустую привязку для сериализации Unity.
        /// </summary>
        public IdFieldBinding()
        {
        }

        /// <summary>
        /// Создаёт привязку вида поля к указанным категориям.
        /// </summary>
        public IdFieldBinding(IdFieldKind field, IEnumerable<string> categories)
        {
            _field = field;
            _categories = categories != null ? new List<string>(categories) : new List<string>();
        }

        /// <summary>
        /// Вид поля.
        /// </summary>
        public IdFieldKind Field => _field;

        /// <summary>
        /// Названия категорий, из которых поле берёт список.
        /// </summary>
        public IReadOnlyList<string> Categories => _categories.AsReadOnly();

        /// <summary>
        /// Дописывает поломки привязки: отсутствие категорий, пустое имя категории и повтор внутри привязки.
        /// </summary>
        public void CollectProblems(List<string> problems)
        {
            if (problems == null)
                throw new ArgumentNullException(nameof(problems));

            if (_categories.Count == 0)
                problems.Add($"у поля '{_field}' не задана ни одна категория");

            for (var index = 0; index < _categories.Count; index++)
            {
                var category = _categories[index];

                if (string.IsNullOrWhiteSpace(category))
                {
                    problems.Add($"у поля '{_field}' категория {index} не названа");
                    continue;
                }

                if (IsRepeated(index))
                    problems.Add($"у поля '{_field}' категория '{category}' повторяется");
            }
        }

        /// <summary>
        /// Встречалось ли название категории в строках перед указанной позицией.
        /// </summary>
        private bool IsRepeated(int index)
        {
            var category = _categories[index];

            for (var earlier = 0; earlier < index; earlier++)
                if (string.Equals(_categories[earlier], category, StringComparison.Ordinal))
                    return true;

            return false;
        }
    }
}
