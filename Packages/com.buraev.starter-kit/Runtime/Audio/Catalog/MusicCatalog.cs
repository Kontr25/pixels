using System.Collections.Generic;
using UnityEngine;

namespace StarterKit.Audio
{
    /// <summary>
    /// Каталог музыки: строки-треки по ключу в одном ассете. Один и тот же ключ в каталоге звуков
    /// и в каталоге музыки — не ошибка: каталоги независимы.
    /// </summary>
    [CreateAssetMenu(menuName = "Starter Kit/Звук/Каталог музыки", fileName = "MusicCatalog")]
    public sealed class MusicCatalog : AudioCatalog<MusicEntry>
    {
        /// <summary>
        /// Имя каталога в сообщениях об ошибках.
        /// </summary>
        protected override string Title => "Каталог музыки";

        /// <summary>
        /// Ключ строки трека.
        /// </summary>
        protected override string KeyOf(MusicEntry entry)
        {
            return entry.Key;
        }

        /// <summary>
        /// Поломки строки трека: пустой ключ.
        /// </summary>
        protected override void CollectEntryProblems(MusicEntry entry, int index, List<string> problems)
        {
            entry.CollectProblems(index, problems);
        }
    }
}
