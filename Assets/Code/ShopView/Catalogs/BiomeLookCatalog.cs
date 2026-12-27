using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.ShopView
{
    /// <summary>
    /// Каталог внешнего вида биомов кампании: сопоставляет ключ биома с ключом локализации названия
    /// и опциональным спрайтом фона магазина. Отделён от правил кампании.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Shop/Biome Look Catalog", fileName = "BiomeLookCatalog")]
    public sealed class BiomeLookCatalog : ScriptableObject
    {
        /// <summary>
        /// Записи внешнего вида по биомам.
        /// </summary>
        [SerializeField, Tooltip("Записи названий и опциональных фонов по биомам.")]
        private List<BiomeLookEntry> _biomes = new List<BiomeLookEntry>();

        /// <summary>
        /// Записи внешнего вида по биомам.
        /// </summary>
        public IReadOnlyList<BiomeLookEntry> Biomes => _biomes.AsReadOnly();

        /// <summary>
        /// Ищет запись внешнего вида биома по его идентификатору.
        /// </summary>
        public bool TryGetBiome(string biomeId, out BiomeLookEntry entry)
        {
            entry = null;

            if (string.IsNullOrEmpty(biomeId))
                return false;

            for (var index = 0; index < _biomes.Count; index++)
            {
                var candidate = _biomes[index];

                if (candidate != null && string.Equals(candidate.BiomeId, biomeId, StringComparison.Ordinal))
                {
                    entry = candidate;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Проверяет целостность записей каталога: пустые ссылки, пустые и повторяющиеся ключи биомов и пустые ключи названий.
        /// </summary>
        public void CollectProblems(List<string> problems)
        {
            if (problems == null)
                throw new ArgumentNullException(nameof(problems));

            var seenBiomes = new HashSet<string>(StringComparer.Ordinal);

            for (var index = 0; index < _biomes.Count; index++)
            {
                var entry = _biomes[index];

                if (entry == null)
                {
                    problems.Add($"BiomeLookCatalog '{name}': запись {index} не задана.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(entry.BiomeId))
                {
                    problems.Add($"BiomeLookCatalog '{name}': у записи {index} пустой BiomeId.");
                }
                else if (!seenBiomes.Add(entry.BiomeId))
                {
                    problems.Add($"BiomeLookCatalog '{name}': дубликат BiomeId '{entry.BiomeId}'.");
                }

                if (string.IsNullOrWhiteSpace(entry.DisplayNameKey))
                    problems.Add($"BiomeLookCatalog '{name}' / '{entry.BiomeId}': пустой DisplayNameKey.");
            }
        }

        /// <summary>
        /// Заполняет записи каталога программно (используется при сборке контента и в автопроверках).
        /// </summary>
        internal void Configure(IEnumerable<BiomeLookEntry> biomes)
        {
            _biomes = biomes != null ? new List<BiomeLookEntry>(biomes) : new List<BiomeLookEntry>();
        }
    }
}
