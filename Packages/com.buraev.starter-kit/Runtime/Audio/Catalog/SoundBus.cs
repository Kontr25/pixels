namespace StarterKit.Audio
{
    /// <summary>
    /// Шина звука: в какую группу микшера выходит строка каталога звуков. Числа сериализуются в строках
    /// каталога: существующие не перенумеровываются, новые — в конец.
    /// </summary>
    public enum SoundBus
    {
        /// <summary>
        /// Интерфейс: клики и наведение на кнопки. Группа Master/UI.
        /// </summary>
        Ui = 0,

        /// <summary>
        /// Звуки игры: шаги, двери, предметы. Группа Master/Gameplay/SFX.
        /// </summary>
        Sfx = 1,

        /// <summary>
        /// Одиночные звуки окружения. Группа Master/Gameplay/Ambiance.
        /// </summary>
        Ambiance = 2
    }
}
