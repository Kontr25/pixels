using System;
using UnityEngine;
using UnityEngine.Audio;

namespace StarterKit.Audio
{
    /// <summary>
    /// Четыре громкости в рантайме: общая, музыка, звуки, голоса. Каждое изменение сразу применяется к микшеру;
    /// файл громкостей пишется по <see cref="SaveChanges"/>, если громкости менялись. При подъёме файл читается.
    /// </summary>
    internal sealed class AudioVolumes
    {
        /// <summary>
        /// Микшер, к которому применяются громкости.
        /// </summary>
        private readonly AudioMixer _mixer;

        /// <summary>
        /// Путь к файлу громкостей.
        /// </summary>
        private readonly string _path;

        /// <summary>
        /// Текущие громкости. До чтения файла — умолчания из настроек.
        /// </summary>
        private readonly VolumeData _data;

        /// <summary>
        /// Менялись ли громкости с прошлой записи файла.
        /// </summary>
        private bool _changed;

        /// <summary>
        /// Берёт микшер и умолчания из настроек; путь к файлу — у вызывающего.
        /// </summary>
        public AudioVolumes(AudioSettingsAsset settings, string path)
        {
            if (settings == null)
                throw new ArgumentNullException(nameof(settings));

            _mixer = settings.Mixer;
            _path = path;
            _data = new VolumeData
            {
                Master = settings.DefaultMasterVolume,
                Music = settings.DefaultMusicVolume,
                Sfx = settings.DefaultSoundsVolume,
                Voice = settings.DefaultVoiceVolume
            };
        }

        /// <summary>
        /// Общая громкость 0..1.
        /// </summary>
        public float Master => _data.Master;

        /// <summary>
        /// Громкость музыки 0..1.
        /// </summary>
        public float Music => _data.Music;

        /// <summary>
        /// Громкость звуков 0..1: интерфейс, окружение и звуки игры.
        /// </summary>
        public float Sounds => _data.Sfx;

        /// <summary>
        /// Громкость голосов 0..1 — реплик Naninovel.
        /// </summary>
        public float Voice => _data.Voice;

        /// <summary>
        /// Читает файл громкостей и применяет громкости к микшеру. Файла нет или он не читается —
        /// остаются умолчания, предупреждение в лог; файл появится при первом изменении.
        /// </summary>
        public void Load()
        {
            if (!VolumeFile.TryRead(_path, _data, out var problem))
                AudioLog.Warning($"файл громкостей '{_path}' не прочитан ({problem}): громкости по умолчанию.");

            Clamp();
            Apply();
        }

        /// <summary>
        /// Ставит общую громкость: обрезает в 0..1 и применяет к микшеру. Файл пишет <see cref="SaveChanges"/>.
        /// </summary>
        public void SetMaster(float value)
        {
            _data.Master = Mathf.Clamp01(value);
            Apply();
            _changed = true;
        }

        /// <summary>
        /// Ставит громкость музыки: обрезает в 0..1 и применяет к микшеру. Файл пишет <see cref="SaveChanges"/>.
        /// </summary>
        public void SetMusic(float value)
        {
            _data.Music = Mathf.Clamp01(value);
            Apply();
            _changed = true;
        }

        /// <summary>
        /// Ставит громкость звуков: обрезает в 0..1 и применяет к микшеру. Файл пишет <see cref="SaveChanges"/>.
        /// </summary>
        public void SetSounds(float value)
        {
            _data.Sfx = Mathf.Clamp01(value);
            Apply();
            _changed = true;
        }

        /// <summary>
        /// Ставит громкость голосов: обрезает в 0..1 и применяет к микшеру. Файл пишет <see cref="SaveChanges"/>.
        /// </summary>
        public void SetVoice(float value)
        {
            _data.Voice = Mathf.Clamp01(value);
            Apply();
            _changed = true;
        }

        /// <summary>
        /// Пишет файл громкостей, если они менялись с прошлой записи: так одно движение ползунка — одна запись
        /// на диск, а не запись на каждый шаг.
        /// </summary>
        public void SaveChanges()
        {
            if (!_changed)
                return;

            _changed = false;
            Save();
        }

        /// <summary>
        /// Применяет текущие громкости к микшеру.
        /// </summary>
        public void Apply()
        {
            MixerVolumes.Apply(_mixer, _data.Master, _data.Music, _data.Sfx, _data.Voice);
        }

        /// <summary>
        /// Обрезает прочитанные из файла громкости в 0..1: чужой файл не делает громкость отрицательной.
        /// </summary>
        private void Clamp()
        {
            _data.Master = Mathf.Clamp01(_data.Master);
            _data.Music = Mathf.Clamp01(_data.Music);
            _data.Sfx = Mathf.Clamp01(_data.Sfx);
            _data.Voice = Mathf.Clamp01(_data.Voice);
        }

        /// <summary>
        /// Переписывает файл громкостей подменой. Сбой записи — предупреждение:
        /// громкости в микшере уже стоят, файл догонит при следующей записи изменений.
        /// </summary>
        private void Save()
        {
            try
            {
                VolumeFile.Write(_path, _data);
            }
            catch (Exception exception)
            {
                AudioLog.Warning($"файл громкостей '{_path}' не записан: {exception.Message}.");
            }
        }
    }
}
