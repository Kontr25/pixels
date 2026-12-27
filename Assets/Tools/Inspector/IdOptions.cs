using System;
using System.Collections.Generic;
using Game.Ids;

namespace Game.Tools.Inspector.Editor
{
    /// <summary>
    /// Кэширует списки допустимых идентификаторов из <see cref="IdCatalogSource"/> для каждого вида поля.
    /// </summary>
    public static class IdOptions
    {
        /// <summary>
        /// Пустой список для вида поля без доступных идентификаторов.
        /// </summary>
        private static readonly string[] Empty = Array.Empty<string>();

        /// <summary>
        /// Кэш списков идентификаторов по видам полей.
        /// </summary>
        private static readonly Dictionary<IdFieldKind, string[]> Cache = new Dictionary<IdFieldKind, string[]>();

        /// <summary>
        /// Возвращает список допустимых идентификаторов для указанного вида поля.
        /// </summary>
        public static IReadOnlyList<string> Get(IdFieldKind field)
        {
            if (Cache.TryGetValue(field, out var ids))
                return ids;

            ids = Collect(field);
            Cache[field] = ids;
            return ids;
        }

        /// <summary>
        /// Возвращает названия категорий, привязанных к указанному виду поля.
        /// </summary>
        public static IReadOnlyList<string> CategoriesOf(IdFieldKind field)
        {
            var catalog = IdCatalogSource.Catalog;
            return catalog == null ? Empty : catalog.CategoriesOf(field);
        }

        /// <summary>
        /// Очищает кэш списков идентификаторов.
        /// </summary>
        public static void Invalidate()
        {
            Cache.Clear();
        }

        /// <summary>
        /// Собирает массив идентификаторов вида поля из текущего каталога.
        /// </summary>
        private static string[] Collect(IdFieldKind field)
        {
            var catalog = IdCatalogSource.Catalog;

            if (catalog == null)
                return Empty;

            var ids = new List<string>();
            catalog.CollectIds(field, ids);
            return ids.ToArray();
        }
    }
}
