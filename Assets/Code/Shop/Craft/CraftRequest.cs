using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Входные данные для запуска режима изготовления товара: ключ товара, необязательный ключ варианта,
    /// итоговый рецепт и коллбэк открытия магазина ресурсов изнутри крафта.
    /// </summary>
    public readonly struct CraftRequest
    {
        /// <summary>
        /// Создаёт запрос на изготовление указанного товара.
        /// </summary>
        public CraftRequest(
            string productId,
            string variantId = "",
            IReadOnlyList<RecipeIngredient> recipe = null,
            Func<CancellationToken, Awaitable> openResourceShopAsync = null)
        {
            if (string.IsNullOrWhiteSpace(productId))
                throw new ArgumentException("Идентификатор товара для крафта не может быть пустым.", nameof(productId));

            ProductId = productId;
            VariantId = variantId ?? string.Empty;
            Recipe = recipe ?? Array.Empty<RecipeIngredient>();
            OpenResourceShopAsync = openResourceShopAsync;
        }

        /// <summary>
        /// Идентификатор изготавливаемого базового товара.
        /// </summary>
        public string ProductId { get; }

        /// <summary>
        /// Идентификатор визуального варианта товара или пустая строка для базового вида.
        /// </summary>
        public string VariantId { get; }

        /// <summary>
        /// Итоговый рецепт расхода ингредиентов для выбранного товара или варианта.
        /// </summary>
        public IReadOnlyList<RecipeIngredient> Recipe { get; }

        /// <summary>
        /// Асинхронный коллбэк открытия всплывающего окна магазина ресурсов прямо из режима крафта.
        /// </summary>
        public Func<CancellationToken, Awaitable> OpenResourceShopAsync { get; }
    }
}
