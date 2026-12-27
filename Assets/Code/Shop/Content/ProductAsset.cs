using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Самостоятельная сущность товара в правилах магазина: идентификатор, базовый рецепт
    /// и необязательный список визуальных вариантов с правилами дополнения или замены рецепта.
    /// Не хранит спрайтов и текстов: внешний вид связывается по ключам в каталогах вида.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Shop/Product", fileName = "Product")]
    public sealed class ProductAsset : ScriptableObject
    {
        /// <summary>
        /// Уникальный идентификатор товара из каталога ключей.
        /// </summary>
        [SerializeField, Tooltip("Уникальный идентификатор товара из каталога ключей.")]
        private string _id;

        /// <summary>
        /// Базовый рецепт расхода ингредиентов для этого товара (пустой рецепт разрешён).
        /// </summary>
        [SerializeField, Tooltip("Базовый рецепт товара (может быть пустым — тогда товар доступен без ингредиентов).")]
        private List<RecipeIngredient> _baseRecipe = new List<RecipeIngredient>();

        /// <summary>
        /// Необязательный список визуальных вариантов (скинов) этого товара.
        /// </summary>
        [SerializeField, Tooltip("Визуальные варианты товара (например, классический и с шипами).")]
        private List<ProductVariantDefinition> _variants = new List<ProductVariantDefinition>();

        /// <summary>
        /// Уникальный идентификатор товара.
        /// </summary>
        public string Id => _id;

        /// <summary>Доступ к коллекции BaseRecipe без команд изменения.</summary>
        private ReadOnlyListCache<RecipeIngredient> _baseRecipeView;

        /// <summary>Доступ к коллекции Variants без команд изменения.</summary>
        private ReadOnlyListCache<ProductVariantDefinition> _variantsView;

        /// <summary>
        /// Базовый рецепт расхода ингредиентов (только чтение).
        /// </summary>
        public IReadOnlyList<RecipeIngredient> BaseRecipe => _baseRecipeView.Read(_baseRecipe);

        /// <summary>
        /// Список визуальных вариантов товара (только чтение).
        /// </summary>
        public IReadOnlyList<ProductVariantDefinition> Variants => _variantsView.Read(_variants);

        /// <summary>
        /// Задаёт идентификатор товара программно (используется при создании ассета и в проверках).
        /// </summary>
        internal void Configure(string id)
        {
            _id = id;
        }

        /// <summary>
        /// Задаёт идентификатор, базовый рецепт и варианты товара программно (для создания ассетов и проверок).
        /// </summary>
        internal void Configure(
            string id,
            IEnumerable<RecipeIngredient> baseRecipe,
            IEnumerable<ProductVariantDefinition> variants = null)
        {
            _id = id;
            _baseRecipe = baseRecipe != null ? new List<RecipeIngredient>(baseRecipe) : new List<RecipeIngredient>();
            _variants = variants != null ? new List<ProductVariantDefinition>(variants) : new List<ProductVariantDefinition>();
        }

        /// <summary>
        /// Ищет визуальный вариант товара по идентификатору. Возвращает пусто, если вариант не найден.
        /// </summary>
        public ProductVariantDefinition FindVariant(string variantId)
        {
            if (string.IsNullOrEmpty(variantId) || _variants == null)
                return null;

            for (var index = 0; index < _variants.Count; index++)
            {
                var variant = _variants[index];

                if (variant != null && string.Equals(variant.VariantId, variantId, StringComparison.Ordinal))
                    return variant;
            }

            return null;
        }

        /// <summary>
        /// Вычисляет итоговый рецепт для указанного варианта (пустой <paramref name="variantId"/> означает базовый вид).
        /// При режиме <see cref="ProductVariantRecipeMode.AddToBase"/> одинаковые ингредиенты суммируются с защитой от переполнения.
        /// </summary>
        public List<RecipeIngredient> GetEffectiveRecipe(string variantId = "")
        {
            if (string.IsNullOrEmpty(variantId))
                return CopyRecipe(_baseRecipe);

            var variant = FindVariant(variantId);

            if (variant == null || variant.RecipeMode == ProductVariantRecipeMode.UseBase)
                return CopyRecipe(_baseRecipe);

            if (variant.RecipeMode == ProductVariantRecipeMode.ReplaceBase)
                return CopyRecipe(variant.RecipeIngredients);

            return MergeRecipes(_baseRecipe, variant.RecipeIngredients);
        }

        /// <summary>
        /// Создаёт независимую копию списка строк рецепта.
        /// </summary>
        private static List<RecipeIngredient> CopyRecipe(IReadOnlyList<RecipeIngredient> source)
        {
            var copy = new List<RecipeIngredient>();

            if (source == null)
                return copy;

            for (var index = 0; index < source.Count; index++)
            {
                var item = source[index];

                if (item != null && !string.IsNullOrWhiteSpace(item.IngredientId) && item.Amount > 0)
                    copy.Add(new RecipeIngredient(item.IngredientId, item.Amount));
            }

            return copy;
        }

        /// <summary>
        /// Объединяет базовый и добавочный списки рецепта с суммированием совпадающих ключей без переполнения <see cref="int"/>.
        /// </summary>
        private static List<RecipeIngredient> MergeRecipes(
            IReadOnlyList<RecipeIngredient> baseRecipe,
            IReadOnlyList<RecipeIngredient> extraRecipe)
        {
            var keys = new List<string>();
            var amounts = new List<long>();
            AppendToMerged(baseRecipe, keys, amounts);
            AppendToMerged(extraRecipe, keys, amounts);

            var merged = new List<RecipeIngredient>(keys.Count);

            for (var index = 0; index < keys.Count; index++)
            {
                var clamped = amounts[index] >= int.MaxValue ? int.MaxValue : (int)amounts[index];
                merged.Add(new RecipeIngredient(keys[index], clamped));
            }

            return merged;
        }

        /// <summary>
        /// Добавляет строки рецепта в аккумулирующие списки ключей и сумм.
        /// </summary>
        private static void AppendToMerged(
            IReadOnlyList<RecipeIngredient> source,
            List<string> keys,
            List<long> amounts)
        {
            if (source == null)
                return;

            for (var index = 0; index < source.Count; index++)
            {
                var item = source[index];

                if (item == null || string.IsNullOrWhiteSpace(item.IngredientId) || item.Amount <= 0)
                    continue;

                var existingIndex = FindKeyIndex(keys, item.IngredientId);

                if (existingIndex < 0)
                {
                    keys.Add(item.IngredientId);
                    amounts.Add(item.Amount);
                }
                else
                {
                    amounts[existingIndex] += item.Amount;
                }
            }
        }

        /// <summary>
        /// Ищет индекс ключа ингредиента в аккумулирующем списке.
        /// </summary>
        private static int FindKeyIndex(List<string> keys, string ingredientId)
        {
            for (var index = 0; index < keys.Count; index++)
                if (string.Equals(keys[index], ingredientId, StringComparison.Ordinal))
                    return index;

            return -1;
        }
    }
}
