using System.Collections.Generic;
using UnityEngine;

namespace StarterKit.Audio
{
    /// <summary>
    /// Каталог звуков: строки-описания по ключу в одном ассете. Что за ключом стоит и кто его зовёт,
    /// каталог не знает.
    /// </summary>
    [CreateAssetMenu(menuName = "Starter Kit/Звук/Каталог звуков", fileName = "SoundCatalog")]
    public sealed class SoundCatalog : AudioCatalog<SoundEntry>
    {
        /// <summary>
        /// Имя каталога в сообщениях об ошибках.
        /// </summary>
        protected override string Title => "Каталог звуков";

        /// <summary>
        /// Ключ строки звука.
        /// </summary>
        protected override string KeyOf(SoundEntry entry)
        {
            return entry.Key;
        }

        /// <summary>
        /// Поломки строки звука: пустой ключ, разбросы.
        /// </summary>
        protected override void CollectEntryProblems(SoundEntry entry, int index, List<string> problems)
        {
            entry.CollectProblems(index, problems);
        }
    }
}
