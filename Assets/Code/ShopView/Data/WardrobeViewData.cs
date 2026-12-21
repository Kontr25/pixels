using System;
using System.Collections.Generic;

namespace Game.ShopView
{
    /// <summary>
    /// Полный снимок данных для отрисовки всплывающей панели гардероба Хорни.
    /// </summary>
    public readonly struct WardrobeViewData
    {
        /// <summary>
        /// Создаёт полный снимок состояния панели гардероба.
        /// </summary>
        public WardrobeViewData(
            string selectedSkinId,
            IReadOnlyList<WardrobeItemViewData> skins,
            bool hasSelectedSkin,
            WardrobeItemViewData baseLook,
            IReadOnlyList<WardrobeItemViewData> outfits)
        {
            SelectedSkinId = selectedSkinId ?? string.Empty;
            Skins = skins ?? Array.Empty<WardrobeItemViewData>();
            HasSelectedSkin = hasSelectedSkin;
            BaseLook = baseLook;
            Outfits = outfits ?? Array.Empty<WardrobeItemViewData>();
        }

        /// <summary>
        /// Идентификатор скина, выбранного игроком для просмотра списка его аутфитов.
        /// </summary>
        public string SelectedSkinId { get; }

        /// <summary>
        /// Карточки всех скинов Хорни из каталога.
        /// </summary>
        public IReadOnlyList<WardrobeItemViewData> Skins { get; }

        /// <summary>
        /// Выбран ли валидный скин для отображения блока его базового вида и аутфитов.
        /// </summary>
        public bool HasSelectedSkin { get; }

        /// <summary>
        /// Данные карточки «Базовый вид» выбранного скина.
        /// </summary>
        public WardrobeItemViewData BaseLook { get; }

        /// <summary>
        /// Карточки всех аутфитов выбранного скина.
        /// </summary>
        public IReadOnlyList<WardrobeItemViewData> Outfits { get; }
    }
}
