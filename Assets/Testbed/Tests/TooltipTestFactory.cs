using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace StarterKit.Tooltips.Tests
{
    /// <summary>
    /// Фабрика временных конфигов, каталогов и окон в памяти для EditMode-тестов системы подсказок.
    /// </summary>
    internal static class TooltipTestFactory
    {
        /// <summary>
        /// Созданные в памяти объекты Unity, которые нужно уничтожить после теста.
        /// </summary>
        private static readonly List<Object> Created = new List<Object>();

        /// <summary>
        /// Создаёт тестовое окно подсказки (пустой GameObject со StandardTooltipView).
        /// </summary>
        internal static StandardTooltipView CreateStubView(string name = "StubTooltipView")
        {
            var gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            var view = gameObject.AddComponent<StandardTooltipView>();
            Created.Add(gameObject);
            return view;
        }

        /// <summary>
        /// Создаёт конфиг подсказок с перечисленными каталогами.
        /// </summary>
        internal static TooltipConfig CreateConfig(string name, params TooltipCatalog[] catalogs)
        {
            var config = ScriptableObject.CreateInstance<TooltipConfig>();
            config.name = name;
            Created.Add(config);

            var serialized = new SerializedObject(config);
            var property = serialized.FindProperty("_catalogs");
            property.arraySize = catalogs.Length;

            for (var index = 0; index < catalogs.Length; index++)
                property.GetArrayElementAtIndex(index).objectReferenceValue = catalogs[index];

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return config;
        }

        /// <summary>
        /// Создаёт стандартный каталог с префабом и набором записей.
        /// </summary>
        internal static StandardTooltipCatalog CreateStandardCatalog(
            string name,
            StandardTooltipView prefab,
            params StandardEntrySpec[] specs)
        {
            var catalog = ScriptableObject.CreateInstance<StandardTooltipCatalog>();
            catalog.name = name;
            Created.Add(catalog);

            var serialized = new SerializedObject(catalog);
            serialized.FindProperty("_windowPrefab").objectReferenceValue = prefab;

            var entries = serialized.FindProperty("_entries");
            entries.arraySize = specs.Length;

            for (var index = 0; index < specs.Length; index++)
            {
                var element = entries.GetArrayElementAtIndex(index);
                element.FindPropertyRelative("_id").stringValue = specs[index].Id;
                element.FindPropertyRelative("_titleKey").stringValue = specs[index].TitleKey;
                element.FindPropertyRelative("_titleFallback").stringValue = specs[index].TitleFallback;
                element.FindPropertyRelative("_textKey").stringValue = specs[index].TextKey;
                element.FindPropertyRelative("_textFallback").stringValue = specs[index].TextFallback;
                element.FindPropertyRelative("_icon").objectReferenceValue = specs[index].Icon;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return catalog;
        }

        /// <summary>
        /// Уничтожает все временные объекты, созданные за тест.
        /// </summary>
        internal static void Clear()
        {
            for (var index = Created.Count - 1; index >= 0; index--)
                if (Created[index] != null)
                    Object.DestroyImmediate(Created[index]);

            Created.Clear();
        }
    }

    /// <summary>
    /// Набор полей для сборки временной стандартной записи подсказки в тестах.
    /// </summary>
    internal readonly struct StandardEntrySpec
    {
        /// <summary>
        /// Создаёт описание тестовой записи.
        /// </summary>
        internal StandardEntrySpec(
            string id,
            string textFallback,
            string titleFallback = "",
            string textKey = "",
            string titleKey = "",
            Sprite icon = null)
        {
            Id = id;
            TextFallback = textFallback;
            TitleFallback = titleFallback;
            TextKey = textKey;
            TitleKey = titleKey;
            Icon = icon;
        }

        /// <summary>
        /// Идентификатор подсказки.
        /// </summary>
        internal string Id { get; }

        /// <summary>
        /// Ключ заголовка.
        /// </summary>
        internal string TitleKey { get; }

        /// <summary>
        /// Запасной текст заголовка.
        /// </summary>
        internal string TitleFallback { get; }

        /// <summary>
        /// Ключ основного текста.
        /// </summary>
        internal string TextKey { get; }

        /// <summary>
        /// Запасной основной текст.
        /// </summary>
        internal string TextFallback { get; }

        /// <summary>
        /// Иконка подсказки.
        /// </summary>
        internal Sprite Icon { get; }
    }
}
