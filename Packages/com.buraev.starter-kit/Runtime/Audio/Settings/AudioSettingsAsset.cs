using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Serialization;

namespace StarterKit.Audio
{
    /// <summary>
    /// Настройки звука: общий микшер, длительность смены музыки, минимальный интервал одинаковых звуков,
    /// размер пула источников, имя файла громкостей и громкости по умолчанию. Один ассет на проект;
    /// в рантайме только читается. Назван с окончанием «Asset», чтобы не путаться с настройками звука Unity.
    /// </summary>
    [CreateAssetMenu(menuName = "Starter Kit/Звук/Настройки звука", fileName = "AudioSettings")]
    public sealed class AudioSettingsAsset : ScriptableObject
    {
        /// <summary>
        /// Общий микшер игры: группы Master, UI, Gameplay и под ней BGM, Ambiance, SFX, Voice; у всех, кроме
        /// Gameplay, открытые параметры громкости.
        /// </summary>
        [SerializeField, Tooltip("Общий микшер: Master → UI и Gameplay → BGM, Ambiance, SFX, Voice; у всех, кроме Gameplay, открытые параметры громкости.")]
        private AudioMixer _mixer;

        /// <summary>
        /// Длительность плавной смены музыки в секундах: уход в ноль и нарастание — каждое по столько.
        /// </summary>
        [SerializeField, Min(0f), Tooltip("Длительность плавной смены музыки, с: уход в ноль и нарастание — каждое по столько.")]
        private float _musicFadeDuration = 1f;

        /// <summary>
        /// Минимальный интервал между одинаковыми звуками в секундах: повтор ключа раньше пропускается.
        /// </summary>
        [SerializeField, Min(0f), Tooltip("Минимальный интервал между одинаковыми звуками, с: повтор ключа раньше пропускается.")]
        private float _sameSoundInterval = 0.05f;

        /// <summary>
        /// Размер пула источников звука: столько звуков может звучать одновременно.
        /// </summary>
        [SerializeField, Min(1), Tooltip("Размер пула источников звука: столько звуков звучит одновременно.")]
        private int _poolSize = 4;

        /// <summary>
        /// Имя файла громкостей в папке данных приложения, рядом с папкой игр.
        /// </summary>
        [SerializeField, Tooltip("Имя файла громкостей в папке данных приложения, рядом с папкой игр.")]
        private string _volumeFileName = "audio.json";

        /// <summary>
        /// Общая громкость при первом запуске, пока файла громкостей нет.
        /// </summary>
        [SerializeField, Range(0f, 1f), Tooltip("Общая громкость при первом запуске, пока файла громкостей нет.")]
        private float _defaultMasterVolume = 1f;

        /// <summary>
        /// Громкость музыки при первом запуске.
        /// </summary>
        [SerializeField, Range(0f, 1f), Tooltip("Громкость музыки при первом запуске.")]
        private float _defaultMusicVolume = 1f;

        /// <summary>
        /// Громкость звуков при первом запуске: интерфейс, окружение и звуки игры.
        /// </summary>
        [FormerlySerializedAs("_defaultSfxVolume")]
        [SerializeField, Range(0f, 1f), Tooltip("Громкость звуков при первом запуске: интерфейс, окружение и звуки игры.")]
        private float _defaultSoundsVolume = 1f;

        /// <summary>
        /// Громкость голосов при первом запуске.
        /// </summary>
        [SerializeField, Range(0f, 1f), Tooltip("Громкость голосов — реплик Naninovel — при первом запуске.")]
        private float _defaultVoiceVolume = 1f;

        /// <summary>
        /// Общий микшер игры.
        /// </summary>
        public AudioMixer Mixer => _mixer;

        /// <summary>
        /// Длительность плавной смены музыки, с.
        /// </summary>
        public float MusicFadeDuration => _musicFadeDuration;

        /// <summary>
        /// Минимальный интервал между одинаковыми звуками, с.
        /// </summary>
        public float SameSoundInterval => _sameSoundInterval;

        /// <summary>
        /// Размер пула источников звука.
        /// </summary>
        public int PoolSize => _poolSize;

        /// <summary>
        /// Имя файла громкостей.
        /// </summary>
        public string VolumeFileName => _volumeFileName;

        /// <summary>
        /// Общая громкость по умолчанию.
        /// </summary>
        public float DefaultMasterVolume => _defaultMasterVolume;

        /// <summary>
        /// Громкость музыки по умолчанию.
        /// </summary>
        public float DefaultMusicVolume => _defaultMusicVolume;

        /// <summary>
        /// Громкость звуков по умолчанию.
        /// </summary>
        public float DefaultSoundsVolume => _defaultSoundsVolume;

        /// <summary>
        /// Громкость голосов по умолчанию.
        /// </summary>
        public float DefaultVoiceVolume => _defaultVoiceVolume;

        /// <summary>
        /// Складывает в список поломки настроек: нет микшера, отрицательные длительность и интервал,
        /// пул меньше одного, пустое имя файла. Пустой список — настройки верны.
        /// </summary>
        public void CollectProblems(List<string> problems)
        {
            if (problems == null)
                throw new ArgumentNullException(nameof(problems));

            if (_mixer == null)
                problems.Add("микшер не задан");

            if (_musicFadeDuration < 0f)
                problems.Add("длительность смены музыки меньше нуля");

            if (_sameSoundInterval < 0f)
                problems.Add("минимальный интервал одинаковых звуков меньше нуля");

            if (_poolSize < 1)
                problems.Add("размер пула источников меньше одного");

            if (string.IsNullOrWhiteSpace(_volumeFileName))
                problems.Add("имя файла громкостей пустое");
        }

        /// <summary>
        /// Проверяет настройки и пишет найденное в лог: одна ошибка на поломку, с именем ассета.
        /// Истина — поломок нет.
        /// </summary>
        public bool Validate()
        {
            var problems = new List<string>();
            CollectProblems(problems);

            for (var index = 0; index < problems.Count; index++)
                Debug.LogError($"Настройки звука '{name}': {problems[index]}.", this);

            return problems.Count == 0;
        }

        /// <summary>
        /// Проверяет настройки при чтении ассета и при каждой правке в редакторе.
        /// </summary>
        private void OnValidate()
        {
            Validate();
        }
    }
}
