using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Сообщения и счёт одной загрузки. В консоль выводит каждую причину с листом и строкой таблицы
    /// (одинаковые причины одного листа — одной записью со списком строк) и одну сводку итога.
    /// «Сломана таблица» и «не хватает» — красным, предупреждения — жёлтым.
    /// </summary>
    internal sealed class ImportReport
    {
        /// <summary>
        /// Префикс сообщений загрузки: по нему записи находятся в консоли.
        /// </summary>
        internal const string Prefix = "[Нарратив] ";

        /// <summary>
        /// Сколько номеров строк показывать в одной записи, прежде чем написать «и ещё».
        /// </summary>
        private const int RowsShown = 30;

        /// <summary>
        /// Сообщения в порядке появления.
        /// </summary>
        private readonly List<ImportMessage> _messages = new List<ImportMessage>();

        /// <summary>
        /// Непереведённые реплики по тегу языка.
        /// </summary>
        private readonly Dictionary<string, int> _untranslated = new Dictionary<string, int>(StringComparer.Ordinal);

        /// <summary>
        /// Сообщения в порядке появления.
        /// </summary>
        public IReadOnlyList<ImportMessage> Messages => _messages;

        /// <summary>
        /// Есть ли хоть одно сообщение «сломана таблица».
        /// </summary>
        public bool IsBroken { get; private set; }

        /// <summary>
        /// Сколько листов прочитано.
        /// </summary>
        public int Sheets { get; set; }

        /// <summary>
        /// Сколько сцен собрано.
        /// </summary>
        public int Scenes { get; set; }

        /// <summary>
        /// Сколько реплик и строк-команд с текстом собрано.
        /// </summary>
        public int Replies { get; set; }

        /// <summary>
        /// Сколько файлов записано.
        /// </summary>
        public int Written { get; set; }

        /// <summary>
        /// Сколько файлов удалено.
        /// </summary>
        public int Deleted { get; set; }

        /// <summary>
        /// Непереведённые реплики по тегу языка.
        /// </summary>
        public IReadOnlyDictionary<string, int> Untranslated => _untranslated;

        /// <summary>
        /// Добавляет сообщение.
        /// </summary>
        public void Add(ImportMessageKind kind, string sheet, int row, string text)
        {
            _messages.Add(new ImportMessage(kind, sheet, row, text));

            if (kind == ImportMessageKind.BrokenTable)
                IsBroken = true;
        }

        /// <summary>
        /// Добавляет «сломана таблица».
        /// </summary>
        public void Broken(string sheet, int row, string text)
        {
            Add(ImportMessageKind.BrokenTable, sheet, row, text);
        }

        /// <summary>
        /// Считает непереведённую реплику языка.
        /// </summary>
        public void CountUntranslated(string tag)
        {
            _untranslated.TryGetValue(tag, out var count);
            _untranslated[tag] = count + 1;
        }

        /// <summary>
        /// Сколько сообщений этого вида.
        /// </summary>
        public int Count(ImportMessageKind kind)
        {
            var count = 0;

            for (var index = 0; index < _messages.Count; index++)
                if (_messages[index].Kind == kind)
                    count++;

            return count;
        }

        /// <summary>
        /// Выводит все сообщения в консоль: одинаковые причины одного листа — одной записью со списком строк.
        /// </summary>
        public void LogMessages(UnityEngine.Object context)
        {
            var groups = new List<MessageGroup>();
            var byText = new Dictionary<string, MessageGroup>(StringComparer.Ordinal);

            for (var index = 0; index < _messages.Count; index++)
            {
                var message = _messages[index];
                var id = $"{(int)message.Kind}\n{message.Sheet}\n{message.Text}";

                if (!byText.TryGetValue(id, out var group))
                {
                    group = new MessageGroup(message);
                    byText.Add(id, group);
                    groups.Add(group);
                }

                if (message.Row > 0)
                    group.Rows.Add(message.Row);
            }

            for (var index = 0; index < groups.Count; index++)
            {
                var group = groups[index];

                if (group.Message.Kind == ImportMessageKind.Warning)
                    Debug.LogWarning(Prefix + group.Describe(), context);
                else
                    Debug.LogError(Prefix + group.Describe(), context);
            }
        }

        /// <summary>
        /// Выводит сводку остановленной загрузки: ничего не изменено, сколько ошибок.
        /// </summary>
        public void LogStopped(UnityEngine.Object context)
        {
            Debug.LogError(
                $"{Prefix}Ничего не изменено: сломана таблица — ошибок {Count(ImportMessageKind.BrokenTable)}. " +
                "Причины — выше в консоли.",
                context);
        }

        /// <summary>
        /// Выводит сводку удачной загрузки: листы, сцены, файлы, реплики, нехватка по видам, предупреждения
        /// и непереведённое по языкам.
        /// </summary>
        public void LogSummary(UnityEngine.Object context)
        {
            var text = new StringBuilder(Prefix)
                .Append("Готово: листов ").Append(Sheets)
                .Append(", сцен собрано ").Append(Scenes)
                .Append(", файлов записано ").Append(Written)
                .Append(", удалено ").Append(Deleted)
                .Append("; реплик ").Append(Replies)
                .Append("; не хватает — эмоций ").Append(Count(ImportMessageKind.MissingEmotion))
                .Append(", персонажей ").Append(Count(ImportMessageKind.MissingCharacter))
                .Append(", ключей ").Append(Count(ImportMessageKind.MissingKey))
                .Append(", текстов ").Append(Count(ImportMessageKind.MissingText))
                .Append("; предупреждений ").Append(Count(ImportMessageKind.Warning))
                .Append("; не переведено — ");

            if (_untranslated.Count == 0)
                text.Append("ничего");

            var first = true;

            foreach (var pair in _untranslated)
            {
                text.Append(first ? string.Empty : ", ").Append(pair.Key).Append(": ").Append(pair.Value);
                first = false;
            }

            text.Append('.');

            if (Count(ImportMessageKind.Warning) == 0 && !HasMissing())
                Debug.Log(text.ToString(), context);
            else
                Debug.LogWarning(text.ToString(), context);
        }

        /// <summary>
        /// Есть ли хоть одно сообщение «не хватает».
        /// </summary>
        private bool HasMissing()
        {
            return Count(ImportMessageKind.MissingEmotion) + Count(ImportMessageKind.MissingCharacter)
                + Count(ImportMessageKind.MissingKey) + Count(ImportMessageKind.MissingText) > 0;
        }

        /// <summary>
        /// Одинаковые сообщения одного листа: первое сообщение и номера всех строк.
        /// </summary>
        private sealed class MessageGroup
        {
            /// <summary>
            /// Первое сообщение группы.
            /// </summary>
            public readonly ImportMessage Message;

            /// <summary>
            /// Номера строк таблицы всех сообщений группы.
            /// </summary>
            public readonly List<int> Rows = new List<int>();

            /// <summary>
            /// Начинает группу с первого сообщения.
            /// </summary>
            public MessageGroup(ImportMessage message)
            {
                Message = message;
            }

            /// <summary>
            /// Описывает группу одной строкой: лист, строки и текст.
            /// </summary>
            public string Describe()
            {
                var text = new StringBuilder();

                if (!string.IsNullOrEmpty(Message.Sheet))
                    text.Append(Message.Sheet);

                if (Rows.Count > 0)
                {
                    text.Append(text.Length > 0 ? ", " : string.Empty).Append(Rows.Count == 1 ? "строка " : "строки ");

                    for (var index = 0; index < Rows.Count && index < RowsShown; index++)
                        text.Append(index == 0 ? string.Empty : ", ").Append(Rows[index]);

                    if (Rows.Count > RowsShown)
                        text.Append(" и ещё ").Append(Rows.Count - RowsShown);
                }

                return text.Length > 0 ? $"{text}: {Message.Text}" : Message.Text;
            }
        }
    }
}
