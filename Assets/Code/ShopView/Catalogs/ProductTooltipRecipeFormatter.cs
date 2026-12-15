using System.Collections.Generic;
using System.Text;
using StarterKit.Localization;

namespace Game.ShopView
{
    /// <summary>
    /// Вспомогательный форматер для добавления строк состава рецепта «название: есть / нужно»
    /// к описанию товара или его варианта в окне всплывающей подсказки.
    /// </summary>
    internal static class ProductTooltipRecipeFormatter
    {
        /// <summary>
        /// Дописывает строки рецепта из <paramref name="formatArgs"/> к базовому описанию товара.
        /// Если рецепт не передан или пуст, возвращает исходное описание без изменений.
        /// </summary>
        public static string AppendRecipeLines(string description, object[] formatArgs)
        {
            var lines = ExtractLines(formatArgs);

            if (lines == null || lines.Count == 0)
                return description ?? string.Empty;

            var builder = new StringBuilder(description ?? string.Empty);

            if (builder.Length > 0)
                builder.AppendLine();

            for (var index = 0; index < lines.Count; index++)
            {
                var line = lines[index];

                if (index > 0)
                    builder.AppendLine();

                var ingredientName = TextDictionary.TranslateOrKey(line.IngredientNameKey);
                builder.Append(ingredientName)
                    .Append(": ")
                    .Append(line.InStock)
                    .Append(" / ")
                    .Append(line.Required);
            }

            return builder.ToString();
        }

        /// <summary>
        /// Извлекает список строк рецепта из аргументов форматирования подсказки.
        /// </summary>
        private static IReadOnlyList<ProductRecipeLineViewData> ExtractLines(object[] formatArgs)
        {
            if (formatArgs == null)
                return null;

            for (var index = 0; index < formatArgs.Length; index++)
                if (formatArgs[index] is IReadOnlyList<ProductRecipeLineViewData> lines)
                    return lines;

            return null;
        }
    }
}
