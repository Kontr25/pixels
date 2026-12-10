namespace StarterKit.Audio
{
    /// <summary>
    /// Какую громкость крутит ползунок: общую, музыки, звуков или голосов. Числа сериализуются на ползунках:
    /// существующие не перенумеровываются, новые — в конец.
    /// </summary>
    public enum VolumeKind
    {
        /// <summary>
        /// Общая громкость.
        /// </summary>
        Master = 0,

        /// <summary>
        /// Громкость музыки.
        /// </summary>
        Music = 1,

        /// <summary>
        /// Громкость звуков: интерфейс, окружение и звуки игры разом.
        /// </summary>
        Sounds = 2,

        /// <summary>
        /// Громкость голосов — реплик Naninovel.
        /// </summary>
        Voice = 3
    }
}
