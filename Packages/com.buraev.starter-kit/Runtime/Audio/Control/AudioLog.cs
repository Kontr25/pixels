using UnityEngine;

namespace StarterKit.Audio
{
    /// <summary>
    /// Записи узла звука в консоль. Общий префикс отделяет их от остальных сообщений.
    /// Записей «всё хорошо» и записей на каждый звук нет.
    /// </summary>
    internal static class AudioLog
    {
        /// <summary>
        /// Префикс всех записей узла звука.
        /// </summary>
        private const string Prefix = "[Audio] ";

        /// <summary>
        /// Записывает то, с чем звук справился сам: исчерпанный пул, вызов до подъёма, непрочитанный файл громкостей.
        /// </summary>
        public static void Warning(string message)
        {
            Debug.LogWarning(Prefix + message);
        }

        /// <summary>
        /// Записывает поломку контента или настройки: ключа нет в каталоге, второй проигрыватель, каталог с повтором.
        /// </summary>
        public static void Error(string message)
        {
            Debug.LogError(Prefix + message);
        }
    }
}
