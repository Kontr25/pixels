using System;
using System.Collections.Generic;

namespace Game.ShopView
{
    /// <summary>
    /// Данные одного слота товара для отображения в виде: базовый ключ товара, опциональный ключ варианта,
    /// состояние слота и строки рецепта для всплывающей подсказки.
    /// </summary>
    public readonly struct ProductSlotViewData
    {
        /// <summary>
        /// Создаёт данные отображения слота товара с опциональным вариантом и строками рецепта.
        /// </summary>
        public ProductSlotViewData(
            string productId,
            ProductSlotState state,
            string variantId = "",
            IReadOnlyList<ProductRecipeLineViewData> recipeLines = null)
        {
            ProductId = productId ?? string.Empty;
            VariantId = variantId ?? string.Empty;
            State = state;
            RecipeLines = recipeLines ?? Array.Empty<ProductRecipeLineViewData>();
        }

        /// <summary>
        /// Идентификатор базового товара.
        /// </summary>
        public string ProductId { get; }

        /// <summary>
        /// Идентификатор визуального варианта товара или пустая строка для базового вида.
        /// </summary>
        public string VariantId { get; }

        /// <summary>
        /// Текущее дискретное состояние слота.
        /// </summary>
        public ProductSlotState State { get; }

        /// <summary>
        /// Строки состава рецепта с остатками для отображения в подсказке (пусто при пустом рецепте).
        /// </summary>
        public IReadOnlyList<ProductRecipeLineViewData> RecipeLines { get; }

        /// <summary>
        /// Ключ подсказки и внешнего вида: ключ варианта, если задан, иначе ключ базового товара.
        /// </summary>
        public string TooltipId => string.IsNullOrEmpty(VariantId) ? ProductId : VariantId;
    }
}
