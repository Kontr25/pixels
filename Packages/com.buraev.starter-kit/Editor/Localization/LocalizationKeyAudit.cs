using System;
using System.Collections.Generic;
using System.Text;
using StarterKit.Localization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StarterKit.Tools
{
    /// <summary>
    /// Проверка ключей в префабах и сценах проекта: называет каждый компонент на тексте с ключом, которого нет
    /// в ассете локализации, — путь ассета, путь объекта, ключ. Пустой ключ — текст не переводится, это не поломка:
    /// компонент стоит на примитиве текста и есть на каждом тексте игры. Незагруженные сцены
    /// открывает рядом с открытыми только на чтение и закрывает без сохранения, оставляя иерархию как была;
    /// загруженные читает как есть.
    /// </summary>
    internal static class LocalizationKeyAudit
    {
        /// <summary>
        /// Префикс сообщений проверки.
        /// </summary>
        private const string Prefix = "[Ключи локализации] ";

        /// <summary>
        /// Папка, в которой ищутся префабы и сцены.
        /// </summary>
        private const string Root = "Assets";

        /// <summary>
        /// Проходит все префабы и сцены проекта и пишет в консоль каждую поломку и итог.
        /// В Play Mode не работает: сцены там не открыть.
        /// </summary>
        internal static void Run(GameLocalizationAsset asset)
        {
            if (asset == null)
                throw new ArgumentNullException(nameof(asset));

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError(Prefix + "проверка работает только вне Play Mode.", asset);
                return;
            }

            var keys = KeysOf(asset);
            var problems = new List<string>();
            var checkedLabels = CheckPrefabs(keys, problems) + CheckScenes(keys, problems);

            for (var index = 0; index < problems.Count; index++)
                Debug.LogError(Prefix + problems[index], asset);

            Debug.Log(
                $"{Prefix}проверено компонентов на тексте с ключом: {checkedLabels}, поломок: {problems.Count}.", asset);
        }

        /// <summary>
        /// Собирает ключи ассета.
        /// </summary>
        private static HashSet<string> KeysOf(GameLocalizationAsset asset)
        {
            var keys = new HashSet<string>(StringComparer.Ordinal);
            var entries = asset.Entries;

            for (var index = 0; index < entries.Count; index++)
                if (entries[index] != null && !string.IsNullOrEmpty(entries[index].Key))
                    keys.Add(entries[index].Key);

            return keys;
        }

        /// <summary>
        /// Проверяет компоненты во всех префабах. Возвращает, сколько компонентов проверено.
        /// </summary>
        private static int CheckPrefabs(HashSet<string> keys, List<string> problems)
        {
            var guids = AssetDatabase.FindAssets("t:Prefab", new[] { Root });
            var count = 0;

            for (var index = 0; index < guids.Length; index++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[index]);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

                if (prefab != null)
                    count += Check(prefab, path, keys, problems);
            }

            return count;
        }

        /// <summary>
        /// Проверяет компоненты во всех сценах: открытые — как есть, закрытые — открывая рядом на время.
        /// Возвращает, сколько компонентов проверено.
        /// </summary>
        private static int CheckScenes(HashSet<string> keys, List<string> problems)
        {
            var guids = AssetDatabase.FindAssets("t:Scene", new[] { Root });
            var count = 0;

            for (var index = 0; index < guids.Length; index++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[index]);
                var scene = SceneManager.GetSceneByPath(path);
                var inHierarchy = scene.IsValid();
                var opened = !scene.isLoaded;

                if (opened)
                    scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

                try
                {
                    var roots = scene.GetRootGameObjects();

                    for (var root = 0; root < roots.Length; root++)
                        count += Check(roots[root], path, keys, problems);
                }
                finally
                {
                    if (opened)
                        EditorSceneManager.CloseScene(scene, !inHierarchy);
                }
            }

            return count;
        }

        /// <summary>
        /// Проверяет компоненты на тексте с ключом под объектом. Без ключа текст не переводится — это не поломка.
        /// Возвращает, сколько компонентов с ключом проверено.
        /// </summary>
        private static int Check(GameObject root, string assetPath, HashSet<string> keys, List<string> problems)
        {
            var labels = root.GetComponentsInChildren<LocalizedLabel>(true);
            var count = 0;

            for (var index = 0; index < labels.Length; index++)
            {
                var key = labels[index].Key;

                if (string.IsNullOrEmpty(key))
                    continue;

                count++;

                if (!keys.Contains(key))
                    problems.Add($"{assetPath}, объект '{PathOf(labels[index].transform)}': ключа '{key}' нет в ассете");
            }

            return count;
        }

        /// <summary>
        /// Возвращает путь объекта от корня: имена через косую черту.
        /// </summary>
        private static string PathOf(Transform target)
        {
            var path = new StringBuilder(target.name);

            for (var parent = target.parent; parent != null; parent = parent.parent)
                path.Insert(0, '/').Insert(0, parent.name);

            return path.ToString();
        }
    }
}
