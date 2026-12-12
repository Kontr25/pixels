using StarterKit.Tooltips;
using StarterKit.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Vortex.Tools.UI.Attributes;
using Vortex.Tools.UI.StateSwitcher;

namespace Game.Testbed.TooltipLab
{
    /// <summary>
    /// Тестовое окно второго типа подсказки: карточка товара со своим оформлением, ценой, бонусом и иконкой.
    /// </summary>
    public sealed class PriceTooltipView : TooltipView<PriceTooltipData>
    {
        /// <summary>
        /// Название товара.
        /// </summary>
        [SerializeField] private TMP_Text _title;

        /// <summary>
        /// Описание товара.
        /// </summary>
        [SerializeField] private TMP_Text _description;

        /// <summary>
        /// Число цены.
        /// </summary>
        [SerializeField] private TMP_Text _priceValue;

        /// <summary>
        /// Текст бонуса.
        /// </summary>
        [SerializeField] private TMP_Text _bonusText;

        /// <summary>
        /// Иконка товара.
        /// </summary>
        [SerializeField] private Image _icon;

        /// <summary>
        /// Переключатель видимости блока иконки.
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _iconSwitcher;

        /// <summary>
        /// Переключатель видимости строки бонуса.
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _bonusSwitcher;

        /// <summary>
        /// Заполняет карточку товара готовыми данными.
        /// </summary>
        public override void Bind(PriceTooltipData data)
        {
            _title.text = data.Title;
            _description.text = data.Description;
            _priceValue.text = data.Price.ToString();
            _bonusText.text = data.HasBonus ? data.BonusText : string.Empty;
            _bonusSwitcher.Set(data.HasBonus ? VisibilityState.Visible : VisibilityState.Hidden);
            _icon.sprite = data.Icon;
            _iconSwitcher.Set(data.HasIcon ? VisibilityState.Visible : VisibilityState.Hidden);
        }
    }
}
