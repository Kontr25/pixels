using UnityEngine;

namespace StarterKit.Localization
{
    /// <summary>
    /// Выбор языка при запуске: язык из файла, если он есть в списке; иначе — правило первого запуска:
    /// язык системы, если он есть в списке, иначе язык первого запуска из ассета.
    /// </summary>
    internal static class StartLanguage
    {
        /// <summary>
        /// Возвращает тег языка для запуска. Файла нет, он не читается или в нём язык не из списка —
        /// предупреждение с причиной и правило первого запуска.
        /// </summary>
        public static string Choose(GameLocalizationAsset asset, string filePath, SystemLanguage systemLanguage)
        {
            if (LanguageFile.TryRead(filePath, out var saved, out var problem))
            {
                if (asset.FindLanguage(saved) != null)
                    return saved;

                problem = $"языка '{saved}' нет в списке";
            }

            var chosen = BySystem(asset, systemLanguage);
            Debug.LogWarning(
                $"{TextDictionary.Prefix}файл языка '{filePath}' не прочитан ({problem}): язык по системе — '{chosen}'.");
            return chosen;
        }

        /// <summary>
        /// Возвращает тег первого языка списка с этим языком системы или тег языка первого запуска, если такого нет.
        /// </summary>
        private static string BySystem(GameLocalizationAsset asset, SystemLanguage systemLanguage)
        {
            var languages = asset.Languages;

            for (var index = 0; index < languages.Count; index++)
                if (languages[index] != null && languages[index].SystemLanguage == systemLanguage)
                    return languages[index].Tag;

            return asset.FirstLaunchLanguage;
        }
    }
}
