using System;
using System.Collections.Generic;
using StarterKit.Tooltips;
using UnityEngine;

namespace Game.Testbed.TooltipLab
{
    /// <summary>
    /// Тестовая запись второго типа подсказки (карточка товара): заголовок, описание, цена, бонус и иконка.
    /// Показывает, как в игре добавляется собственный тип окна без правок StarterKit.
    /// </summary>
    [Serializable]
    public sealed class PriceTooltipEntry : TooltipEntry
    {
        /// <summary>
        /// Название товара.
        /// </summary>
        [SerializeField] private string _title;

        /// <summary>
        /// Описание товара.
        /// </summary>
        [SerializeField, TextArea] private string _description;

        /// <summary>
        /// Цена товара.
        /// </summary>
        [SerializeField, Min(0)] private int _price;

        /// <summary>
        /// Дополнительная строка бонуса или разницы (необязательно).
        /// </summary>
        [SerializeField] private string _bonusText;

        /// <summary>
        /// Иконка товара (необязательно).
        /// </summary>
        [SerializeField] private Sprite _icon;

        /// <summary>
        /// Название товара.
        /// </summary>
        public string Title => _title;

        /// <summary>
        /// Описание товара.
        /// </summary>
        public string Description => _description;

        /// <summary>
        /// Цена товара.
        /// </summary>
        public int Price => _price;

        /// <summary>
        /// Дополнительная строка бонуса.
        /// </summary>
        public string BonusText => _bonusText;

        /// <summary>
        /// Иконка товара или пусто.
        /// </summary>
        public Sprite Icon => _icon;

        /// <summary>
        /// Проверяет идентификатор, название и описание.
        /// </summary>
        public override void Validate(List<string> problems, string context)
        {
            base.Validate(problems, context);

            if (string.IsNullOrWhiteSpace(_title))
                problems.Add($"{context}: пустое название товара");

            if (string.IsNullOrWhiteSpace(_description))
                problems.Add($"{context}: пустое описание товара");
        }
    }
}
