using StarterKit.Tooltips;
using UnityEngine;

namespace Game.Testbed.TooltipLab
{
    /// <summary>
    /// Тестовый каталог второго типа окна подсказки: карточки товара с ценой и бонусом.
    /// </summary>
    [CreateAssetMenu(menuName = "Testbed/Tooltips/Price Catalog", fileName = "PriceTooltipCatalog")]
    public sealed class PriceTooltipCatalog : TooltipCatalog<PriceTooltipEntry, PriceTooltipData>
    {
        /// <summary>
        /// Преобразует запись товара в данные для <see cref="PriceTooltipView"/>.
        /// </summary>
        protected override PriceTooltipData BuildViewData(PriceTooltipEntry entry, object[] formatArgs)
        {
            return new PriceTooltipData(
                entry.Title,
                entry.Description,
                entry.Price,
                entry.BonusText,
                entry.Icon);
        }
    }
}
