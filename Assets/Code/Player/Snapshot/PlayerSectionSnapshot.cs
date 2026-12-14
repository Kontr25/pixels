using System;

namespace Game.Player
{
    /// <summary>
    /// Сохраняемый блок одного раздела игрока: ключ и плоское содержимое раздела.
    /// </summary>
    [Serializable]
    public sealed class PlayerSectionSnapshot
    {
        /// <summary>
        /// Уникальный ключ раздела.
        /// </summary>
        public string Key;

        /// <summary>
        /// Содержимое раздела плоской строкой.
        /// </summary>
        public string Payload;
    }
}
