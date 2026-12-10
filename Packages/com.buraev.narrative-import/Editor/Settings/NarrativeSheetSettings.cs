using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Настройка таблицы нарратива: документ, листы и папки их сцен, языки, правила формата, подставные
    /// персонажи и те, кто говорит курсивом. Всё, что пакет знает о конкретной игре, приходит отсюда. Один ассет на проект, правится руками,
    /// кроме памяти загрузки в листах. Кнопка «Обновить всё» собирает сцены и переводы из всех листов,
    /// «Обновить лист» у листа — из него одного. Сломанная таблица — ни один файл не меняется.
    /// </summary>
    [CreateAssetMenu(menuName = "Narrative Import/Таблица нарратива", fileName = "NarrativeSheets")]
    public sealed class NarrativeSheetSettings : ScriptableObject
    {
        /// <summary>
        /// Номер документа: часть ссылки после «/spreadsheets/d/» и до следующей косой черты.
        /// </summary>
        [SerializeField, OnValueChanged(nameof(TakeDocumentId))]
        [Tooltip("Номер документа — часть ссылки между «/spreadsheets/d/» и следующей косой чертой. Можно вставить ссылку " +
                 "целиком: номер извлечётся. Таблице нужен доступ «всем, у кого есть ссылка — просмотр».")]
        private string _documentId;

        /// <summary>
        /// Листы таблицы: что качать и в какую папку класть сцены.
        /// </summary>
        [SerializeField, Tooltip("Листы таблицы: «Обновить всё» качает их все, «Обновить лист» — только этот.")]
        [ListDrawerSettings(OnEndListElementGUI = nameof(DrawSheetButton))]
        private List<NarrativeSheet> _sheets = new List<NarrativeSheet>();

        /// <summary>
        /// Языки таблицы: какие столбцы текста читать.
        /// </summary>
        [SerializeField, Tooltip("Языки таблицы. Читаются только их столбцы; исходный язык ровно один.")]
        private List<NarrativeLanguage> _languages = new List<NarrativeLanguage>();

        /// <summary>
        /// Папка сцен: корень папок листов; совпадает с корнем сцен Naninovel.
        /// </summary>
        [SerializeField, Tooltip("Папка сцен: корень папок листов. Должна совпадать с корнем сцен Naninovel. " +
                                 "Руками сцены сюда не кладутся: «Обновить всё» удаляет всё, чего нет в таблице.")]
        private string _scenesFolder = "Assets/Scenario";

        /// <summary>
        /// Папка переводов: в ней Naninovel ищет переводы по языкам.
        /// </summary>
        [SerializeField, Tooltip("Папка переводов: в ней Naninovel ищет переводы по языкам (…/Resources/Naninovel/Localization).")]
        private string _translationsFolder = "Assets/Resources/Naninovel/Localization";

        /// <summary>
        /// Заголовки обязательных столбцов.
        /// </summary>
        [SerializeField, Tooltip("Заголовки обязательных столбцов листа.")]
        private NarrativeColumns _columns = new NarrativeColumns();

        /// <summary>
        /// Значение столбца того, кто говорит, у строки-команды.
        /// </summary>
        [SerializeField, Tooltip("Кто говорит у строки-команды: такая строка — команда с <<text>><<key>>.")]
        private string _commandPerson = "Command";

        /// <summary>
        /// Значение столбца того, кто говорит, у реплики без картинки и без автора.
        /// </summary>
        [SerializeField, Tooltip("Кто говорит у реплики без картинки: она пишется без автора и без эмоции.")]
        private string _narrator = "Narrator";

        /// <summary>
        /// Подставные персонажи.
        /// </summary>
        [SerializeField, Tooltip("Подставные персонажи: в сцене их имя заменяется переменной, значение кладёт игра.")]
        private List<NarrativeStandIn> _standIns = new List<NarrativeStandIn>();

        /// <summary>
        /// Кто говорит курсивом: значения столбца «кто говорит», чьи реплики оборачиваются в курсив.
        /// </summary>
        [SerializeField, ValueDropdown(nameof(SpeakerOptions), IsUniqueList = true)]
        [Tooltip("Кто говорит курсивом: персонаж Naninovel, подставной или рассказчик. Реплики этих " +
                 "персонажей оборачиваются в <i>…</i> в исходном языке и во всех переводах.")]
        private List<string> _italicPersons = new List<string>();

        /// <summary>
        /// Запасная эмоция: подставляется, если нужной у персонажа нет.
        /// </summary>
        [SerializeField, Tooltip("Запасная эмоция: подставляется, если нужной эмоции у персонажа нет. Пусто — запасной нет. " +
                                             "Как и все эмоции, пишется в сцену маленькими буквами.")]
        private string _fallbackEmotion = "Idle";

        /// <summary>
        /// Сколько секунд ждать ответа листа.
        /// </summary>
        [SerializeField, Min(1), Tooltip("Сколько секунд ждать ответа одного листа, прежде чем сдаться.")]
        private int _timeoutSeconds = 20;

        /// <summary>
        /// Идёт ли загрузка прямо сейчас: пока идёт, ни одна кнопка не нажимается второй раз.
        /// </summary>
        [NonSerialized] private bool _loading;

        /// <summary>
        /// Возвращает номер документа.
        /// </summary>
        public string DocumentId => _documentId;

        /// <summary>
        /// Возвращает листы таблицы.
        /// </summary>
        public IReadOnlyList<NarrativeSheet> Sheets => _sheets;

        /// <summary>
        /// Возвращает языки таблицы.
        /// </summary>
        public IReadOnlyList<NarrativeLanguage> Languages => _languages;

        /// <summary>
        /// Возвращает папку сцен.
        /// </summary>
        public string ScenesFolder => _scenesFolder;

        /// <summary>
        /// Возвращает папку переводов.
        /// </summary>
        public string TranslationsFolder => _translationsFolder;

        /// <summary>
        /// Возвращает заголовки столбцов.
        /// </summary>
        public NarrativeColumns Columns => _columns;

        /// <summary>
        /// Возвращает значение «кто говорит» у строки-команды.
        /// </summary>
        public string CommandPerson => _commandPerson;

        /// <summary>
        /// Возвращает значение «кто говорит» у реплики без картинки.
        /// </summary>
        public string Narrator => _narrator;

        /// <summary>
        /// Возвращает подставных персонажей.
        /// </summary>
        public IReadOnlyList<NarrativeStandIn> StandIns => _standIns;

        /// <summary>
        /// Возвращает тех, кто говорит курсивом.
        /// </summary>
        public IReadOnlyList<string> ItalicPersons => _italicPersons;

        /// <summary>
        /// Возвращает запасную эмоцию.
        /// </summary>
        public string FallbackEmotion => _fallbackEmotion;

        /// <summary>
        /// Возвращает срок ожидания листа в секундах.
        /// </summary>
        public int TimeoutSeconds => _timeoutSeconds;

        /// <summary>
        /// Возвращает исходный язык или пусто, если исходный не задан.
        /// </summary>
        internal NarrativeLanguage SourceLanguage
        {
            get
            {
                for (var index = 0; index < _languages.Count; index++)
                    if (_languages[index] != null && _languages[index].IsSource)
                        return _languages[index];

                return null;
            }
        }

        /// <summary>
        /// Запоминает сцены и ключи листа после удачной загрузки и сохраняет настройку.
        /// </summary>
        internal void Remember(NarrativeSheet sheet, IEnumerable<string> scenes, IEnumerable<string> keys)
        {
            sheet.Remember(scenes, keys);
            EditorUtility.SetDirty(this);

            if (EditorUtility.IsPersistent(this))
                AssetDatabase.SaveAssetIfDirty(this);
        }

        /// <summary>
        /// Собирает сцены и переводы из всех листов. Итог и все причины — в консоли.
        /// </summary>
        [Button("Обновить всё", ButtonSizes.Large), PropertyOrder(-1), DisableIf(nameof(_loading))]
        private async void LoadAll()
        {
            if (_loading)
                return;

            _loading = true;

            try
            {
                await NarrativeImport.RunAll(this);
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
        /// Собирает сцены и переводы из одного листа. Итог и все причины — в консоли.
        /// </summary>
        private async void LoadSheet(int index)
        {
            if (_loading)
                return;

            _loading = true;

            try
            {
                await NarrativeImport.RunSheet(this, index);
            }
            finally
            {
                _loading = false;
            }
        }

        /// <summary>
        /// Пункты выпадающего списка «кто говорит курсивом»: персонажи Naninovel, имена подставных и рассказчик.
        /// </summary>
        private IEnumerable<string> SpeakerOptions()
        {
            var options = NaninovelCharacterIds.Collect();

            for (var index = 0; index < _standIns.Count; index++)
                if (_standIns[index] != null && !string.IsNullOrWhiteSpace(_standIns[index].Name))
                    options.Add(_standIns[index].Name);

            if (!string.IsNullOrWhiteSpace(_narrator))
                options.Add(_narrator);

            return options;
        }

        /// <summary>
        /// Оставляет от вставленной ссылки только номер документа.
        /// </summary>
        private void TakeDocumentId()
        {
            _documentId = SheetLink.DocumentOf(_documentId);
        }
    }
}
