using System;
using System.Collections.Generic;
using StarterKit.Localization;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;

namespace StarterKit.Tools
{
    /// <summary>
    /// Настройка таблицы игры: номер гугл-таблицы, её листы, ассет локализации, куда писать, и срок ожидания.
    /// Один ассет на проект, лежит в конфигах локализации, правится руками. Только для редактора: игра
    /// в интернет не ходит. Кнопка «Обновить» качает все листы и переписывает строки ассета целиком;
    /// кнопка «Обновить лист» у листа качает только его и меняет в ассете только его строки. Ошибка
    /// в листе или лист не скачался — ассет не меняется вовсе. Какие ключи пришли из какого листа, настройка
    /// помнит после каждой удачной загрузки.
    /// </summary>
    [CreateAssetMenu(
        menuName = "Starter Kit/Таблица игры",
        fileName = "LocalizationSheets")]
    public sealed class LocalizationSheetSettings : ScriptableObject
    {
        /// <summary>
        /// Номер таблицы: часть ссылки после «/spreadsheets/d/» и до следующей косой черты.
        /// </summary>
        [SerializeField, Tooltip("Номер таблицы — часть ссылки между «/spreadsheets/d/» и следующей косой чертой. " +
                                 "Таблице нужен доступ «всем, у кого есть ссылка — просмотр».")]
        private string _sheetId;

        /// <summary>
        /// Листы таблицы игры: все качаются при «Обновить», один — при «Обновить лист» у него.
        /// </summary>
        [SerializeField, Tooltip("Листы таблицы игры. «Обновить» качает их все, «Обновить лист» — только этот.")]
        [ListDrawerSettings(OnEndListElementGUI = nameof(DrawSheetButton))]
        private List<LocalizationSheet> _sheets = new List<LocalizationSheet>();

        /// <summary>
        /// Ассет локализации, куда пишутся строки.
        /// </summary>
        [SerializeField, Tooltip("Ассет локализации: из него берутся языки и в него пишутся строки.")]
        private GameLocalizationAsset _asset;

        /// <summary>
        /// Сколько секунд ждать ответа таблицы.
        /// </summary>
        [SerializeField, Min(1), Tooltip("Сколько секунд ждать ответа листа, прежде чем сдаться.")]
        private int _timeoutSeconds = 20;

        /// <summary>
        /// Ключи каждого листа при последней удачной загрузке. Пишет только загрузка таблицы.
        /// </summary>
        [SerializeField, HideInInspector]
        private List<LocalizationSheetKeys> _loadedKeys = new List<LocalizationSheetKeys>();

        /// <summary>
        /// Идёт ли загрузка прямо сейчас: пока идёт, ни одна кнопка не нажимается второй раз.
        /// </summary>
        [NonSerialized] private bool _loading;

        /// <summary>
        /// Возвращает номер таблицы.
        /// </summary>
        internal string SheetId => _sheetId;

        /// <summary>
        /// Возвращает листы таблицы игры.
        /// </summary>
        internal IReadOnlyList<LocalizationSheet> Sheets => _sheets;

        /// <summary>
        /// Возвращает ассет локализации.
        /// </summary>
        internal GameLocalizationAsset Asset => _asset;

        /// <summary>
        /// Возвращает срок ожидания ответа в секундах.
        /// </summary>
        internal int TimeoutSeconds => _timeoutSeconds;

        /// <summary>
        /// Возвращает ключи листа при последней удачной загрузке или пусто, если лист ещё ни разу не загружался.
        /// </summary>
        internal IReadOnlyList<string> LoadedKeysOf(string sheetNumber)
        {
            for (var index = 0; index < _loadedKeys.Count; index++)
                if (_loadedKeys[index] != null
                    && string.Equals(_loadedKeys[index].SheetNumber, sheetNumber, StringComparison.Ordinal))
                    return _loadedKeys[index].Keys;

            return null;
        }

        /// <summary>
        /// Запоминает ключи листа после удачной загрузки и сохраняет настройку.
        /// </summary>
        internal void RememberKeys(string sheetNumber, IEnumerable<string> keys)
        {
            for (var index = _loadedKeys.Count - 1; index >= 0; index--)
                if (_loadedKeys[index] == null
                    || string.Equals(_loadedKeys[index].SheetNumber, sheetNumber, StringComparison.Ordinal))
                    _loadedKeys.RemoveAt(index);

            _loadedKeys.Add(new LocalizationSheetKeys(sheetNumber, keys));
            EditorUtility.SetDirty(this);
            AssetDatabase.SaveAssetIfDirty(this);
        }

        /// <summary>
        /// Качает все листы, проверяет их и переписывает строки ассета локализации. Итог и все поломки — в консоли.
        /// </summary>
        [Button("Обновить"), DisableIf(nameof(_loading))]
        private async void Load()
        {
            if (_loading)
                return;

            _loading = true;

            try
            {
                await LocalizationImport.Run(this);
            }
            finally
            {
                _loading = false;
            }
        }

        /// <summary>
        /// Рисует под листом списка кнопку «Обновить лист».
        /// </summary>
        private void DrawSheetButton(int index)
        {
            using (new EditorGUI.DisabledScope(_loading))
            {
                if (GUILayout.Button("Обновить лист"))
                    LoadSheet(index);
            }
        }

        /// <summary>
        /// Качает один лист, проверяет его и меняет в ассете локализации только его строки. Итог и все поломки —
        /// в консоли.
        /// </summary>
        private async void LoadSheet(int index)
        {
            if (_loading)
                return;

            _loading = true;

            try
            {
                await LocalizationImport.RunSheet(this, index);
            }
            finally
            {
                _loading = false;
            }
        }
    }
}
