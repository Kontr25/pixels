using Naninovel;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Пути файлов загрузки: сцена — «папка сцен/папка листа/имя.nani», её путь в Naninovel — «папка листа/имя»,
    /// перевод — «папка переводов/тег/Text/Scripts/папка листа/имя.txt» (части «Text» и «Scripts» берутся
    /// у Naninovel). Все пути — с прямой косой чертой.
    /// </summary>
    internal static class NarrativePaths
    {
        /// <summary>
        /// Расширение файла сцены.
        /// </summary>
        internal const string SceneExtension = ".nani";

        /// <summary>
        /// Расширение файла перевода.
        /// </summary>
        internal const string TranslationExtension = ".txt";

        /// <summary>
        /// Приводит путь к прямым косым чертам без косой черты в конце.
        /// </summary>
        internal static string Normalize(string path)
        {
            return string.IsNullOrEmpty(path) ? string.Empty : path.Replace('\\', '/').TrimEnd('/');
        }

        /// <summary>
        /// Возвращает путь сцены в Naninovel: «папка листа/имя».
        /// </summary>
        internal static string Script(string folder, string name)
        {
            return $"{folder}/{name}";
        }

        /// <summary>
        /// Возвращает файл сцены.
        /// </summary>
        internal static string SceneFile(string scenesFolder, string script)
        {
            return $"{Normalize(scenesFolder)}/{script}{SceneExtension}";
        }

        /// <summary>
        /// Возвращает папку переводов сцен одного языка.
        /// </summary>
        internal static string TranslationRoot(string translationsFolder, string tag)
        {
            var text = Configuration.GetOrDefault<ManagedTextConfiguration>().Loader.PathPrefix;
            return $"{Normalize(translationsFolder)}/{tag}/{text}/{ManagedTextPaths.ScriptLocalizationPrefix}";
        }

        /// <summary>
        /// Возвращает файл перевода сцены на язык.
        /// </summary>
        internal static string TranslationFile(string translationsFolder, string tag, string script)
        {
            return $"{TranslationRoot(translationsFolder, tag)}/{script}{TranslationExtension}";
        }
    }
}
