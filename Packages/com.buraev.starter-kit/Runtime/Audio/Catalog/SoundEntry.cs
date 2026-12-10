using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarterKit.Audio
{
    /// <summary>
    /// Строка каталога звуков: один звук по ключу. Шина микшера, несколько клипов, разброс высоты и громкости,
    /// правило антиповтора. Пустой список клипов законен: такой звук звучит тишиной, пока владелец не подставит
    /// клипы. В старой строке без шины звук выходит в SFX.
    /// </summary>
    [Serializable]
    public sealed class SoundEntry
    {
        /// <summary>
        /// Ключ звука: по нему звук зовут триггеры. Не пустой и в каталоге один.
        /// </summary>
        [SerializeField, Tooltip("Ключ звука. Не пустой, в каталоге один.")]
        private string _key;

        /// <summary>
        /// Шина микшера, в которую выходит звук.
        /// </summary>
        [SerializeField, Tooltip("Шина микшера: Ui — клики и наведение, Sfx — звуки игры, Ambiance — одиночные звуки окружения.")]
        private SoundBus _bus = SoundBus.Sfx;

        /// <summary>
        /// Клипы звука: на каждый вызов берётся один, не из недавних. Пусто — тишина.
        /// </summary>
        [SerializeField, Tooltip("Клипы звука: на каждый вызов берётся один, не из недавних. Пусто — тишина.")]
        private AudioClip[] _clips = new AudioClip[0];

        /// <summary>
        /// Разброс высоты «от» и «до»: на каждый вызов случайная высота из него. Ноль внутри разброса запрещён.
        /// </summary>
        [SerializeField, Tooltip("Разброс высоты: X — от, Y — до. На каждый вызов случайная. Ноль внутри запрещён.")]
        private Vector2 _pitchRange = Vector2.one;

        /// <summary>
        /// Разброс громкости «от» и «до» в долях 0..1: на каждый вызов случайная громкость из него.
        /// </summary>
        [SerializeField, Tooltip("Разброс громкости в долях 0..1: X — от, Y — до. На каждый вызов случайная.")]
        private Vector2 _volumeRange = Vector2.one;

        /// <summary>
        /// Правило антиповтора: какие недавние клипы не выдаются снова.
        /// </summary>
        [SerializeField, Tooltip("Антиповтор: какие недавно сыгранные клипы не выдаются снова.")]
        private AntiRepeatMode _antiRepeat = AntiRepeatMode.HalfOfRecent;

        /// <summary>
        /// Ключ звука.
        /// </summary>
        public string Key => _key;

        /// <summary>
        /// Шина микшера, в которую выходит звук.
        /// </summary>
        public SoundBus Bus => _bus;

        /// <summary>
        /// Клипы звука. Пусто — тишина.
        /// </summary>
        public IReadOnlyList<AudioClip> Clips => _clips;

        /// <summary>
        /// Разброс высоты: X — от, Y — до.
        /// </summary>
        public Vector2 PitchRange => _pitchRange;

        /// <summary>
        /// Разброс громкости в долях 0..1: X — от, Y — до.
        /// </summary>
        public Vector2 VolumeRange => _volumeRange;

        /// <summary>
        /// Правило антиповтора.
        /// </summary>
        public AntiRepeatMode AntiRepeat => _antiRepeat;

        /// <summary>
        /// Дописывает поломки строки с её номером: пустой ключ, пустая ячейка клипа, перевёрнутый разброс,
        /// ноль в разбросе высоты, громкость вне 0..1. Повторы ключей проверяет каталог: он видит соседей.
        /// </summary>
        public void CollectProblems(int index, List<string> problems)
        {
            if (problems == null)
                throw new ArgumentNullException(nameof(problems));

            if (string.IsNullOrWhiteSpace(_key))
                problems.Add($"строка {index + 1}: ключ пустой");

            SoundRanges.CollectProblems($"строка {index + 1} ('{_key}')", this, problems);
        }
    }
}
