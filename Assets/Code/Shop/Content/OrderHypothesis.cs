using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Вариант гипотезы внутри заказа: ключ текста локализации, роль и необязательный собственный список товаров.
    /// </summary>
    [Serializable]
    public sealed class OrderHypothesis
    {
        /// <summary>
        /// Ключ текста гипотезы в словаре локализации.
        /// </summary>
        [SerializeField, Tooltip("Ключ текста гипотезы в таблице локализации.")]
        private string _textKey;

        /// <summary>
        /// Роль гипотезы в заказе.
        /// </summary>
        [SerializeField, Tooltip("Роль гипотезы: неверная, допустимая или приоритетная.")]
        private DeductionOptionRole _role;

        /// <summary>
        /// Необязательный собственный список товаров для этой гипотезы (до 6 элементов).
        /// Если пуст, используется общий список товаров заказа.
        /// </summary>
        [SerializeField, Tooltip("Свой список товаров гипотезы (1–6). Если пуст — берётся общий список заказа.")]
        private List<OrderProductOption> _products = new List<OrderProductOption>();

        /// <summary>
        /// Создаёт пустую гипотезу для сериализации Unity.
        /// </summary>
        public OrderHypothesis()
        {
        }

        /// <summary>
        /// Создаёт гипотезу с указанным ключом текста, ролью и необязательным списком товаров.
        /// </summary>
        public OrderHypothesis(
            string textKey,
            DeductionOptionRole role,
            IEnumerable<OrderProductOption> products = null)
        {
            _textKey = textKey;
            _role = role;
            _products = products != null ? new List<OrderProductOption>(products) : new List<OrderProductOption>();
        }

        /// <summary>
        /// Ключ текста гипотезы в словаре локализации.
        /// </summary>
        public string TextKey => _textKey;

        /// <summary>
        /// Роль гипотезы.
        /// </summary>
        public DeductionOptionRole Role => _role;

        /// <summary>Доступ к коллекции Products без команд изменения.</summary>
        private ReadOnlyListCache<OrderProductOption> _productsView;

        /// <summary>
        /// Собственный список товаров гипотезы (может быть пустым).
        /// </summary>
        public IReadOnlyList<OrderProductOption> Products => _productsView.Read(_products);
    }
}
