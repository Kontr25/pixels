using System.Collections.Generic;
using UnityEngine;

namespace StarterKit.Audio
{
    /// <summary>
    /// Каталог окружения: строки-треки окружения по ключу в одном ассете. Один и тот же ключ здесь и в других
    /// каталогах звука — не ошибка: каталоги независимы.
    /// </summary>
    [CreateAssetMenu(menuName = "Starter Kit/Звук/Каталог окружения", fileName = "AmbianceCatalog")]
    public sealed class AmbianceCatalog : AudioCatalog<AmbianceEntry>
    {
        /// <summary>
        /// Имя каталога в сообщениях об ошибках.
        /// </summary>
        protected override string Title => "Каталог окружения";

        /// <summary>
        /// Ключ строки окружения.
        /// </summary>
        protected override string KeyOf(AmbianceEntry entry)
        {
            return entry.Key;
        }

        /// <summary>
        /// Поломки строки окружения: пустой ключ.
        /// </summary>
        protected override void CollectEntryProblems(AmbianceEntry entry, int index, List<string> problems)
        {
            entry.CollectProblems(index, problems);
        }
    }
}
