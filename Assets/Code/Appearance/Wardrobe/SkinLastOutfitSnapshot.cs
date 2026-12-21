using System;

namespace Game.Appearance
{
    /// <summary>
    /// Сохраняемая пара «скин Хорни → последний выбранный аутфит этого скина».
    /// Имена полей являются частью формата сохранения и не подлежат переименованию.
    /// </summary>
    [Serializable]
    public sealed class SkinLastOutfitSnapshot
    {
        /// <summary>
        /// Идентификатор скина Хорни.
        /// </summary>
        public string SkinId = string.Empty;

        /// <summary>
        /// Идентификатор последнего надетого аутфита этого скина или пустая строка для базового вида.
        /// </summary>
        public string OutfitId = string.Empty;
    }
}
