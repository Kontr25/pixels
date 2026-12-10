using UnityEngine;

namespace StarterKit.Audio
{
    /// <summary>
    /// Что нужно источнику зацикленного трека от строки каталога: клип и громкость. Так играют и треки музыки,
    /// и треки окружения.
    /// </summary>
    internal interface ILoopTrack
    {
        /// <summary>
        /// Клип трека. Пусто — тишина.
        /// </summary>
        AudioClip Clip { get; }

        /// <summary>
        /// Громкость трека в долях 0..1.
        /// </summary>
        float Volume { get; }
    }
}
