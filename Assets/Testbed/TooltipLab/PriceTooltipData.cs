using UnityEngine;

namespace Game.Testbed.TooltipLab
{
    /// <summary>
    /// Готовые данные представления для тестовой карточки товара с ценой и бонусом.
    /// </summary>
    public readonly struct PriceTooltipData
    {
        /// <summary>
        /// Собирает данные представления карточки товара.
        /// </summary>
        public PriceTooltipData(string title, string description, int price, string bonusText, Sprite icon)
        {
            Title = title ?? string.Empty;
            Description = description ?? string.Empty;
            Price = price;
            BonusText = bonusText ?? string.Empty;
            Icon = icon;
        }

        /// <summary>
        /// Название товара.
        /// </summary>
        public string Title { get; }

        /// <summary>
        /// Описание товара.
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// Цена товара.
        /// </summary>
        public int Price { get; }

        /// <summary>
        /// Текст бонуса или пустая строка.
        /// </summary>
        public string BonusText { get; }

        /// <summary>
        /// Иконка товара или пусто.
        /// </summary>
        public Sprite Icon { get; }

        /// <summary>
        /// Есть ли текст бонуса.
        /// </summary>
        public bool HasBonus => !string.IsNullOrEmpty(BonusText);

        /// <summary>
        /// Есть ли иконка.
        /// </summary>
        public bool HasIcon => Icon != null;
    }
}
