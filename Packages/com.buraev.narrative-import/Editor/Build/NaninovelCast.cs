using System;
using System.Collections.Generic;
using Naninovel;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Персонажи Naninovel и их эмоции (облики) на момент загрузки. Эмоции — ресурсы персонажа вида
    /// «персонаж/эмоция» в реестре ресурсов Naninovel. Персонаж, у которого один ресурс без эмоции
    /// (облики внутри одного префаба), эмоции не перечисляет: любая его эмоция считается найденной.
    /// </summary>
    internal sealed class NaninovelCast
    {
        /// <summary>
        /// Эмоции по персонажу; пусто — эмоции не перечислены, любая считается найденной.
        /// </summary>
        private readonly Dictionary<string, HashSet<string>> _emotions;

        /// <summary>
        /// Складывает состав: персонаж → его эмоции, а пусто вместо списка — эмоции не перечислены.
        /// </summary>
        internal NaninovelCast(IReadOnlyDictionary<string, IReadOnlyCollection<string>> emotions)
        {
            _emotions = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

            foreach (var pair in emotions)
                _emotions[pair.Key] = pair.Value == null ? null : new HashSet<string>(pair.Value, StringComparer.Ordinal);
        }

        /// <summary>
        /// Читает персонажей из настройки персонажей Naninovel и их эмоции из реестра ресурсов.
        /// </summary>
        internal static NaninovelCast FromProject()
        {
            var characters = ProjectConfigurationProvider.LoadOrDefault<CharactersConfiguration>();
            var emotions = new Dictionary<string, IReadOnlyCollection<string>>(StringComparer.Ordinal);
            var ids = new List<string>();
            characters.Metadata.CollectIds(ids);

            for (var index = 0; index < ids.Count; index++)
            {
                var metadata = characters.Metadata.GetMetadata(ids[index]);

                if (metadata != null)
                    emotions[ids[index]] = EmotionsOf(ids[index], metadata.GetResourceGroup());
            }

            return new NaninovelCast(emotions);
        }

        /// <summary>
        /// Есть ли такой персонаж в Naninovel.
        /// </summary>
        internal bool Has(string character)
        {
            return !string.IsNullOrEmpty(character) && _emotions.ContainsKey(character);
        }

        /// <summary>
        /// Есть ли у персонажа такая эмоция. Персонажа нет — ложь; эмоции не перечислены — истина.
        /// </summary>
        internal bool HasEmotion(string character, string emotion)
        {
            if (string.IsNullOrEmpty(character) || !_emotions.TryGetValue(character, out var emotions))
                return false;

            return emotions == null || !string.IsNullOrEmpty(emotion) && emotions.Contains(emotion);
        }

        /// <summary>
        /// Собирает эмоции персонажа из ресурсов его группы. Ресурс без эмоции — облики внутри одного ресурса:
        /// эмоции не перечислены.
        /// </summary>
        private static IReadOnlyCollection<string> EmotionsOf(string id, string group)
        {
            var assets = new List<Asset>();
            Naninovel.Assets.Collect(assets, asset => string.Equals(asset.Group, group, StringComparison.Ordinal));
            var emotions = new List<string>();
            var prefix = id + "/";

            for (var index = 0; index < assets.Count; index++)
            {
                var path = assets[index].Path;

                if (string.Equals(path, id, StringComparison.Ordinal))
                    return null;

                if (path != null && path.StartsWith(prefix, StringComparison.Ordinal))
                    emotions.Add(path.Substring(prefix.Length));
            }

            return emotions;
        }
    }
}
