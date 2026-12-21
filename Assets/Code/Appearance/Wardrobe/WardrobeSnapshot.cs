using System;
using System.Collections.Generic;

namespace Game.Appearance
{
    /// <summary>
    /// Плоский снимок сохраняемой секции гардероба Хорни: текущий надетый облик, открытые скины и аутфиты,
    /// сюжетные разблокировки к покупке и последний выбранный аутфит для каждого скина.
    /// </summary>
    [Serializable]
    public sealed class WardrobeSnapshot
    {
        /// <summary>
        /// Идентификатор текущего надетого скина Хорни.
        /// </summary>
        public string EquippedSkinId = string.Empty;

        /// <summary>
        /// Идентификатор текущего надетого аутфита Хорни (пусто — базовый вид текущего скина).
        /// </summary>
        public string EquippedOutfitId = string.Empty;

        /// <summary>
        /// Уникальные идентификаторы купленных или полученных скинов Хорни.
        /// </summary>
        public List<string> OwnedSkinIds = new List<string>();

        /// <summary>
        /// Уникальные идентификаторы купленных или полученных аутфитов Хорни.
        /// </summary>
        public List<string> OwnedOutfitIds = new List<string>();

        /// <summary>
        /// Уникальные идентификаторы скинов, открытых к покупке через программное API.
        /// </summary>
        public List<string> StoryUnlockedSkinIds = new List<string>();

        /// <summary>
        /// Уникальные идентификаторы аутфитов, открытых к покупке через программное API.
        /// </summary>
        public List<string> StoryUnlockedOutfitIds = new List<string>();

        /// <summary>
        /// Последний выбранный аутфит для каждого скина.
        /// </summary>
        public List<SkinLastOutfitSnapshot> LastOutfitPerSkin = new List<SkinLastOutfitSnapshot>();
    }
}
