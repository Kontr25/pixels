using System.Collections.Generic;
using Naninovel;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Ключи персонажей из настройки персонажей Naninovel: пункты выпадающих списков настройки таблицы.
    /// Персонаж заводится один раз — в Naninovel, а настройка таблицы только выбирает из них.
    /// </summary>
    internal static class NaninovelCharacterIds
    {
        /// <summary>
        /// Возвращает ключи всех персонажей Naninovel в порядке их настройки.
        /// </summary>
        internal static List<string> Collect()
        {
            var ids = new List<string>();
            ProjectConfigurationProvider.LoadOrDefault<CharactersConfiguration>().Metadata.CollectIds(ids);
            return ids;
        }
    }
}
