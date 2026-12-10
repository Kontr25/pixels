using System;
using System.Collections.Generic;
using System.Text;
using StarterKit.Localization;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;

namespace StarterKit.Tools
{
    /// <summary>
    /// Рисует поле ключа локализации выпадающим списком ключей ассета локализации, разложенным по разделам
    /// ключа («MainMenu.Button.NewGame» — подменю MainMenu → Button), и предпросмотром текста на каждом языке.
    /// Ключ, которого в ассете нет, не стирается: он показан отдельным пунктом и подсвечен ошибкой.
    /// </summary>
    public sealed class LocalizationKeyDrawer : OdinAttributeDrawer<LocalizationKeyAttribute, string>
    {
        /// <summary>
        /// Подпись пункта «ничего не выбрано».
        /// </summary>
        private const string NoneLabel = "— не выбран —";

        /// <summary>
        /// Сколько знаков текста показывать в предпросмотре.
        /// </summary>
        private const int PreviewLength = 320;

        /// <summary>
        /// Рабочий список ключей. Живёт вместе с отрисовщиком, чтобы не выделять его на каждой перерисовке.
        /// </summary>
        private readonly List<string> _keys = new List<string>();

        /// <summary>
        /// Рабочий список подписей пунктов.
        /// </summary>
        private readonly List<string> _labels = new List<string>();

        /// <summary>
        /// Рисует выпадающий список, пишет выбранный ключ в поле и показывает перевод.
        /// </summary>
        protected override void DrawPropertyLayout(GUIContent label)
        {
            var asset = LocalizationAssetSource.Asset;

            if (asset == null)
            {
                CallNextDrawer(label);
                EditorGUILayout.HelpBox(LocalizationAssetSource.Problem, MessageType.Error);
                return;
            }

            var current = ValueEntry.SmartValue;
            FillKeys(asset);
            var currentIndex = _keys.IndexOf(current ?? string.Empty);
            var isMissing = !string.IsNullOrEmpty(current) && currentIndex < 0;
            FillLabels(current, isMissing);

            var selected = isMissing ? 1 : currentIndex + 1;
            var chosen = label == null
                ? EditorGUILayout.Popup(selected, _labels.ToArray())
                : EditorGUILayout.Popup(label.text, selected, _labels.ToArray());

            if (chosen != selected)
                ValueEntry.SmartValue = ToValue(current, isMissing, chosen);

            DrawPreview(asset, ValueEntry.SmartValue);
        }

        /// <summary>
        /// Собирает ключи ассета в порядке строк.
        /// </summary>
        private void FillKeys(GameLocalizationAsset asset)
        {
            _keys.Clear();
            var entries = asset.Entries;

            for (var index = 0; index < entries.Count; index++)
                if (entries[index] != null && !string.IsNullOrEmpty(entries[index].Key))
                    _keys.Add(entries[index].Key);
        }

        /// <summary>
        /// Заполняет подписи: «не выбран», отсутствующий ключ, если он есть, затем ключи с разделами-подменю.
        /// </summary>
        private void FillLabels(string current, bool isMissing)
        {
            _labels.Clear();
            _labels.Add(NoneLabel);

            if (isMissing)
                _labels.Add($"Нет в ассете: {current}");

            for (var index = 0; index < _keys.Count; index++)
                _labels.Add(_keys[index].Replace('.', '/'));
        }

        /// <summary>
        /// Переводит выбранный пункт в значение поля.
        /// </summary>
        private string ToValue(string current, bool isMissing, int chosen)
        {
            if (chosen <= 0)
                return string.Empty;

            var keyIndex = chosen - (isMissing ? 2 : 1);
            return keyIndex < 0 ? current : _keys[keyIndex];
        }

        /// <summary>
        /// Показывает под полем ключ и его тексты на всех языках ассета или ошибку, если ключа нет.
        /// </summary>
        private static void DrawPreview(GameLocalizationAsset asset, string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                EditorGUILayout.HelpBox(
                    "Ключ не выбран: текст не переводится — его пишет код или он отладочный.", MessageType.Info);
                return;
            }

            var entry = Find(asset, key);

            if (entry == null)
            {
                EditorGUILayout.HelpBox(
                    $"Ключа '{key}' нет в ассете локализации '{asset.name}'. Выберите из списка или заведите его в таблице игры.",
                    MessageType.Error);
                return;
            }

            EditorGUILayout.HelpBox(Preview(asset, entry), MessageType.Info);
        }

        /// <summary>
        /// Собирает предпросмотр: ключ и по строке на язык; нет перевода — так и сказано.
        /// </summary>
        private static string Preview(GameLocalizationAsset asset, LocalizationEntry entry)
        {
            var text = new StringBuilder(entry.Key);
            var languages = asset.Languages;

            for (var index = 0; index < languages.Count; index++)
            {
                if (languages[index] == null)
                    continue;

                var tag = languages[index].Tag;
                text.AppendLine().Append(tag).Append(": ");

                if (entry.TryGetText(tag, out var translation))
                    text.Append(Shorten(translation));
                else
                    text.Append("— нет перевода —");
            }

            return text.ToString();
        }

        /// <summary>
        /// Обрезает длинный текст для предпросмотра.
        /// </summary>
        private static string Shorten(string text)
        {
            return text.Length > PreviewLength ? text.Substring(0, PreviewLength) + "…" : text;
        }

        /// <summary>
        /// Ищет строку ассета по ключу.
        /// </summary>
        private static LocalizationEntry Find(GameLocalizationAsset asset, string key)
        {
            var entries = asset.Entries;

            for (var index = 0; index < entries.Count; index++)
                if (entries[index] != null && string.Equals(entries[index].Key, key, StringComparison.Ordinal))
                    return entries[index];

            return null;
        }
    }
}
