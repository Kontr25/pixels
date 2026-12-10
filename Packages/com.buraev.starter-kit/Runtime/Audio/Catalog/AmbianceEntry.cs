using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarterKit.Audio
{
    /// <summary>
    /// Строка каталога окружения: один зацикленный трек окружения по ключу. Звучит параллельно музыке в шине
    /// Ambiance. Пустой клип законен: такое окружение звучит тишиной, пока владелец не подставит клип.
    /// </summary>
    [Serializable]
    public sealed class AmbianceEntry : ILoopTrack
    {
        /// <summary>
        /// Ключ окружения: по нему окружение ставит вход экрана. Не пустой и в каталоге один.
        /// </summary>
        [SerializeField, Tooltip("Ключ окружения. Не пустой, в каталоге один.")]
        private string _key;

        /// <summary>
        /// Клип окружения. Пусто — тишина.
        /// </summary>
        [SerializeField, Tooltip("Клип окружения, зацикленный. Пусто — тишина.")]
        private AudioClip _clip;

        /// <summary>
        /// Громкость окружения в долях 0..1.
        /// </summary>
        [SerializeField, Range(0f, 1f), Tooltip("Громкость окружения в долях 0..1.")]
        private float _volume = 1f;

        /// <summary>
        /// Ключ окружения.
        /// </summary>
        public string Key => _key;

        /// <summary>
        /// Клип окружения. Пусто — тишина.
        /// </summary>
        public AudioClip Clip => _clip;

        /// <summary>
        /// Громкость окружения в долях 0..1.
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
