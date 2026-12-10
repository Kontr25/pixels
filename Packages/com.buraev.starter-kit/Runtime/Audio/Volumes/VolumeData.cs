using System;

namespace StarterKit.Audio
{
    /// <summary>
    /// Четыре громкости в долях 0..1, как они лежат в файле громкостей. Поля, которых в файле нет,
    /// остаются с тем, что было до чтения: так старый файл читается без версий и миграций.
    /// </summary>
    [Serializable]
    public sealed class VolumeData
    {
        /// <summary>
        /// Общая громкость.
        /// </summary>
        public float Master = 1f;

        /// <summary>
        /// Громкость музыки.
        /// </summary>
        public float Music = 1f;

        /// <summary>
        /// Громкость звуков: интерфейс, окружение и звуки игры. Имя поля в файле прежнее — «Sfx».
        /// </summary>
        public float Sfx = 1f;

        /// <summary>
        /// Громкость голосов — реплик Naninovel. В файле прежнего вида поля нет — остаётся умолчание.
        /// </summary>
        public float Voice = 1f;
    }
}
