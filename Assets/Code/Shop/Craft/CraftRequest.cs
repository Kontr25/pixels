using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Входные данные для запуска режима изготовления товара: ключ товара, необязательный ключ варианта,
    /// итоговый рецепт, эффективные параметры расхода/экономии ингредиентов и коллбэк открытия магазина ресурсов.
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
            Func<CancellationToken, Awaitable> openResourceShopAsync = null,
            float resourceConsumptionMultiplier = 1f,
            float freeIngredientChancePercent = 0f)
        {
            if (string.IsNullOrWhiteSpace(productId))
                throw new ArgumentException("Идентификатор товара для крафта не может быть пустым.", nameof(productId));

            ProductId = productId;
            VariantId = variantId ?? string.Empty;
            Recipe = recipe == null || recipe.Count == 0
                ? Array.Empty<RecipeIngredient>()
                : new List<RecipeIngredient>(recipe).AsReadOnly();
            OpenResourceShopAsync = openResourceShopAsync;
            ResourceConsumptionMultiplier = float.IsNaN(resourceConsumptionMultiplier)
                || float.IsInfinity(resourceConsumptionMultiplier)
                ? 1f
                : resourceConsumptionMultiplier < 0f
                    ? 0f
                    : resourceConsumptionMultiplier;
            FreeIngredientChancePercent = float.IsNaN(freeIngredientChancePercent)
                || float.IsInfinity(freeIngredientChancePercent)
                || freeIngredientChancePercent < 0f
                ? 0f
                : freeIngredientChancePercent > 100f
                    ? 100f
                    : freeIngredientChancePercent;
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

        /// <summary>
        /// Детерминированный множитель расхода ингредиентов рецепта (база 1.0, не ниже 0).
        /// </summary>
        public float ResourceConsumptionMultiplier { get; }

        /// <summary>
        /// Вероятностный шанс в процентных пунктах (0..100) сэкономить 1 случайную штуку ингредиента.
        /// </summary>
        public float FreeIngredientChancePercent { get; }
    }
}
