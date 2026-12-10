using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace StarterKit.Audio
{
    /// <summary>
    /// Перевод громкости из долей 0..1 в децибелы и применение к открытым параметрам микшера. Имена параметров
    /// Master, BGM, SFX и Voice — умолчания Naninovel: движок смотрит на тот же микшер и те же имена. Громкость
    /// «звуки» ложится сразу в три параметра — интерфейса, окружения и звуков игры. У общей шины Gameplay своего
    /// параметра нет.
    /// </summary>
    public static class MixerVolumes
    {
        /// <summary>
        /// Открытый параметр громкости группы Master.
        /// </summary>
        public const string MasterParameter = "Master Volume";

        /// <summary>
        /// Открытый параметр громкости группы UI — интерфейса.
        /// </summary>
        public const string UiParameter = "UI Volume";

        /// <summary>
        /// Открытый параметр громкости группы BGM — музыки.
        /// </summary>
        public const string MusicParameter = "BGM Volume";

        /// <summary>
        /// Открытый параметр громкости группы Ambiance — окружения.
        /// </summary>
        public const string AmbianceParameter = "Ambiance Volume";

        /// <summary>
        /// Открытый параметр громкости группы SFX — звуков игры.
        /// </summary>
        public const string SfxParameter = "SFX Volume";

        /// <summary>
        /// Открытый параметр громкости группы Voice — реплик Naninovel.
        /// </summary>
        public const string VoiceParameter = "Voice Volume";

        /// <summary>
        /// Пол громкости в децибелах: столько получает параметр при нуле.
        /// </summary>
        public const float SilenceDecibels = -80f;

        /// <summary>
        /// Множитель формулы перевода амплитуды в децибелы: 20·log10(v).
        /// </summary>
        private const float DecibelScale = 20f;

        /// <summary>
        /// Все открытые параметры, которые должны быть у микшера.
        /// </summary>
        private static readonly string[] Parameters =
        {
            MasterParameter, UiParameter, MusicParameter, AmbianceParameter, SfxParameter, VoiceParameter
        };

        /// <summary>
        /// Переводит громкость 0..1 в децибелы: единица — ноль, ноль и всё ниже пола — пол.
        /// </summary>
        public static float ToDecibels(float volume)
        {
            if (volume <= 0f)
                return SilenceDecibels;

            return Mathf.Max(SilenceDecibels, DecibelScale * Mathf.Log10(volume));
        }

        /// <summary>
        /// Ставит четыре громкости в шесть открытых параметров микшера: общая — в Master, музыка — в BGM,
        /// голоса — в Voice, звуки — сразу в UI, Ambiance и SFX.
        /// </summary>
        public static void Apply(AudioMixer mixer, float master, float music, float sounds, float voice)
        {
            if (mixer == null)
                throw new ArgumentNullException(nameof(mixer));

            var soundsDecibels = ToDecibels(sounds);
            mixer.SetFloat(MasterParameter, ToDecibels(master));
            mixer.SetFloat(MusicParameter, ToDecibels(music));
            mixer.SetFloat(VoiceParameter, ToDecibels(voice));
            mixer.SetFloat(UiParameter, soundsDecibels);
            mixer.SetFloat(AmbianceParameter, soundsDecibels);
            mixer.SetFloat(SfxParameter, soundsDecibels);
        }

        /// <summary>
        /// Дописывает открытые параметры, которых у микшера нет: без них громкость применить некуда.
        /// </summary>
        public static void CollectProblems(AudioMixer mixer, List<string> problems)
        {
            if (mixer == null)
                throw new ArgumentNullException(nameof(mixer));

            if (problems == null)
                throw new ArgumentNullException(nameof(problems));

            for (var index = 0; index < Parameters.Length; index++)
                if (!mixer.GetFloat(Parameters[index], out _))
                    problems.Add($"у микшера '{mixer.name}' нет открытого параметра '{Parameters[index]}'");
        }
    }
}
