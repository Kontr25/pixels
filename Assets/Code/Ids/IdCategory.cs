using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Ids
{
    /// <summary>
    /// Категория идентификаторов: название и список строковых ключей. Ничего, кроме строк: ни подписей,
    /// ни описаний — как сущность выглядит на экране, знает её каталог вида, а не справочник ключей.
    /// </summary>
    [Serializable]
    public sealed class IdCategory
    {
        /// <summary>
        /// Название категории: по нему на категорию ссылается привязка вида поля.
        /// </summary>
        [SerializeField, Tooltip("Название категории. По нему на неё ссылается привязка вида поля.")]
        private string _name;

        /// <summary>
        /// Идентификаторы категории.
        /// </summary>
        [SerializeField, Tooltip("Идентификаторы категории. Заведённый идентификатор не переименовывается.")]
        private List<string> _ids = new List<string>();

        /// <summary>
        /// Создаёт пустую категорию для сериализации Unity.
        /// </summary>
        public IdCategory()
        {
        }

        /// <summary>
        /// Создаёт категорию с заданным названием и набором идентификаторов.
        /// </summary>
        public IdCategory(string name, IEnumerable<string> ids)
        {
            _name = name;
            _ids = ids != null ? new List<string>(ids) : new List<string>();
        }

        /// <summary>
        /// Название категории.
        /// </summary>
        public string Name => _name;

        /// <summary>
        /// Идентификаторы категории.
        /// </summary>
        public IReadOnlyList<string> Ids => _ids.AsReadOnly();

        /// <summary>
        /// Есть ли идентификатор в категории.
        /// </summary>
        public bool Contains(string id)
        {
            if (string.IsNullOrEmpty(id))
                return false;

            for (var index = 0; index < _ids.Count; index++)
                if (string.Equals(_ids[index], id, StringComparison.Ordinal))
                    return true;

            return false;
        }

        /// <summary>
        /// Дописывает идентификаторы категории в список, пропуская пустые и уже добавленные.
        /// </summary>
        public void CollectIds(List<string> ids)
        {
            if (ids == null)
                throw new ArgumentNullException(nameof(ids));

            for (var index = 0; index < _ids.Count; index++)
            {
                var id = _ids[index];

                if (string.IsNullOrWhiteSpace(id) || ids.Contains(id))
                    continue;

                ids.Add(id);
            }
        }

        /// <summary>
        /// Дописывает поломки категории: пустой идентификатор и повтор идентификатора внутри неё.
        /// </summary>
        public void CollectProblems(List<string> problems)
        {
            if (problems == null)
                throw new ArgumentNullException(nameof(problems));

            for (var index = 0; index < _ids.Count; index++)
            {
                var id = _ids[index];

                if (string.IsNullOrWhiteSpace(id))
                {
                    problems.Add($"категория '{_name}': идентификатор {index} пустой");
                    continue;
                }

                if (IsRepeated(index))
                    problems.Add($"категория '{_name}': идентификатор '{id}' повторяется");
            }
        }

        /// <summary>
        /// Встречался ли идентификатор в строках перед указанной позицией.
        /// </summary>
        private bool IsRepeated(int index)
        {
            var id = _ids[index];

            for (var earlier = 0; earlier < index; earlier++)
                if (string.Equals(_ids[earlier], id, StringComparison.Ordinal))
                    return true;

            return false;
        }
    }
}
