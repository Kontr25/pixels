using System;
using System.Collections.Generic;

namespace Game.Player
{
    /// <summary>
    /// Снимок состояния игрока: базовые валюты и блоки всех подключённых и сохранённых разделов.
    /// </summary>
    [Serializable]
    public sealed class PlayerStateSnapshot
    {
        /// <summary>
        /// Монеты игрока на момент снимка.
        /// </summary>
        public int Coins;

        /// <summary>
        /// Похоть игрока на момент снимка.
        /// </summary>
        public int Lust;

        /// <summary>
        /// Блоки разделов механик.
        /// </summary>
        public List<PlayerSectionSnapshot> Sections = new List<PlayerSectionSnapshot>();
    }
}
