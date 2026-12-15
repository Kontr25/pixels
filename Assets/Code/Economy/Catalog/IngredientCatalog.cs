using System;
using System.Collections.Generic;
using Game.Ids;
using UnityEngine;

namespace Game.Economy
{
    /// <summary>
    /// Справочник всех ингредиентов экономики: хранит цены и правила появления в магазине,
    /// выполняет поиск по идентификатору и проверяет себя на дубликаты и некорректные цены.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Economy/Ingredient Catalog", fileName = "IngredientCatalog")]
    public sealed class IngredientCatalog : ScriptableObject
    {
        /// <summary>
        /// Список всех ингредиентов проекта.
        /// </summary>
        [SerializeField, Tooltip("Полный список ингредиентов экономики.")]
        private List<IngredientDefinition> _ingredients = new List<IngredientDefinition>();

        /// <summary>
        /// Список всех ингредиентов проекта (только чтение).
        /// </summary>
        public IReadOnlyList<IngredientDefinition> Ingredients => _ingredients;

        /// <summary>
        /// Заменяет содержимое каталога программно (используется при сборке ассета и в проверках).
        /// </summary>
        public void Configure(IEnumerable<IngredientDefinition> ingredients)
        {
            _ingredients = ingredients != null
                ? new List<IngredientDefinition>(ingredients)
                : new List<IngredientDefinition>();
        }

        /// <summary>
        /// Ищет описание ингредиента по его идентификатору.
        /// </summary>
        public bool TryGetById(string ingredientId, out IngredientDefinition definition)
        {
            definition = null;

            if (string.IsNullOrEmpty(ingredientId))
                return false;

            for (var index = 0; index < _ingredients.Count; index++)
            {
                var candidate = _ingredients[index];

                if (candidate != null && string.Equals(candidate.Id, ingredientId, StringComparison.Ordinal))
                {
                    definition = candidate;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Возвращает описание ингредиента по идентификатору или пусто, если такого ключа нет.
        /// </summary>
        public IngredientDefinition FindById(string ingredientId)
        {
            return TryGetById(ingredientId, out var definition) ? definition : null;
        }

        /// <summary>
        /// Проверяет каталог ингредиентов на пустые записи, дубликаты ключей, отрицательные или нулевые цены
        /// продаваемых ингредиентов и корректность границ открытия.
        /// </summary>
        public void CollectProblems(IdCheck idCheck, List<string> problems)
        {
            if (problems == null)
                throw new ArgumentNullException(nameof(problems));

            var seenIds = new HashSet<string>(StringComparer.Ordinal);

            for (var index = 0; index < _ingredients.Count; index++)
                ValidateEntry(_ingredients[index], index, seenIds, idCheck, problems);
        }

        /// <summary>
        /// Проверяет одну запись ингредиента в каталоге.
        /// </summary>
        private void ValidateEntry(
            IngredientDefinition entry,
            int index,
            HashSet<string> seenIds,
            IdCheck idCheck,
            List<string> problems)
        {
            var context = $"IngredientCatalog '{name}', запись {index}";

            if (entry == null)
            {
                problems.Add($"{context}: запись не задана.");
                return;
            }

            if (string.IsNullOrWhiteSpace(entry.Id))
            {
                problems.Add($"{context}: пустой идентификатор ингредиента.");
            }
            else
            {
                if (!seenIds.Add(entry.Id))
                    problems.Add($"{context}: дубликат идентификатора ингредиента '{entry.Id}'.");

                idCheck?.Check(IdFieldKind.Ingredient, entry.Id, $"{context}._id");
            }

            if (entry.CoinsCost < 0)
                problems.Add($"{context} ('{entry.Id}'): цена в монетах не может быть отрицательной ({entry.CoinsCost}).");

            if (entry.LustCost < 0)
                problems.Add($"{context} ('{entry.Id}'): цена в похоти не может быть отрицательной ({entry.LustCost}).");

            if (entry.AvailabilityMode != IngredientAvailabilityMode.StoryOnly && !entry.HasSellablePrice)
                problems.Add(
                    $"{context} ('{entry.Id}'): у продаваемого ингредиента ({entry.AvailabilityMode}) должна быть ненулевая цена в монетах или похоти.");

            if (entry.AvailabilityMode == IngredientAvailabilityMode.FromBiomeDay)
            {
                if (entry.UnlockBiomeNumber < 1)
                    problems.Add($"{context} ('{entry.Id}'): UnlockBiomeNumber должен быть не меньше 1.");

                if (entry.UnlockDayNumber < 1)
                    problems.Add($"{context} ('{entry.Id}'): UnlockDayNumber должен быть не меньше 1.");
            }
        }
    }
}
