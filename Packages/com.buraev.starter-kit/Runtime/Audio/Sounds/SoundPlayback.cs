using System;
using System.Collections.Generic;

namespace StarterKit.Audio
{
    /// <summary>
    /// Проигрывание коротких звуков: звук по ключу из каталога звуков — в группу микшера своей шины.
    /// Ключа нет в каталоге — одна ошибка на ключ. Пустой ключ и строка без клипов — тишина без записи.
    /// </summary>
    internal sealed class SoundPlayback
    {
        /// <summary>
        /// Каталог звуков.
        /// </summary>
        private readonly SoundCatalog _catalog;

        /// <summary>
        /// Пул источников.
        /// </summary>
        private readonly SoundPool _pool;

        /// <summary>
        /// Группы микшера по шинам.
        /// </summary>
        private readonly SoundBusGroups _groups;

        /// <summary>
        /// Звуки по ключу: интервал и антиповтор.
        /// </summary>
        private readonly KeyedSoundPlayer _sounds;

        /// <summary>
        /// Ключи, о которых уже написана ошибка «нет в каталоге».
        /// </summary>
        private readonly HashSet<string> _reportedMissing = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Берёт каталог, пул, группы шин и интервал из настроек.
        /// </summary>
        public SoundPlayback(SoundCatalog catalog, SoundPool pool, SoundBusGroups groups, float interval)
        {
            _catalog = catalog != null ? catalog : throw new ArgumentNullException(nameof(catalog));
            _pool = pool ?? throw new ArgumentNullException(nameof(pool));
            _groups = groups ?? throw new ArgumentNullException(nameof(groups));
            _sounds = new KeyedSoundPlayer(pool, interval);
        }

        /// <summary>
        /// Играет звук по ключу в группе его шины. Пустой ключ — тишина; ключа нет — одна ошибка на ключ;
        /// клипов нет — тишина; повтор раньше интервала — пропуск.
        /// </summary>
        public void Play(string key)
        {
            if (string.IsNullOrEmpty(key))
                return;

            if (!_catalog.TryFind(key, out var entry))
            {
                ReportMissing(key);
                return;
            }

            _sounds.Play(key, entry, _groups.Of(entry.Bus));
        }

        /// <summary>
        /// Обрывает все звуки.
        /// </summary>
        public void StopAll()
        {
            _pool.StopAll();
        }

        /// <summary>
        /// Пишет ошибку о ключе, которого нет в каталоге, один раз на ключ.
        /// </summary>
        private void ReportMissing(string key)
        {
            if (_reportedMissing.Add(key))
                AudioLog.Error($"звука '{key}' нет в каталоге '{_catalog.name}': тишина.");
        }
    }
}
