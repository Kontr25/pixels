using System;
using System.Collections.Generic;
using Game.Ids;
using UnityEngine;

namespace Game.Economy
{
    /// <summary>
    /// Общий конфиг экономики игры: стартовый склад, стартовый флаг открытости обмена валют,
    /// целочисленные курсы покупки и продажи похоти и правило списания рецепта при провале заглушки крафта.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Economy/Economy Config", fileName = "EconomyConfig")]
    public sealed class EconomyConfig : ScriptableObject
    {
        /// <summary>
        /// Стартовые остатки ингредиентов на складе при начале новой игры.
        /// </summary>
        [SerializeField, Tooltip("Стартовые остатки ингредиентов при начале новой игры.")]
        private List<IngredientAmount> _startingIngredients = new List<IngredientAmount>();

        /// <summary>
        /// Открыт ли обмен валют с самого начала новой игры (для релиза обычно выключено).
        /// </summary>
        [SerializeField, Tooltip("Открыт ли обмен валют по умолчанию с начала новой игры.")]
        private bool _currencyExchangeEnabledByDefault;

        /// <summary>
        /// Курс покупки похоти за монеты (отдаёте монеты → получаете похоть).
        /// </summary>
        [SerializeField, Tooltip("Курс покупки похоти за монеты (Give = монеты, Receive = похоть).")]
        private CurrencyExchangeRate _buyLustRate = new CurrencyExchangeRate(10, 1);

        /// <summary>
        /// Курс продажи похоти за монеты (отдаёте похоть → получаете монеты).
        /// </summary>
        [SerializeField, Tooltip("Курс продажи похоти за монеты (Give = похоть, Receive = монеты).")]
        private CurrencyExchangeRate _sellLustRate = new CurrencyExchangeRate(1, 5);

        /// <summary>
        /// Списывать ли ингредиенты рецепта при провале в заглушке крафта.
        /// </summary>
        [SerializeField, Tooltip("Списывать ли рецепт при провале в заглушке крафта.")]
        private bool _consumeRecipeOnCraftFailure;

        /// <summary>
        /// Стартовые остатки ингредиентов для новой игры.
        /// </summary>
        public IReadOnlyList<IngredientAmount> StartingIngredients => _startingIngredients;

        /// <summary>
        /// Открыт ли обмен валют с начала новой игры.
        /// </summary>
        public bool CurrencyExchangeEnabledByDefault => _currencyExchangeEnabledByDefault;

        /// <summary>
        /// Курс покупки похоти за монеты.
        /// </summary>
        public CurrencyExchangeRate BuyLustRate => _buyLustRate;

        /// <summary>
        /// Курс продажи похоти за монеты.
        /// </summary>
        public CurrencyExchangeRate SellLustRate => _sellLustRate;

        /// <summary>
        /// Списывать ли ингредиенты рецепта при провале в заглушке крафта.
        /// </summary>
        public bool ConsumeRecipeOnCraftFailure => _consumeRecipeOnCraftFailure;

        /// <summary>
        /// Заполняет параметры конфига экономики программно (используется при сборке ассета и в проверках).
        /// </summary>
        public void Configure(
            IEnumerable<IngredientAmount> startingIngredients,
            bool currencyExchangeEnabledByDefault,
            CurrencyExchangeRate buyLustRate,
            CurrencyExchangeRate sellLustRate,
            bool consumeRecipeOnCraftFailure)
        {
            _startingIngredients = startingIngredients != null
                ? new List<IngredientAmount>(startingIngredients)
                : new List<IngredientAmount>();
            _currencyExchangeEnabledByDefault = currencyExchangeEnabledByDefault;
            _buyLustRate = buyLustRate;
            _sellLustRate = sellLustRate;
            _consumeRecipeOnCraftFailure = consumeRecipeOnCraftFailure;
        }

        /// <summary>
        /// Собирает стартовый снимок секции склада по этому конфигу для новой игры и старых сохранений.
        /// </summary>
        public InventorySnapshot CreateStartingSnapshot()
        {
            var snapshot = new InventorySnapshot
            {
                IsCurrencyExchangeUnlocked = _currencyExchangeEnabledByDefault
            };
            var seenIds = new HashSet<string>(StringComparer.Ordinal);

            for (var index = 0; index < _startingIngredients.Count; index++)
            {
                var item = _startingIngredients[index];

                if (item == null || string.IsNullOrWhiteSpace(item.IngredientId))
                    continue;

                if (!seenIds.Add(item.IngredientId))
                    continue;

                snapshot.Items.Add(new InventoryItemSnapshot
                {
                    IngredientId = item.IngredientId,
                    Count = item.Amount < 0 ? 0 : item.Amount
                });
            }

            return snapshot;
        }

        /// <summary>
        /// Проверяет корректность курсов обмена (включая запрет арбитража) и ссылок стартового склада.
        /// </summary>
        public void CollectProblems(
            IngredientCatalog ingredientCatalog,
            IdCheck idCheck,
            List<string> problems)
        {
            if (problems == null)
                throw new ArgumentNullException(nameof(problems));

            if (!_buyLustRate.IsValid)
                problems.Add($"EconomyConfig '{name}': курс BuyLustRate должен иметь GiveAmount >= 1 и ReceiveAmount >= 1.");

            if (!_sellLustRate.IsValid)
                problems.Add($"EconomyConfig '{name}': курс SellLustRate должен иметь GiveAmount >= 1 и ReceiveAmount >= 1.");

            if (_buyLustRate.IsValid
                && _sellLustRate.IsValid
                && !CurrencyExchangeRules.IsAntiArbitrageValid(_buyLustRate, _sellLustRate))
            {
                problems.Add(
                    $"EconomyConfig '{name}': обнаружен арбитраж курсов обмена (BuyLust {_buyLustRate.GiveAmount}->{_buyLustRate.ReceiveAmount}, SellLust {_sellLustRate.GiveAmount}->{_sellLustRate.ReceiveAmount}).");
            }

            ValidateStartingIngredients(ingredientCatalog, idCheck, problems);
        }

        /// <summary>
        /// Проверяет список стартовых остатков на пустые ключи, отрицательные количества, дубли и ссылки на каталог.
        /// </summary>
        private void ValidateStartingIngredients(
            IngredientCatalog ingredientCatalog,
            IdCheck idCheck,
            List<string> problems)
        {
            var seenIds = new HashSet<string>(StringComparer.Ordinal);

            for (var index = 0; index < _startingIngredients.Count; index++)
            {
                var item = _startingIngredients[index];
                var context = $"EconomyConfig '{name}'.StartingIngredients[{index}]";

                if (item == null)
                {
                    problems.Add($"{context}: строка не задана.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(item.IngredientId))
                {
                    problems.Add($"{context}: пустой идентификатор ингредиента.");
                    continue;
                }

                if (!seenIds.Add(item.IngredientId))
                    problems.Add($"{context}: дубликат ингредиента '{item.IngredientId}' в стартовом складе.");

                if (item.Amount < 0)
                    problems.Add($"{context}: отрицательное стартовое количество ({item.Amount}) у '{item.IngredientId}'.");

                idCheck?.Check(IdFieldKind.Ingredient, item.IngredientId, $"{context}._ingredientId");

                if (ingredientCatalog != null && !ingredientCatalog.TryGetById(item.IngredientId, out _))
                    problems.Add($"{context}: ингредиент '{item.IngredientId}' не найден в IngredientCatalog.");
            }
        }
    }
}
