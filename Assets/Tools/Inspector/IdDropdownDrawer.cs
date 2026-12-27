using System;
using System.Collections.Generic;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;

namespace Game.Tools.Inspector.Editor
{
    /// <summary>
    /// Рисует строковое поле идентификатора выпадающим списком из каталога в инспекторе Odin.
    /// Значение, которого нет в каталоге, сохраняется и показывается с красной подсказкой ошибки.
    /// </summary>
    public sealed class IdDropdownDrawer : OdinAttributeDrawer<IdDropdownAttribute, string>
    {
        /// <summary>
        /// Подпись пустого пункта списка.
        /// </summary>
        private const string NoneLabel = "— не выбран —";

        /// <summary>
        /// Рабочий список подписей пунктов выпадающего списка.
        /// </summary>
        private readonly List<string> _labels = new List<string>();

        /// <summary>
        /// Рисует выпадающий список, обновляет значение поля и показывает ошибки при их наличии.
        /// </summary>
        protected override void DrawPropertyLayout(GUIContent label)
        {
            var ids = IdOptions.Get(Attribute.Field);
            var current = ValueEntry.SmartValue;
            var currentIndex = FindIndex(ids, current);
            var isMissing = !string.IsNullOrEmpty(current) && currentIndex < 0;

            FillLabels(ids, current, isMissing);

            var selectedIndex = ToPopupIndex(currentIndex, isMissing);
            var chosenIndex = label == null
                ? EditorGUILayout.Popup(selectedIndex, _labels.ToArray())
                : EditorGUILayout.Popup(label.text, selectedIndex, _labels.ToArray());

            if (chosenIndex != selectedIndex)
                ValueEntry.SmartValue = ToValue(ids, current, isMissing, chosenIndex);

            DrawProblem(ids, current, isMissing);
        }

        /// <summary>
        /// Ищет индекс идентификатора в списке допустимых значений.
        /// </summary>
        private static int FindIndex(IReadOnlyList<string> ids, string id)
        {
            if (string.IsNullOrEmpty(id))
                return -1;

            for (var index = 0; index < ids.Count; index++)
                if (string.Equals(ids[index], id, StringComparison.Ordinal))
                    return index;

            return -1;
        }

        /// <summary>
        /// Заполняет подписи выпадающего списка: пустой пункт, отсутствующее значение и ключи каталога.
        /// </summary>
        private void FillLabels(IReadOnlyList<string> ids, string current, bool isMissing)
        {
            _labels.Clear();
            _labels.Add(NoneLabel);

            if (isMissing)
                _labels.Add($"Нет в списке: {current}");

            for (var index = 0; index < ids.Count; index++)
                _labels.Add(ids[index]);
        }

        /// <summary>
        /// Переводит индекс значения в индекс строки выпадающего списка.
        /// </summary>
        private static int ToPopupIndex(int idIndex, bool isMissing)
        {
            if (isMissing)
                return 1;

            return idIndex < 0 ? 0 : idIndex + 1;
        }

        /// <summary>
        /// Переводит выбранную строку выпадающего списка обратно в значение поля.
        /// </summary>
        private static string ToValue(IReadOnlyList<string> ids, string current, bool isMissing, int popupIndex)
        {
            if (popupIndex <= 0)
                return string.Empty;

            var idIndex = popupIndex - (isMissing ? 2 : 1);
            return idIndex < 0 ? current : ids[idIndex];
        }

        /// <summary>
        /// Рисует сообщение об ошибке под полем при проблемах каталога, привязки или значения.
        /// </summary>
        private void DrawProblem(IReadOnlyList<string> ids, string current, bool isMissing)
        {
            var catalogProblem = IdCatalogSource.Problem;

            if (!string.IsNullOrEmpty(catalogProblem))
            {
                EditorGUILayout.HelpBox(catalogProblem, MessageType.Error);
                return;
            }

            if (IdOptions.CategoriesOf(Attribute.Field).Count == 0)
            {
                EditorGUILayout.HelpBox(
                    $"Полю '{Attribute.Field}' не задана ни одна категория каталога — выбирать не из чего.",
                    MessageType.Error);
                return;
            }

            if (isMissing)
                EditorGUILayout.HelpBox(MissingMessage(current), MessageType.Error);
            else if (ids.Count == 0)
                EditorGUILayout.HelpBox(
                    $"В категориях поля '{Attribute.Field}' нет ни одного идентификатора.",
                    MessageType.Error);
        }

        /// <summary>
        /// Формирует текст ошибки для идентификатора, отсутствующего в каталоге.
        /// </summary>
        private string MissingMessage(string current)
        {
            var categories = IdOptions.CategoriesOf(Attribute.Field);
            var names = new string[categories.Count];

            for (var index = 0; index < categories.Count; index++)
                names[index] = categories[index];

            return $"Идентификатора '{current}' нет в каталоге. Ждали его в категориях: {string.Join(", ", names)}. "
                   + "Выберите из списка или заведите этот идентификатор в каталоге.";
        }
    }
}
