using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using Random = UnityEngine.Random;

namespace StarterKit.Audio
{
    /// <summary>
    /// Играет найденную строку звука под её ключом: пропуск повтора раньше минимального интервала, клип
    /// не из недавних, случайные высота и громкость из разброса, источник из пула в заданной группе микшера.
    /// История недавних клипов и время последнего вызова живут по ключу здесь, в ассет не пишутся.
    /// </summary>
    internal sealed class KeyedSoundPlayer
    {
        /// <summary>
        /// Пул источников.
        /// </summary>
        private readonly SoundPool _pool;

        /// <summary>
        /// Минимальный интервал между одинаковыми звуками, с.
        /// </summary>
        private readonly float _interval;

        /// <summary>
        /// История недавних клипов по ключу.
        /// </summary>
        private readonly Dictionary<string, ClipHistory> _histories = new Dictionary<string, ClipHistory>(StringComparer.Ordinal);

        /// <summary>
        /// Время последнего вызова по ключу в секундах реального времени.
        /// </summary>
        private readonly Dictionary<string, float> _lastPlayed = new Dictionary<string, float>(StringComparer.Ordinal);

        /// <summary>
        /// Берёт пул и интервал из настроек.
        /// </summary>
        public KeyedSoundPlayer(SoundPool pool, float interval)
        {
            _pool = pool ?? throw new ArgumentNullException(nameof(pool));
            _interval = interval;
        }

        /// <summary>
        /// Играет строку под ключом в группе микшера. Клипов нет или повтор раньше интервала — тишина.
        /// </summary>
        public void Play(string key, SoundEntry entry, AudioMixerGroup group)
        {
            if (entry.Clips.Count == 0 || IsTooSoon(key))
                return;

            _lastPlayed[key] = Time.realtimeSinceStartup;
            var clip = HistoryOf(key).Pick(entry);
            var pitch = Random.Range(entry.PitchRange.x, entry.PitchRange.y);
            var volume = Random.Range(entry.VolumeRange.x, entry.VolumeRange.y);
            _pool.Play(clip, pitch, volume, group);
        }

        /// <summary>
        /// Звучал ли тот же ключ меньше минимального интервала назад.
        /// </summary>
        private bool IsTooSoon(string key)
        {
            return _lastPlayed.TryGetValue(key, out var last) && Time.realtimeSinceStartup - last < _interval;
        }

        /// <summary>
        /// История недавних клипов ключа; у нового ключа заводится.
        /// </summary>
        private ClipHistory HistoryOf(string key)
        {
            if (!_histories.TryGetValue(key, out var history))
            {
                history = new ClipHistory();
                _histories[key] = history;
            }

            return history;
        }
    }
}
