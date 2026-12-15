using System;
using UnityEngine;

namespace Game.Economy
{
    /// <summary>
    /// Описание одного ингредиента в правилах и экономике без визуальных ресурсов и текстов:
    /// идентификатор, цены за штуку и правило появления в магазине.
    /// </summary>
    [Serializable]
    public sealed class IngredientDefinition
    {
        /// <summary>
        /// Уникальный идентификатор ингредиента из каталога ключей.
        /// </summary>
        [SerializeField, Tooltip("Уникальный идентификатор ингредиента из каталога ключей.")]
        private string _id;

        /// <summary>
        /// Цена за одну штуку в монетах.
        /// </summary>
        [SerializeField, Min(0), Tooltip("Цена за одну штуку в монетах.")]
        private int _coinsCost;

        /// <summary>
        /// Цена за одну штуку в похоти.
        /// </summary>
        [SerializeField, Min(0), Tooltip("Цена за одну штуку в похоти.")]
        private int _lustCost;

        /// <summary>
        /// Режим доступности ингредиента в магазине.
        /// </summary>
        [SerializeField, Tooltip("Правило появления ингредиента в магазине ресурсов.")]
        private IngredientAvailabilityMode _availabilityMode;

        /// <summary>
        /// Номер биома (с 1), с которого ингредиент открывается при режиме <see cref="IngredientAvailabilityMode.FromBiomeDay"/>.
        /// </summary>
        [SerializeField, Min(1), Tooltip("Номер биома (с 1), начиная с которого ингредиент появляется в магазине.")]
        private int _unlockBiomeNumber = 1;

        /// <summary>
        /// Номер дня внутри биома (с 1), с которого ингредиент открывается при режиме <see cref="IngredientAvailabilityMode.FromBiomeDay"/>.
        /// </summary>
        [SerializeField, Min(1), Tooltip("Номер дня внутри биома (с 1), начиная с которого ингредиент появляется в магазине.")]
        private int _unlockDayNumber = 1;

        /// <summary>
        /// Создаёт пустую запись ингредиента для сериализации Unity.
        /// </summary>
        public IngredientDefinition()
        {
        }

        /// <summary>
        /// Создаёт запись ингредиента с заданными ценами и правилом открытия.
        /// </summary>
        public IngredientDefinition(
            string id,
            int coinsCost,
            int lustCost,
            IngredientAvailabilityMode availabilityMode = IngredientAvailabilityMode.Always,
            int unlockBiomeNumber = 1,
            int unlockDayNumber = 1)
        {
            _id = id ?? string.Empty;
            _coinsCost = coinsCost;
            _lustCost = lustCost;
            _availabilityMode = availabilityMode;
            _unlockBiomeNumber = unlockBiomeNumber;
            _unlockDayNumber = unlockDayNumber;
        }

        /// <summary>
        /// Уникальный идентификатор ингредиента.
        /// </summary>
        public string Id => _id ?? string.Empty;

        /// <summary>
        /// Цена за одну штуку в монетах.
        /// </summary>
        public int CoinsCost => _coinsCost;

        /// <summary>
        /// Цена за одну штуку в похоти.
        /// </summary>
        public int LustCost => _lustCost;

        /// <summary>
        /// Режим доступности ингредиента в магазине.
        /// </summary>
        public IngredientAvailabilityMode AvailabilityMode => _availabilityMode;

        /// <summary>
        /// Номер биома (с 1), с которого ингредиент открывается при режиме <see cref="IngredientAvailabilityMode.FromBiomeDay"/>.
        /// </summary>
        public int UnlockBiomeNumber => _unlockBiomeNumber;

        /// <summary>
        /// Номер дня внутри биома (с 1), с которого ингредиент открывается при режиме <see cref="IngredientAvailabilityMode.FromBiomeDay"/>.
        /// </summary>
        public int UnlockDayNumber => _unlockDayNumber;

        /// <summary>
        /// Задана ли ненулевая продажная цена хотя бы в одной валюте.
        /// </summary>
        public bool HasSellablePrice => _coinsCost > 0 || _lustCost > 0;
    }
}
