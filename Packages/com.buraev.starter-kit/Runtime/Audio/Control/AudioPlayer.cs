using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Serialization;

namespace StarterKit.Audio
{
    /// <summary>
    /// Проигрыватель звука: объект сцены входа с пулом источников, двумя источниками музыки и источником
    /// окружения. Звук из пула выходит в группу микшера своей шины: UI, SFX или Ambiance. При включении
    /// проверяет контент и настройки, регистрируется в <see cref="AudioController"/>, читает файл громкостей
    /// и применяет громкости к микшеру. Поломка контента — ошибки в лог с именем строки или параметра,
    /// проигрыватель не поднимается: звук молчит, пока владелец не поправит. Второй проигрыватель не поднимается.
    /// </summary>
    public sealed class AudioPlayer : MonoBehaviour
    {
        /// <summary>
        /// Настройки звука.
        /// </summary>
        [SerializeField, Tooltip("Настройки звука: микшер, длительность смены музыки, интервал, пул, файл громкостей.")]
        private AudioSettingsAsset _settings;

        /// <summary>
        /// Каталог звуков.
        /// </summary>
        [SerializeField, Tooltip("Каталог звуков.")]
        private SoundCatalog _sounds;

        /// <summary>
        /// Каталог музыки.
        /// </summary>
        [SerializeField, Tooltip("Каталог музыки.")]
        private MusicCatalog _music;

        /// <summary>
        /// Каталог окружения.
        /// </summary>
        [SerializeField, Tooltip("Каталог окружения: зацикленные треки окружения по ключу.")]
        private AmbianceCatalog _ambiance;

        /// <summary>
        /// Группа микшера для звуков пула на шине Ui.
        /// </summary>
        [SerializeField, Tooltip("Группа микшера для звуков интерфейса: Master/UI.")]
        private AudioMixerGroup _uiGroup;

        /// <summary>
        /// Группа микшера для звуков пула на шине Sfx.
        /// </summary>
        [FormerlySerializedAs("_soundGroup")]
        [SerializeField, Tooltip("Группа микшера для звуков игры: Master/Gameplay/SFX.")]
        private AudioMixerGroup _sfxGroup;

        /// <summary>
        /// Группа микшера для звуков пула на шине Ambiance.
        /// </summary>
        [SerializeField, Tooltip("Группа микшера для одиночных звуков окружения: Master/Gameplay/Ambiance.")]
        private AudioMixerGroup _ambianceGroup;

        /// <summary>
        /// Источник основной музыки, в группе BGM.
        /// </summary>
        [SerializeField, Tooltip("Источник основной музыки, в группе Master/Gameplay/BGM.")]
        private AudioSource _mainMusicSource;

        /// <summary>
        /// Источник ситуативной музыки, в группе BGM.
        /// </summary>
        [SerializeField, Tooltip("Источник ситуативной музыки, в группе Master/Gameplay/BGM.")]
        private AudioSource _coverMusicSource;

        /// <summary>
        /// Источник окружения, в группе Ambiance.
        /// </summary>
        [SerializeField, Tooltip("Источник окружения, в группе Master/Gameplay/Ambiance.")]
        private AudioSource _ambianceSource;

        /// <summary>
        /// Пул источников звука. Создаётся один раз при первом подъёме и живёт до уничтожения объекта.
        /// </summary>
        private SoundPool _pool;

        /// <summary>
        /// Проигрывание звуков. Пусто, пока проигрыватель не поднят.
        /// </summary>
        private SoundPlayback _soundPlayback;

        /// <summary>
        /// Музыка в два слоя. Пусто, пока проигрыватель не поднят.
        /// </summary>
        private MusicLayers _musicLayers;

        /// <summary>
        /// Окружение. Пусто, пока проигрыватель не поднят.
        /// </summary>
        private AmbianceLayer _ambianceLayer;

        /// <summary>
        /// Громкости. Пусто, пока проигрыватель не поднят.
        /// </summary>
        private AudioVolumes _volumes;

        /// <summary>
        /// Поднят ли проигрыватель и зарегистрирован ли в контроллере.
        /// </summary>
        private bool IsRegistered { get; set; }

        /// <summary>
        /// Проигрывание звуков. Пусто, пока проигрыватель не поднят.
        /// </summary>
        internal SoundPlayback Sounds => _soundPlayback;

        /// <summary>
        /// Музыка в два слоя. Пусто, пока проигрыватель не поднят.
        /// </summary>
        internal MusicLayers Music => _musicLayers;

        /// <summary>
        /// Окружение. Пусто, пока проигрыватель не поднят.
        /// </summary>
        internal AmbianceLayer Ambiance => _ambianceLayer;

        /// <summary>
        /// Громкости. Пусто, пока проигрыватель не поднят.
        /// </summary>
        internal AudioVolumes Volumes => _volumes;

        /// <summary>
        /// Поднимает проигрыватель при включении объекта.
        /// </summary>
        private void OnEnable()
        {
            Register();
        }

        /// <summary>
        /// Опускает проигрыватель при выключении объекта.
        /// </summary>
        private void OnDisable()
        {
            Unregister();
        }

        /// <summary>
        /// Поднимает проигрыватель: проверяет контент и настройки, регистрируется в контроллере, читает файл
        /// громкостей и применяет их, готовит пул, музыку и окружение, исполняет заказы музыки и окружения,
        /// пришедшие до подъёма.
        /// Поломки — ошибки в лог, подъёма нет.
        /// Повторный подъём поднятого ничего не делает.
        /// </summary>
        private void Register()
        {
            if (IsRegistered)
                return;

            var problems = new List<string>();
            CollectProblems(problems);

            if (problems.Count > 0)
            {
                for (var index = 0; index < problems.Count; index++)
                    AudioLog.Error($"проигрыватель '{name}' не поднят: {problems[index]}.");

                return;
            }

            if (!AudioController.TryAttach(this))
                return;

            _volumes = new AudioVolumes(_settings, Path.Combine(Application.persistentDataPath, _settings.VolumeFileName));
            _volumes.Load();
            _pool = _pool ?? new SoundPool(transform, _settings.PoolSize);
            _soundPlayback = new SoundPlayback(
                _sounds,
                _pool,
                new SoundBusGroups(_uiGroup, _sfxGroup, _ambianceGroup),
                _settings.SameSoundInterval);
            _musicLayers = new MusicLayers(
                _music,
                new MusicPlayer(_mainMusicSource),
                new MusicPlayer(_coverMusicSource),
                _settings.MusicFadeDuration);
            _ambianceLayer = new AmbianceLayer(_ambiance, new MusicPlayer(_ambianceSource), _settings.MusicFadeDuration);
            IsRegistered = true;
            AudioController.PlayPending(this);
        }

        /// <summary>
        /// Опускает проигрыватель: незаписанные громкости уходят в файл, все звуки, музыка и окружение останавливаются,
        /// смены обрываются, регистрация снимается.
        /// Неподнятый проигрыватель ничего не делает.
        /// </summary>
        private void Unregister()
        {
            if (!IsRegistered)
                return;

            IsRegistered = false;
            _volumes.SaveChanges();
            _soundPlayback.StopAll();
            _musicLayers.StopAll();
            _ambianceLayer.StopAll();
            _soundPlayback = null;
            _musicLayers = null;
            _ambianceLayer = null;
            _volumes = null;
            AudioController.Detach(this);
        }

        /// <summary>
        /// Складывает в список поломки настройки проигрывателя: незаданные ассеты и источники, поломки каталогов
        /// и настроек, отсутствие открытых параметров у микшера и групп у источников.
        /// </summary>
        private void CollectProblems(List<string> problems)
        {
            if (_settings == null)
                problems.Add("настройки звука не заданы");
            else
                CollectSettingsProblems(problems);

            if (_sounds == null)
                problems.Add("каталог звуков не задан");
            else
                _sounds.CollectProblems(problems);

            if (_music == null)
                problems.Add("каталог музыки не задан");
            else
                _music.CollectProblems(problems);

            if (_ambiance == null)
                problems.Add("каталог окружения не задан");
            else
                _ambiance.CollectProblems(problems);

            SoundBusGroups.CollectProblems(_uiGroup, _sfxGroup, _ambianceGroup, problems);
            MusicPlayer.CollectProblems(_mainMusicSource, "основная музыка", problems);
            MusicPlayer.CollectProblems(_coverMusicSource, "ситуативная музыка", problems);
            MusicPlayer.CollectProblems(_ambianceSource, "окружение", problems);
        }

        /// <summary>
        /// Дописывает поломки настроек звука и, если микшер задан, недостающие открытые параметры микшера.
        /// </summary>
        private void CollectSettingsProblems(List<string> problems)
        {
            _settings.CollectProblems(problems);

            if (_settings.Mixer != null)
                MixerVolumes.CollectProblems(_settings.Mixer, problems);
        }
    }
}
