using System;
using System.Collections.Generic;
using System.Threading;
using Game.Economy;
using Game.Shop;
using Game.ShopView;
using UnityEngine;

namespace Game.Entry
{
    /// <summary>
    /// Заглушка режима крафта: показывает панель-заглушку с кнопками «Успех», «Провал» и «Магазин ресурсов»,
    /// рассчитывает фактический расход через <see cref="ResourceConsumptionCalculator"/> и возвращает исход
    /// по контракту <see cref="ICraftMode"/>.
    /// </summary>
    public sealed class StubCraftMode : ICraftMode
    {
        /// <summary>
        /// Экран рабочего дня, на котором отображается панель-заглушка крафта.
        /// </summary>
        private readonly ShopDayView _view;

        /// <summary>
        /// Конфиг экономики (определяет, списывается ли рецепт при провале заглушки крафта).
        /// </summary>
        private readonly EconomyConfig _economyConfig;

        /// <summary>
        /// Создаёт заглушку режима крафта поверх указанного экрана дня.
        /// </summary>
        public StubCraftMode(ShopDayView view, EconomyConfig economyConfig = null)
        {
            _view = view != null ? view : throw new ArgumentNullException(nameof(view));
            _economyConfig = economyConfig;
        }

        /// <summary>
        /// Открывает панель-заглушку крафта, поддерживает открытие магазина ресурсов во время крафта
        /// и ждёт выбора «Успех», «Провал» или отмены.
        /// </summary>
        public async Awaitable<CraftResult> Run(CraftRequest request, CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
                return new CraftResult(CraftOutcomeKind.Cancelled);

            var completion = new AwaitableCompletionSource<CraftResult>();
            var openingShop = false;

            void OnSucceed()
            {
                var consumed = ComputeConsumedRecipe(request.Recipe);
                completion.TrySetResult(new CraftResult(CraftOutcomeKind.Succeeded, consumed));
            }

            void OnFail()
            {
                var consumed = _economyConfig != null && _economyConfig.ConsumeRecipeOnCraftFailure
                    ? ComputeConsumedRecipe(request.Recipe)
                    : Array.Empty<RecipeIngredient>();
                completion.TrySetResult(new CraftResult(CraftOutcomeKind.Failed, consumed));
            }

            async void OnResourceShopClicked()
            {
                if (openingShop || request.OpenResourceShopAsync == null || cancellationToken.IsCancellationRequested)
                    return;

                openingShop = true;

                try
                {
                    await request.OpenResourceShopAsync(cancellationToken);
                }
                catch (OperationCanceledException)
                {
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
                finally
                {
                    openingShop = false;
                }
            }

            _view.CraftSucceedClicked += OnSucceed;
            _view.CraftFailClicked += OnFail;
            _view.CraftResourceShopClicked += OnResourceShopClicked;
            _view.ShowCraftStub(request.ProductId, request.VariantId);

            try
            {
                using (cancellationToken.Register(
                    () => completion.TrySetResult(new CraftResult(CraftOutcomeKind.Cancelled))))
                {
                    return await completion.Awaitable;
                }
            }
            finally
            {
                _view.CraftSucceedClicked -= OnSucceed;
                _view.CraftFailClicked -= OnFail;
                _view.CraftResourceShopClicked -= OnResourceShopClicked;
            }
        }

        /// <summary>
        /// Вычисляет фактический расход по рецепту через общую точку расчёта экономии ресурса (100% по умолчанию).
        /// </summary>
        private static IReadOnlyList<RecipeIngredient> ComputeConsumedRecipe(IReadOnlyList<RecipeIngredient> recipe)
        {
            if (recipe == null || recipe.Count == 0)
                return Array.Empty<RecipeIngredient>();

            var amounts = new List<IngredientAmount>(recipe.Count);

            for (var index = 0; index < recipe.Count; index++)
            {
                var line = recipe[index];

                if (line != null && !string.IsNullOrWhiteSpace(line.IngredientId) && line.Amount > 0)
                    amounts.Add(new IngredientAmount(line.IngredientId, line.Amount));
            }

            var calculated = ResourceConsumptionCalculator.CalculateConsumption(amounts, 1f);
            var consumed = new List<RecipeIngredient>(calculated.Count);

            for (var index = 0; index < calculated.Count; index++)
                consumed.Add(new RecipeIngredient(calculated[index].IngredientId, calculated[index].Amount));

            return consumed;
        }
    }
}
