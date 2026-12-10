using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Лист таблицы нарратива: номер листа, папка его сцен и пометка для владельца. Помнит сцены и ключи
    /// прошлой удачной загрузки: по ним «Обновить лист» удаляет свои пропавшие сцены и сверяет повтор ключей
    /// с другими листами. Память пишет только удачная загрузка, в инспекторе она только для чтения.
    /// </summary>
    [Serializable]
    public sealed class NarrativeSheet
    {
        /// <summary>
        /// Номер листа: число после «gid=» в ссылке.
        /// </summary>
        [SerializeField, OnValueChanged(nameof(TakeSheetNumber))]
        [Tooltip("Номер листа — число после «gid=» в ссылке. Можно вставить ссылку на лист целиком: номер извлечётся.")]
        private string _sheetNumber;

        /// <summary>
        /// Папка сцен листа внутри папки сцен.
        /// </summary>
        [SerializeField, Tooltip("Папка сцен листа внутри папки сцен: латиница, цифры, _ и -. Смена папки переносит сцены " +
                                 "листа и меняет их пути — на них ссылаются игра и голоса озвучки.")]
        private string _folder;

        /// <summary>
        /// Пометка для владельца: ни на что не влияет.
        /// </summary>
        [SerializeField, Tooltip("Пометка для себя: ни на что не влияет.")]
        private string _note;

        /// <summary>
        /// Была ли у листа хоть одна удачная загрузка.
        /// </summary>
        [SerializeField, HideInInspector]
        private bool _loadedOnce;

        /// <summary>
        /// Сцены листа при прошлой удачной загрузке: «папка/имя».
        /// </summary>
        [SerializeField, ReadOnly, FoldoutGroup("Прошлая загрузка")]
        [Tooltip("Сцены листа при прошлой удачной загрузке. Пишет только загрузка.")]
        private List<string> _loadedScenes = new List<string>();

        /// <summary>
        /// Ключи листа при прошлой удачной загрузке.
        /// </summary>
        [SerializeField, ReadOnly, FoldoutGroup("Прошлая загрузка")]
        [Tooltip("Ключи листа при прошлой удачной загрузке. Пишет только загрузка.")]
        private List<string> _loadedKeys = new List<string>();

        /// <summary>
        /// Возвращает номер листа.
        /// </summary>
        public string SheetNumber => _sheetNumber;

        /// <summary>
        /// Возвращает папку сцен листа.
        /// </summary>
        public string Folder => _folder;

        /// <summary>
        /// Возвращает пометку листа.
        /// </summary>
        public string Note => _note;

        /// <summary>
        /// Возвращает, была ли у листа хоть одна удачная загрузка.
        /// </summary>
        public bool LoadedOnce => _loadedOnce;

        /// <summary>
        /// Возвращает сцены листа при прошлой удачной загрузке.
        /// </summary>
        public IReadOnlyList<string> LoadedScenes => _loadedScenes;

        /// <summary>
        /// Возвращает ключи листа при прошлой удачной загрузке.
        /// </summary>
        public IReadOnlyList<string> LoadedKeys => _loadedKeys;

        /// <summary>
        /// Подпись листа в сообщениях: его папка, а без папки — номер.
        /// </summary>
        internal string Label => string.IsNullOrWhiteSpace(_folder) ? $"лист №{_sheetNumber}" : $"лист '{_folder}'";

        /// <summary>
        /// Запоминает сцены и ключи удачной загрузки.
        /// </summary>
        internal void Remember(IEnumerable<string> scenes, IEnumerable<string> keys)
        {
            _loadedOnce = true;
            _loadedScenes = new List<string>(scenes);
            _loadedKeys = new List<string>(keys);
        }

        /// <summary>
        /// Оставляет от вставленной ссылки только номер листа.
        /// </summary>
        private void TakeSheetNumber()
        {
            _sheetNumber = SheetLink.SheetOf(_sheetNumber);
        }
    }
}
