using System;
using System.Collections.Generic;

namespace StarterKit.Tooltips
{
    /// <summary>
    /// Реестр подсказок в памяти: объединяет все каталоги из <see cref="TooltipConfig"/> в единый индекс
    /// по идентификатору и проверяет отсутствие пустых ссылок, пустых ID и дубликатов между каталогами.
    /// </summary>
    public sealed class TooltipRegistry
    {
        /// <summary>
        /// Словарь идентификаторов подсказок к их каталогу и записи.
        /// </summary>
        private readonly Dictionary<string, TooltipLookup> _entries;

        /// <summary>
        /// Создаёт реестр по готовому индексу.
        /// </summary>
        private TooltipRegistry(Dictionary<string, TooltipLookup> entries)
        {
            _entries = entries;
        }

        /// <summary>
        /// Сколько записей проиндексировано во всех каталогах.
        /// </summary>
        public int Count => _entries.Count;

        /// <summary>
        /// Проверяет общий конфиг и все его каталоги и собирает реестр.
        /// При любой ошибке возвращает ложь и полное описание всех найденных проблем.
        /// </summary>
        public static bool TryBuild(TooltipConfig config, out TooltipRegistry registry, out string error)
        {
            registry = null;

            if (config == null)
            {
                error = "Не задан общий конфиг подсказок (TooltipConfig).";
                return false;
            }

            var problems = new List<string>();
            var entries = new Dictionary<string, TooltipLookup>(StringComparer.Ordinal);
            var seenCatalogs = new HashSet<TooltipCatalog>();
            var catalogs = config.Catalogs;

            if (catalogs == null || catalogs.Length == 0)
            {
                problems.Add("список каталогов пуст");
            }
            else
            {
                for (var catalogIndex = 0; catalogIndex < catalogs.Length; catalogIndex++)
                    IndexCatalog(catalogs[catalogIndex], catalogIndex, seenCatalogs, entries, problems);
            }

            if (problems.Count > 0)
            {
                error = $"Конфиг подсказок '{config.name}' не готов: {string.Join("; ", problems)}.";
                return false;
            }

            registry = new TooltipRegistry(entries);
            error = string.Empty;
            return true;
        }

        /// <summary>
        /// Ищет каталог и запись подсказки по идентификатору.
        /// </summary>
        public bool TryGet(string tooltipId, out TooltipLookup lookup)
        {
            if (string.IsNullOrEmpty(tooltipId))
            {
                lookup = default;
                return false;
            }

            return _entries.TryGetValue(tooltipId, out lookup);
        }

        /// <summary>
        /// Проверяет один каталог и добавляет все его записи в общий словарь.
        /// </summary>
        private static void IndexCatalog(
            TooltipCatalog catalog,
            int catalogIndex,
            HashSet<TooltipCatalog> seenCatalogs,
            Dictionary<string, TooltipLookup> entries,
            List<string> problems)
        {
            if (catalog == null)
            {
                problems.Add($"каталог №{catalogIndex + 1} не задан");
                return;
            }

            if (!seenCatalogs.Add(catalog))
            {
                problems.Add($"каталог '{catalog.name}' подключён повторно");
                return;
            }

            catalog.Validate(problems);

            var count = catalog.EntryCount;

            for (var entryIndex = 0; entryIndex < count; entryIndex++)
                IndexEntry(catalog, catalog.GetEntry(entryIndex), entryIndex, entries, problems);
        }

        /// <summary>
        /// Проверяет одну запись каталога и добавляет её в словарь с контролем глобальной уникальности ID.
        /// </summary>
        private static void IndexEntry(
            TooltipCatalog catalog,
            TooltipEntry entry,
            int entryIndex,
            Dictionary<string, TooltipLookup> entries,
            List<string> problems)
        {
            var context = $"каталог '{catalog.name}', запись №{entryIndex + 1}";

            if (entry == null)
            {
                problems.Add($"{context}: пустая запись");
                return;
            }

            entry.Validate(problems, context);

            if (string.IsNullOrWhiteSpace(entry.Id))
                return;

            if (entries.TryGetValue(entry.Id, out var existing))
            {
                problems.Add($"{context}: дубликат идентификатора '{entry.Id}' (уже есть в каталоге '{existing.Catalog.name}')");
                return;
            }

            entries.Add(entry.Id, new TooltipLookup(catalog, entry));
        }
    }
}
