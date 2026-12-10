using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarterKit.Audio
{
    /// <summary>
    /// Строка каталога музыки: один трек по ключу. Трек всегда зациклен, разброса у него нет.
    /// Пустой клип законен: такой трек звучит тишиной, пока владелец не подставит клип.
    /// </summary>
    [Serializable]
    public sealed class MusicEntry : ILoopTrack
    {
        /// <summary>
        /// Ключ трека: по нему трек ставят триггеры и входы экранов. Не пустой и в каталоге один.
        /// </summary>
        [SerializeField, Tooltip("Ключ трека. Не пустой, в каталоге один.")]
        private string _key;

        /// <summary>
        /// Клип трека. Пусто — тишина.
        /// </summary>
        [SerializeField, Tooltip("Клип трека. Пусто — тишина.")]
        private AudioClip _clip;

        /// <summary>
        /// Громкость трека в долях 0..1.
        /// </summary>
        [SerializeField, Range(0f, 1f), Tooltip("Громкость трека в долях 0..1.")]
        private float _volume = 1f;

        /// <summary>
        /// Ключ трека.
        /// </summary>
        public string Key => _key;

        /// <summary>
        /// Клип трека. Пусто — тишина.
        /// </summary>
        public AudioClip Clip => _clip;

        /// <summary>
        /// Громкость трека в долях 0..1.
        /// </summary>
        public float Volume => _volume;

        /// <summary>
        /// Дописывает поломки строки с её номером: пустой ключ. Повторы ключей проверяет каталог: он видит соседей.
        /// </summary>
        public void CollectProblems(int index, List<string> problems)
        {
            if (problems == null)
                throw new ArgumentNullException(nameof(problems));

            if (string.IsNullOrWhiteSpace(_key))
                problems.Add($"строка {index + 1}: ключ пустой");
        }
    }
}
