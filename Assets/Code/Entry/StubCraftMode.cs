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
        /// Генератор случайных чисел для броска вероятностной экономии ингредиента.
        /// </summary>
        private readonly System.Random _random;

        /// <summary>
        /// Создаёт заглушку режима крафта поверх указанного экрана дня.
        /// </summary>
        public StubCraftMode(
            ShopDayView view,
            EconomyConfig economyConfig = null,
            System.Random random = null)
        {
            _view = view != null ? view : throw new ArgumentNullException(nameof(view));
            _economyConfig = economyConfig;
            _random = random ?? new System.Random();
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
                var consumed = ComputeConsumedRecipe(request);
                completion.TrySetResult(new CraftResult(CraftOutcomeKind.Succeeded, consumed));
            }

            void OnFail()
            {
                var consumed = _economyConfig != null && _economyConfig.ConsumeRecipeOnCraftFailure
                    ? ComputeConsumedRecipe(request)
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
            _view.ResourceShopClicked += OnResourceShopClicked;
            _view.SetResourceShopAvailable(request.OpenResourceShopAsync != null);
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
                _view.SetResourceShopAvailable(false);
                _view.CraftSucceedClicked -= OnSucceed;
                _view.CraftFailClicked -= OnFail;
                _view.ResourceShopClicked -= OnResourceShopClicked;
            }
        }

        /// <summary>
        /// Вычисляет фактический расход по рецепту через общую точку расчёта экономии ресурса
        /// с учётом множителя расхода и вероятностного шанса бесплатной экономии из <paramref name="request"/>.
        /// </summary>
        private IReadOnlyList<RecipeIngredient> ComputeConsumedRecipe(CraftRequest request)
        {
            var recipe = request.Recipe;

            if (recipe == null || recipe.Count == 0)
                return Array.Empty<RecipeIngredient>();

            var amounts = new List<IngredientAmount>(recipe.Count);

            for (var index = 0; index < recipe.Count; index++)
            {
                var line = recipe[index];

                if (line != null && !string.IsNullOrWhiteSpace(line.IngredientId) && line.Amount > 0)
                    amounts.Add(new IngredientAmount(line.IngredientId, line.Amount));
            }

            var calculated = ResourceConsumptionCalculator.CalculateConsumption(
                amounts,
                request.ResourceConsumptionMultiplier,
                ResourceRoundingMode.RoundUp,
                request.FreeIngredientChancePercent,
                _random);
            var consumed = new List<RecipeIngredient>(calculated.Count);

            for (var index = 0; index < calculated.Count; index++)
                consumed.Add(new RecipeIngredient(calculated[index].IngredientId, calculated[index].Amount));

            return consumed;
        }
    }
}
