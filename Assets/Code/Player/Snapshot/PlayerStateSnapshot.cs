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

        /// <summary>Сравнивает валюты и содержимое секций двух проверенных снимков независимо от порядка.</summary>
        public bool HasSameContents(PlayerStateSnapshot other)
        {
            if (other == null || Coins != other.Coins || Lust != other.Lust || Sections.Count != other.Sections.Count)
                return false;

            foreach (var section in Sections)
            {
                var match = other.Sections.Find(block => block.Key == section.Key);
                if (match == null || match.Payload != section.Payload)
                    return false;
            }

            return true;
        }
    }
}
