using System;
using System.Collections.Generic;
using System.Text;

namespace Game.Ids
{
    /// <summary>
    /// Сверка ключей контента с каталогом: собирает все расхождения и складывает из них сводный отчёт.
    /// Пустой ключ пропускается: незаполненное поле проверяет валидатор самого ассета.
    /// </summary>
    public sealed class IdCheck
    {
        /// <summary>
        /// Каталог, с которым сверяются ключи.
        /// </summary>
        private readonly IdCatalog _catalog;

        /// <summary>
        /// Найденные расхождения: по строке на каждый неверный ключ.
        /// </summary>
        private readonly List<string> _problems = new List<string>();

        /// <summary>
        /// Создаёт сверку по указанному каталогу.
        /// </summary>
        public IdCheck(IdCatalog catalog)
        {
            _catalog = catalog != null ? catalog : throw new ArgumentNullException(nameof(catalog));
        }

        /// <summary>
        /// Нашлись ли расхождения.
        /// </summary>
        public bool HasProblems => _problems.Count > 0;

        /// <summary>
        /// Список найденных расхождений.
        /// </summary>
        public IReadOnlyList<string> Problems => _problems;

        /// <summary>
        /// Сверяет один ключ. Источник называет ассет и поле, чтобы сразу было понятно, где править.
        /// </summary>
        public void Check(IdFieldKind field, string id, string source)
        {
            if (string.IsNullOrEmpty(id) || _catalog.Contains(field, id))
                return;

            var categories = _catalog.CategoriesOf(field);
            var where = categories.Count == 0
                ? $"полю '{field}' не привязана ни одна категория"
                : $"его ждали в категориях: {Join(categories)}";

            _problems.Add($"'{id}' — {source}: {where}");
        }

        /// <summary>
        /// Сверяет все ключи списка.
        /// </summary>
        public void CheckAll(IdFieldKind field, IReadOnlyList<string> ids, string source)
        {
            if (ids == null)
                return;

            for (var index = 0; index < ids.Count; index++)
                Check(field, ids[index], source);
        }

        /// <summary>
        /// Складывает найденные расхождения в одно сообщение. Пусто, если расхождений нет.
        /// </summary>
        public string Report()
        {
            if (_problems.Count == 0)
                return string.Empty;

            var text = new StringBuilder();
            text.Append("Ключей контента нет в каталоге '").Append(_catalog.name).Append("' — ")
                .Append(_problems.Count).Append(':');

            for (var index = 0; index < _problems.Count; index++)
                text.AppendLine().Append("  • ").Append(_problems[index]);

            return text.ToString();
        }

        /// <summary>
        /// Складывает названия категорий в строку через запятую.
        /// </summary>
        private static string Join(IReadOnlyList<string> categories)
        {
            var text = new StringBuilder();

            for (var index = 0; index < categories.Count; index++)
            {
                if (index > 0)
                    text.Append(", ");

                text.Append(categories[index]);
            }

            return text.ToString();
        }
    }
}
