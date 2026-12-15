namespace Game.ShopView
{
    /// <summary>
    /// Данные одной строки рецепта для вывода в всплывающей подсказке товара:
    /// ключ локализованного названия ингредиента, остаток на складе и требуемое количество.
    /// </summary>
    public readonly struct ProductRecipeLineViewData
    {
        /// <summary>
        /// Создаёт строку состава рецепта для отображения в подсказке.
        /// </summary>
        public ProductRecipeLineViewData(string ingredientNameKey, int inStock, int required)
        {
            IngredientNameKey = ingredientNameKey ?? string.Empty;
            InStock = inStock < 0 ? 0 : inStock;
            Required = required < 0 ? 0 : required;
        }

        /// <summary>
        /// Ключ локализованного названия ингредиента.
        /// </summary>
        public string IngredientNameKey { get; }

        /// <summary>
        /// Текущий остаток ингредиента на складе игрока.
        /// </summary>
        public int InStock { get; }

        /// <summary>
        /// Требуемое количество ингредиента по рецепту.
        /// </summary>
        public int Required { get; }
    }
}
