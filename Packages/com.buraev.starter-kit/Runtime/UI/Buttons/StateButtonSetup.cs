#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using Vortex.Tools.UI.StateSwitcher;

namespace StarterKit.UI
{
    /// <summary>
    /// Автонастройка кнопки в редакторе. Switcher не указан — берёт уже заведённый ею дочерний объект со switcher'ом,
    /// а если его нет — создаёт новый с пустыми положениями по именам перечисления. Указан — дописывает недостающие
    /// положения в конец, существующие не трогает. Перечисление положений называет сама кнопка: у обычной и
    /// у выбираемой они разные.
    /// Не получилось — пишет ошибку с именем кнопки и убирает то, что успела создать.
    /// </summary>
    internal static class StateButtonSetup
    {
        /// <summary>
        /// Имя дочернего объекта со switcher'ом.
        /// </summary>
        private const string SwitcherObjectName = "States";

        /// <summary>
        /// Название шага отмены в редакторе.
        /// </summary>
        private const string UndoName = "Button setup";

        /// <summary>
        /// Имя списка положений в switcher'е пакета.
        /// </summary>
        private const string StatesField = "states";

        /// <summary>
        /// Имя названия положения в switcher'е пакета.
        /// </summary>
        private const string StateNameField = "name";

        /// <summary>
        /// Имя списка элементов положения в switcher'е пакета.
        /// </summary>
        private const string StateItemsField = "stateItems";

        /// <summary>
        /// Настраивает кнопку. Имя поля switcher'а и перечисление её положений передаёт сама кнопка.
        /// </summary>
        public static void Run(StateButtonBase button, string switcherField, Type stateEnum)
        {
            if (!button.gameObject.scene.IsValid())
            {
                ReportFailure(button, "компонент лежит в ассете префаба — откройте префаб и повторите «Настроить»");
                return;
            }

            var buttonObject = new SerializedObject(button);
            var switcherProperty = buttonObject.FindProperty(switcherField);
            var switcher = switcherProperty.objectReferenceValue as UIStateSwitcher;
            GameObject createdObject = null;

            try
            {
                if (switcher == null)
                {
                    switcher = FindExistingSwitcher(button);

                    if (switcher == null)
                    {
                        switcher = CreateSwitcher(button);
                        createdObject = switcher.gameObject;
                    }

                    switcherProperty.objectReferenceValue = switcher;
                    buttonObject.ApplyModifiedProperties();
                }

                AddMissingStates(switcher, stateEnum);
            }
            catch (Exception exception)
            {
                if (createdObject != null)
                {
                    switcherProperty.objectReferenceValue = null;
                    buttonObject.ApplyModifiedProperties();
                    UnityEngine.Object.DestroyImmediate(createdObject);
                }

                ReportFailure(button, exception.Message);
            }
        }

        /// <summary>
        /// Ищет switcher, который автонастройка уже заводила: на прямом дочернем объекте с её именем.
        /// Нужен, когда поле очищено, например командой «Reset», — чтобы не появился второй такой объект.
        /// Другие switcher'ы в детях кнопки не берутся: они могут отвечать за своё.
        /// </summary>
        private static UIStateSwitcher FindExistingSwitcher(StateButtonBase button)
        {
            foreach (Transform child in button.transform)
            {
                if (child.name != SwitcherObjectName)
                    continue;

                var switcher = child.GetComponent<UIStateSwitcher>();

                if (switcher != null)
                    return switcher;
            }

            return null;
        }

        /// <summary>
        /// Создаёт дочерний объект со switcher'ом. У объекта интерфейса он растянут на всю кнопку.
        /// </summary>
        private static UIStateSwitcher CreateSwitcher(StateButtonBase button)
        {
            var parent = button.transform;
            var child = parent is RectTransform
                ? new GameObject(SwitcherObjectName, typeof(RectTransform))
                : new GameObject(SwitcherObjectName);

            child.layer = button.gameObject.layer;
            child.transform.SetParent(parent, false);

            if (child.transform.parent != parent)
            {
                UnityEngine.Object.DestroyImmediate(child);
                throw new InvalidOperationException("дочерний объект не удалось поставить под кнопку");
            }

            if (child.transform is RectTransform rect)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }

            Undo.RegisterCreatedObjectUndo(child, UndoName);
            return child.AddComponent<UIStateSwitcher>();
        }

        /// <summary>
        /// Дописывает в конец switcher'а пустые положения, которых не хватает, с именами перечисления.
        /// </summary>
        private static void AddMissingStates(UIStateSwitcher switcher, Type stateEnum)
        {
            var names = Enum.GetNames(stateEnum);
            var switcherObject = new SerializedObject(switcher);
            var states = switcherObject.FindProperty(StatesField);

            if (states == null || !states.isArray)
                throw new InvalidOperationException($"у switcher'а '{switcher.name}' не найден список состояний '{StatesField}'");

            if (states.arraySize >= names.Length)
                return;

            for (var index = states.arraySize; index < names.Length; index++)
            {
                states.arraySize = index + 1;
                var state = states.GetArrayElementAtIndex(index);
                var stateName = state.FindPropertyRelative(StateNameField);
                var stateItems = state.FindPropertyRelative(StateItemsField);

                if (stateName == null || stateItems == null)
                    throw new InvalidOperationException($"у состояния switcher'а '{switcher.name}' не найдены поля имени и элементов");

                stateName.stringValue = names[index];
                stateItems.arraySize = 0;
            }

            switcherObject.ApplyModifiedProperties();
        }

        /// <summary>
        /// Пишет ошибку автонастройки с именем кнопки.
        /// </summary>
        private static void ReportFailure(StateButtonBase button, string reason)
        {
            Debug.LogError($"Кнопка '{button.name}': не удалось настроить switcher состояния — {reason}. Ничего не изменено.", button);
        }
    }
}
#endif
