using System;
using System.Collections.Generic;
using System.Threading;
using Game.Economy;
using Game.Host;
using Game.Shop;
using Game.ShopView;
using StarterKit.Tooltips;
using UnityEngine;

namespace Game.Entry
{
    /// <summary>Координирует выбор товара, проверку склада и докупку до начала крафта.</summary>
    internal sealed class ProductSelection
    {
        /// <summary>
        /// Хозяин игры для запуска и прерывания сцен, проверки паузы, чтения состояния и валют.
        /// </summary>
        private readonly GameHost _host;

        /// <summary>
        /// Каталог ингредиентов экономики для расчёта нехватки и тупика.
        /// </summary>
        private readonly IngredientCatalog _ingredientCatalog;

        /// <summary>
        /// Конфиг экономики для учёта курсов обмена при проверке тупика.
        /// </summary>
        private readonly EconomyConfig _economyConfig;

        /// <summary>
        /// Каталог вида ингредиентов для ключей названий в подсказках рецепта.
        /// </summary>
        private readonly IngredientLookCatalog _ingredientLooks;

        /// <summary>
        /// Контроллер всплывающего окна магазина ресурсов и обмена валют.
        /// </summary>
        private readonly ResourceShopController _resourceShopController;

        /// <summary>Подключает правила склада и доступ к магазину для докупки.</summary>
        public ProductSelection(GameHost host, IngredientCatalog ingredients, EconomyConfig economy,
            IngredientLookCatalog looks, ResourceShopController shop)
        {
            _host = host;
            _ingredientCatalog = ingredients;
            _economyConfig = economy;
            _ingredientLooks = looks;
            _resourceShopController = shop;
        }

        /// <summary>
        /// Проводит этап 2 дедукции (выбор товара с проверкой ингредиентов по детерминированному рецепту после
        /// множителя расхода без вероятностной экономии, докупкой и защитой от тупика).
        /// </summary>
        public async Awaitable<bool> RunProductsAsync(
            ServiceSession session,
            int biomeIndex,
            int dayIndex,
            ShopDayView view,
            CancellationToken exitToken,
            CancellationToken timeoutToken,
            CancellationToken phaseToken)
        {
            var phaseDone = new AwaitableCompletionSource<bool>();
            var recipes = new List<IReadOnlyList<IngredientAmount>>(session.ActiveProducts.Count);
            foreach (var option in session.ActiveProducts)
                recipes.Add(ServiceRecipe.Required(option, session.Parameters.ResourceConsumptionMultiplier));

            void Refresh()
            {
                if (exitToken.IsCancellationRequested)
                    return;

                if (session.Phase != ServicePhase.ProductSelection)
                {
                    _resourceShopController.Close();
                    TooltipController.HideAll();
                    phaseDone.TrySetResult(true);
                    return;
                }

                var data = _host.ReadSection<InventorySection, (List<ProductSlotViewData> items, bool deadlock)>(
                    inventory => (BuildProductViewData(session, inventory, recipes),
                        IsDeadlock(session, inventory, biomeIndex, dayIndex, recipes)));
                view.ShowProducts(data.items, data.deadlock);
            }

            void OnCurrenciesChanged(int coins, int lust)
            {
                if (!_resourceShopController.IsChangingBalance)
                    Refresh();
            }

            void OnSlotClicked(int index)
            {
                if (!session.CanSelectProduct(index))
                    return;

                var effectiveAmounts = recipes[index];
                if (!_host.ReadSection<InventorySection, bool>(
                    inventory => RecipeEconomyRules.HasIngredients(effectiveAmounts, inventory)))
                {
                    TooltipController.HideAll();
                    _resourceShopController.OpenForMissingIngredients(effectiveAmounts, biomeIndex, dayIndex);
                    return;
                }

                _resourceShopController.Close();
                session.SelectProduct(index);
            }

            void OnResourceShopClicked()
            {
                if (session.Phase != ServicePhase.ProductSelection)
                    return;

                TooltipController.HideAll();
                _resourceShopController.Open(biomeIndex, dayIndex);
            }

            void OnReleaseGuestClicked()
            {
                if (session.Phase != ServicePhase.ProductSelection)
                    return;

                if (!_host.ReadSection<InventorySection, bool>(
                    inventory => IsDeadlock(session, inventory, biomeIndex, dayIndex, recipes)))
                    return;

                _resourceShopController.Close();
                session.FailByNoResources();
            }

            try
            {
                session.StateChanged += Refresh;
                _resourceShopController.InventoryOrCurrenciesChanged += Refresh;
                _host.CurrenciesChanged += OnCurrenciesChanged;
                view.ProductPanel.SlotClicked += OnSlotClicked;
                view.ResourceShopClicked += OnResourceShopClicked;
                view.ProductPanel.ReleaseGuestClicked += OnReleaseGuestClicked;
                view.SetResourceShopAvailable(true);
                Refresh();

                using (phaseToken.Register(() => phaseDone.TrySetResult(false)))
                {
                    var completed = await phaseDone.Awaitable;

                    if (exitToken.IsCancellationRequested)
                        return false;

                    if (timeoutToken.IsCancellationRequested)
                        return true;

                    return completed;
                }
            }
            finally
            {
                session.StateChanged -= Refresh;
                _resourceShopController.InventoryOrCurrenciesChanged -= Refresh;
                _host.CurrenciesChanged -= OnCurrenciesChanged;
                view.ProductPanel.SlotClicked -= OnSlotClicked;
                view.ResourceShopClicked -= OnResourceShopClicked;
                view.ProductPanel.ReleaseGuestClicked -= OnReleaseGuestClicked;
                _resourceShopController.Close();
                TooltipController.HideAll();
                view.SetResourceShopAvailable(false);
            }
        }

        /// <summary>
        /// Проверяет ресурсный тупик для всех не отброшенных товаров на столе по детерминированному рецепту (Inv-7).
        /// </summary>
        private bool IsDeadlock(
            ServiceSession session,
            InventorySection inventory,
            int biomeIndex,
            int dayIndex,
            IReadOnlyList<IReadOnlyList<IngredientAmount>> recipes)
        {
            var options = session.ActiveProducts;
            var nonRejectedRecipes = new List<IReadOnlyList<IngredientAmount>>(options.Count);

            for (var index = 0; index < options.Count; index++)
            {
                if (session.IsProductRejected(index))
                    continue;

                nonRejectedRecipes.Add(recipes[index]);
            }

            return RecipeEconomyRules.IsNoResourcesDeadlock(
                nonRejectedRecipes,
                _ingredientCatalog,
                _economyConfig,
                inventory,
                biomeIndex,
                dayIndex,
                _host.Coins,
                _host.Lust);
        }

        /// <summary>
        /// Преобразует активные товары модели в данные отображения слотов с учётом нехватки ингредиентов
        /// и детерминированного множителя расхода (без вероятностной экономии, Inv-7).
        /// </summary>
        private List<ProductSlotViewData> BuildProductViewData(
            ServiceSession session,
            InventorySection inventory,
            IReadOnlyList<IReadOnlyList<IngredientAmount>> recipes)
        {
            var options = session.ActiveProducts;
            var items = new List<ProductSlotViewData>(options.Count);

            for (var index = 0; index < options.Count; index++)
            {
                var option = options[index];
                var effectiveAmounts = recipes[index];
                ProductSlotState state;

                if (session.IsProductRejected(index))
                    state = ProductSlotState.Rejected;
                else if (!RecipeEconomyRules.HasIngredients(effectiveAmounts, inventory))
                    state = ProductSlotState.InsufficientIngredients;
                else
                    state = ProductSlotState.Available;

                var recipeLines = BuildRecipeLines(effectiveAmounts, inventory);
                items.Add(new ProductSlotViewData(option.Product.Id, state, option.VariantId, recipeLines));
            }

            return items;
        }

        /// <summary>
        /// Собирает строки состава рецепта с локализованными ключами названий и остатками для подсказки.
        /// </summary>
        private IReadOnlyList<ProductRecipeLineViewData> BuildRecipeLines(
            IReadOnlyList<IngredientAmount> recipe,
            InventorySection inventory)
        {
            if (recipe == null || recipe.Count == 0)
                return Array.Empty<ProductRecipeLineViewData>();

            var lines = new List<ProductRecipeLineViewData>(recipe.Count);

            for (var index = 0; index < recipe.Count; index++)
            {
                var item = recipe[index];
                var nameKey = _ingredientLooks != null && _ingredientLooks.TryGetEntry(item.IngredientId, out var look)
                    ? look.NameKey
                    : item.IngredientId;
                var inStock = inventory != null ? inventory.CountOf(item.IngredientId) : 0;
                lines.Add(new ProductRecipeLineViewData(nameKey, inStock, item.Amount));
            }

            return lines;
        }
    }
}
