using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Ids
{
    /// <summary>
    /// Каталог идентификаторов проекта: хранит категории строковых ключей и привязки видов полей к категориям.
    /// Один ассет на проект. Проверяет себя при чтении и при правке в инспекторе, не чинит ошибки молча.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Id Catalog", fileName = "IdCatalog")]
    public sealed class IdCatalog : ScriptableObject
    {
        /// <summary>
        /// Пустой список категорий для вида поля без привязки.
        /// </summary>
        private static readonly string[] NoCategories = Array.Empty<string>();

        /// <summary>
        /// Категории идентификаторов.
        /// </summary>
        [SerializeField, Tooltip("Категории идентификаторов. Названия категорий задаёт владелец.")]
        private List<IdCategory> _categories = new List<IdCategory>();

        /// <summary>
        /// Привязки видов полей к категориям.
        /// </summary>
        [SerializeField, Tooltip("Из каких категорий поле берёт список. У каждого вида поля — одна строка.")]
        private List<IdFieldBinding> _bindings = new List<IdFieldBinding>();

        /// <summary>
        /// Категории идентификаторов.
        /// </summary>
        public IReadOnlyList<IdCategory> Categories => _categories.AsReadOnly();

        /// <summary>
        /// Привязки видов полей к категориям.
        /// </summary>
        public IReadOnlyList<IdFieldBinding> Bindings => _bindings.AsReadOnly();

        /// <summary>
        /// Заменяет содержимое каталога указанными категориями и привязками (используется при программной сборке).
        /// </summary>
        internal void Configure(IEnumerable<IdCategory> categories, IEnumerable<IdFieldBinding> bindings)
        {
            _categories = categories != null ? new List<IdCategory>(categories) : new List<IdCategory>();
            _bindings = bindings != null ? new List<IdFieldBinding>(bindings) : new List<IdFieldBinding>();
        }

        /// <summary>
        /// Возвращает категорию по названию или пусто, если такой категории нет.
        /// </summary>
        public IdCategory FindCategory(string name)
        {
            if (string.IsNullOrEmpty(name))
                return null;

            for (var index = 0; index < _categories.Count; index++)
            {
                var category = _categories[index];

                if (category != null && string.Equals(category.Name, name, StringComparison.Ordinal))
                    return category;
            }

            return null;
        }

        /// <summary>
        /// Возвращает названия категорий, привязанных к виду поля. Пусто, если привязки нет.
        /// </summary>
        public IReadOnlyList<string> CategoriesOf(IdFieldKind field)
        {
            for (var index = 0; index < _bindings.Count; index++)
            {
                var binding = _bindings[index];

                if (binding != null && binding.Field == field)
                    return binding.Categories;
            }

            return NoCategories;
        }

        /// <summary>
        /// Проверяет, лежит ли идентификатор хотя бы в одной из категорий, привязанных к виду поля.
        /// </summary>
        public bool Contains(IdFieldKind field, string id)
        {
            if (string.IsNullOrEmpty(id))
                return false;

            var names = CategoriesOf(field);

            for (var index = 0; index < names.Count; index++)
            {
                var category = FindCategory(names[index]);

                if (category != null && category.Contains(id))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Дописывает в список идентификаторы всех категорий, привязанных к виду поля, без повторов.
        /// </summary>
        public void CollectIds(IdFieldKind field, List<string> ids)
        {
            if (ids == null)
                throw new ArgumentNullException(nameof(ids));

            var names = CategoriesOf(field);

            for (var index = 0; index < names.Count; index++)
            {
                var category = FindCategory(names[index]);

                if (category != null)
                    category.CollectIds(ids);
            }
        }

        /// <summary>
        /// Складывает в список все поломки каталога: категории, привязки и непривязанные виды полей.
        /// </summary>
        public void CollectProblems(List<string> problems)
        {
            if (problems == null)
                throw new ArgumentNullException(nameof(problems));

            CollectCategoryProblems(problems);
            CollectBindingProblems(problems);
        }

        /// <summary>
        /// Проверяет каталог и пишет найденные ошибки в лог Unity.
        /// </summary>
        public bool Validate()
        {
            var problems = new List<string>();
            CollectProblems(problems);

            for (var index = 0; index < problems.Count; index++)
                Debug.LogError($"Каталог идентификаторов '{name}': {problems[index]}.", this);

            return problems.Count == 0;
        }

        /// <summary>
        /// Дописывает поломки категорий: пустое и повторяющееся название, пустые и повторные ключи.
        /// </summary>
        private void CollectCategoryProblems(List<string> problems)
        {
            for (var index = 0; index < _categories.Count; index++)
            {
                var category = _categories[index];

                if (category == null || string.IsNullOrWhiteSpace(category.Name))
                {
                    problems.Add($"категория {index} не названа");
                    continue;
                }

                if (IsCategoryRepeated(index))
                    problems.Add($"название категории '{category.Name}' повторяется");

                category.CollectProblems(problems);
            }
        }

        /// <summary>
        /// Дописывает поломки привязок: пустая строка, повтор вида поля, неизвестные категории и виды без привязки.
        /// </summary>
        private void CollectBindingProblems(List<string> problems)
        {
            for (var index = 0; index < _bindings.Count; index++)
            {
                var binding = _bindings[index];

                if (binding == null)
                {
                    problems.Add($"привязка {index} не задана");
                    continue;
                }

                if (IsBindingRepeated(index))
                    problems.Add($"у поля '{binding.Field}' больше одной привязки");

                binding.CollectProblems(problems);
                CollectUnknownCategories(binding, problems);
            }

            CollectUnboundFields(problems);
        }

        /// <summary>
        /// Дописывает категории привязки, которых нет в каталоге.
        /// </summary>
        private void CollectUnknownCategories(IdFieldBinding binding, List<string> problems)
        {
            var names = binding.Categories;

            for (var index = 0; index < names.Count; index++)
            {
                var categoryName = names[index];

                if (!string.IsNullOrWhiteSpace(categoryName) && FindCategory(categoryName) == null)
                    problems.Add($"у поля '{binding.Field}' категории '{categoryName}' нет в каталоге");
            }
        }

        /// <summary>
        /// Дописывает виды полей, для которых не задана ни одна привязка.
        /// </summary>
        private void CollectUnboundFields(List<string> problems)
        {
            var fields = (IdFieldKind[])Enum.GetValues(typeof(IdFieldKind));

            for (var index = 0; index < fields.Length; index++)
                if (!HasBinding(fields[index]))
                    problems.Add($"у поля '{fields[index]}' нет привязки к категориям");
        }

        /// <summary>
        /// Есть ли у вида поля строка привязки.
        /// </summary>
        private bool HasBinding(IdFieldKind field)
        {
            for (var index = 0; index < _bindings.Count; index++)
                if (_bindings[index] != null && _bindings[index].Field == field)
                    return true;

            return false;
        }

        /// <summary>
        /// Встречалось ли название категории в строках перед указанной позицией.
        /// </summary>
        private bool IsCategoryRepeated(int index)
        {
            var categoryName = _categories[index].Name;

            for (var earlier = 0; earlier < index; earlier++)
            {
                var other = _categories[earlier];

                if (other != null && string.Equals(other.Name, categoryName, StringComparison.Ordinal))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Встречался ли вид поля в привязках перед указанной позицией.
        /// </summary>
        private bool IsBindingRepeated(int index)
        {
            var field = _bindings[index].Field;

            for (var earlier = 0; earlier < index; earlier++)
            {
                var other = _bindings[earlier];

                if (other != null && other.Field == field)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Проверяет каталог при чтении ассета и при правке в редакторе.
        /// </summary>
        private void OnValidate()
        {
            Validate();
        }
    }
}
