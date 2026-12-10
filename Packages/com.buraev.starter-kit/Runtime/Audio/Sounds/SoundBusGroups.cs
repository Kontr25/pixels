using System;
using System.Collections.Generic;
using UnityEngine.Audio;

namespace StarterKit.Audio
{
    /// <summary>
    /// Группы микшера по шинам звука: куда выходит звук из пула. Группы задаются у проигрывателя в инспекторе.
    /// </summary>
    internal sealed class SoundBusGroups
    {
        /// <summary>
        /// Группа интерфейса: Master/UI.
        /// </summary>
        private readonly AudioMixerGroup _ui;

        /// <summary>
        /// Группа звуков игры: Master/Gameplay/SFX.
        /// </summary>
        private readonly AudioMixerGroup _sfx;

        /// <summary>
        /// Группа окружения: Master/Gameplay/Ambiance.
        /// </summary>
        private readonly AudioMixerGroup _ambiance;

        /// <summary>
        /// Берёт три группы; пустая группа — ошибка вызывающего: проигрыватель проверяет их до подъёма.
        /// </summary>
        public SoundBusGroups(AudioMixerGroup ui, AudioMixerGroup sfx, AudioMixerGroup ambiance)
        {
            _ui = ui != null ? ui : throw new ArgumentNullException(nameof(ui));
            _sfx = sfx != null ? sfx : throw new ArgumentNullException(nameof(sfx));
            _ambiance = ambiance != null ? ambiance : throw new ArgumentNullException(nameof(ambiance));
        }

        /// <summary>
        /// Группа шины.
        /// </summary>
        public AudioMixerGroup Of(SoundBus bus)
        {
            switch (bus)
            {
                case SoundBus.Ui:
                    return _ui;
                case SoundBus.Ambiance:
                    return _ambiance;
                default:
                    return _sfx;
            }
        }

        /// <summary>
        /// Дописывает незаданные группы под именем шины: без группы звук шины выйти некуда.
        /// </summary>
        public static void CollectProblems(
            AudioMixerGroup ui,
            AudioMixerGroup sfx,
            AudioMixerGroup ambiance,
            List<string> problems)
        {
            if (problems == null)
                throw new ArgumentNullException(nameof(problems));

            if (ui == null)
                problems.Add("группа микшера для звуков интерфейса (UI) не задана");

            if (sfx == null)
                problems.Add("группа микшера для звуков игры (SFX) не задана");

            if (ambiance == null)
                problems.Add("группа микшера для окружения (Ambiance) не задана");
        }
    }
}
