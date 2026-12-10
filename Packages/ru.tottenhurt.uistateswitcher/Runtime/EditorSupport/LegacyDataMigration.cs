#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Vortex.Tools.UI.StateSwitcher;
using Vortex.Tools.UI.StateSwitcher.Items;

namespace Vortex.Tools.EditorSupport
{
    /// <summary>
    /// Разовая утилита переезда со старой реализации UI State Switcher
    /// (namespace <c>UI.StateSwitcher</c>, сборка <c>ui</c>).
    ///
    /// Сами данные подхватываются автоматически: имена полей закрыты
    /// <see cref="UnityEngine.Serialization.FormerlySerializedAsAttribute"/>, типы
    /// <c>[SerializeReference]</c>-элементов — <c>[MovedFrom]</c>. Руками остаётся один
    /// случай: старый одиночный <c>ColorSwitch</c> хранил цель в поле <c>_object</c>,
    /// новый <c>ColorsSwitch</c> — в массиве <c>_objects</c>. Перенос делает
    /// <see cref="ColorsSwitch.MigrateLegacyTarget"/>: он срабатывает и сам, при первом
    /// применении состояния, но тогда изменение не попадает в ассет.
    ///
    /// Эта утилита прогоняет перенос по всем префабам и открытым сценам и сохраняет
    /// результат, чтобы легаси-поле ушло из YAML насовсем. Запускать один раз после
    /// установки пакета; повторный запуск безопасен и ничего не меняет.
    /// </summary>
    public static class LegacyDataMigration
    {
        private const string MenuPath = "Tools/Vortex Tools/Migrate legacy StateSwitcher data";

        [MenuItem(MenuPath)]
        private static void Run()
        {
            var migratedPrefabs = MigratePrefabs();
            var migratedScenes = MigrateOpenScenes();

            if (migratedPrefabs == 0 && migratedScenes == 0)
            {
                Debug.Log("[StateSwitcher] Легаси-данных не найдено — переносить нечего.");
                return;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[StateSwitcher] Перенесено легаси-данных: префабов — {migratedPrefabs}, " +
                      $"объектов на открытых сценах — {migratedScenes}.");
        }

        private static int MigratePrefabs()
        {
            var migrated = 0;
            var guids = AssetDatabase.FindAssets("t:Prefab");

            for (var i = 0; i < guids.Length; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);

                if (EditorUtility.DisplayCancelableProgressBar(
                        "Migrate legacy StateSwitcher data", path, (float)i / guids.Length))
                    break;

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;

                if (!MigrateHierarchy(prefab)) continue;

                EditorUtility.SetDirty(prefab);
                migrated++;
            }

            EditorUtility.ClearProgressBar();
            return migrated;
        }

        private static int MigrateOpenScenes()
        {
            var migrated = 0;

            for (var i = 0; i < EditorSceneManager.sceneCount; i++)
            {
                var scene = EditorSceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;

                var dirty = false;
                foreach (var root in scene.GetRootGameObjects())
                    if (MigrateHierarchy(root))
                    {
                        dirty = true;
                        migrated++;
                    }

                if (dirty)
                    EditorSceneManager.MarkSceneDirty(scene);
            }

            return migrated;
        }

        /// <summary>
        /// Прогоняет перенос по всем свитчерам в иерархии объекта (включая выключенные).
        /// </summary>
        private static bool MigrateHierarchy(GameObject root)
        {
            var changed = false;
            var switchers = root.GetComponentsInChildren<UIStateSwitcher>(true);

            foreach (var switcher in switchers)
                changed |= Migrate(switcher);

            return changed;
        }

        /// <summary>
        /// Перенос легаси-полей одного свитчера. Публичный — чтобы можно было дёрнуть
        /// из своего скрипта, если префабы лежат за пределами обхода утилиты.
        /// </summary>
        public static bool Migrate(UIStateSwitcher switcher)
        {
            if (switcher == null || switcher.States == null) return false;

            var changed = false;

            foreach (var state in switcher.States)
            {
                var items = state?.StateItems;
                if (items == null) continue;

                foreach (var item in items)
                    if (item is ColorsSwitch colors)
                        changed |= colors.MigrateLegacyTarget();
            }

            if (changed)
                EditorUtility.SetDirty(switcher);

            return changed;
        }

        /// <summary>
        /// Тот же перенос для набора объектов — например, для выделения в проекте.
        /// </summary>
        [MenuItem("Tools/Vortex Tools/Migrate legacy StateSwitcher data (selection)")]
        private static void RunOnSelection()
        {
            var roots = new List<GameObject>();
            foreach (var obj in Selection.gameObjects)
                roots.Add(obj);

            var migrated = 0;
            foreach (var root in roots)
                if (MigrateHierarchy(root))
                    migrated++;

            Debug.Log($"[StateSwitcher] Перенесено объектов в выделении: {migrated}.");
        }
    }
}
#endif
