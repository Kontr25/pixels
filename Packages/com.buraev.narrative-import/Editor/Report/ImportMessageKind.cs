namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Вид сообщения загрузки: что оно делает с загрузкой и под каким счётом попадает в итог.
    /// </summary>
    internal enum ImportMessageKind
    {
        /// <summary>
        /// Сломана таблица (или настройка, или скачивание): загрузка останавливается, ни один файл не меняется.
        /// </summary>
        BrokenTable,

        /// <summary>
        /// Не хватает эмоции у персонажа: сцена собирается с запасным обликом.
        /// </summary>
        MissingEmotion,

        /// <summary>
        /// Не хватает персонажа в Naninovel: реплика собирается без эмоции.
        /// </summary>
        MissingCharacter,

        /// <summary>
        /// Не хватает ключа у строки с содержимым: строка пропускается.
        /// </summary>
        MissingKey,

        /// <summary>
        /// Не хватает текста у строки с командами: строка пропускается, команды потеряны.
        /// </summary>
        MissingText,

        /// <summary>
        /// Предупреждение: загрузка продолжается.
        /// </summary>
        Warning
    }
}
