using System;
using System.Collections.Generic;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Разбор строк листа по правилам листа «Rules»: заголовок или заметка и заготовка пропускаются молча,
    /// строка с содержимым без ключа и заготовка с командами — «не хватает», остальное — живые строки
    /// (реплики и строки-команды) после проверок ключа, сцены, того, кто говорит, и ячейки команд.
    /// Ключи сверяются по всем листам одной загрузки и с ключами других листов прошлой загрузки.
    /// </summary>
    internal sealed class RowReader
    {
        /// <summary>
        /// Настройка таблицы.
        /// </summary>
        private readonly NarrativeSheetSettings _settings;

        /// <summary>
        /// Отчёт загрузки.
        /// </summary>
        private readonly ImportReport _report;

        /// <summary>
        /// Индекс исходного языка в списке языков.
        /// </summary>
        private readonly int _source;

        /// <summary>
        /// Где уже встречался ключ: «лист, строка» по ключу.
        /// </summary>
        private readonly Dictionary<string, string> _keys = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Создаёт разбор под настройку. Ключи других листов прошлой загрузки ловят повтор при загрузке одного листа.
        /// </summary>
        public RowReader(
            NarrativeSheetSettings settings,
            ImportReport report,
            IReadOnlyDictionary<string, string> otherKeys)
        {
            _settings = settings;
            _report = report;
            _source = IndexOfSource(settings);

            if (otherKeys == null)
                return;

            foreach (var pair in otherKeys)
                _keys[pair.Key] = pair.Value;
        }

        /// <summary>
        /// Разбирает строки одного листа в живые строки по порядку.
        /// </summary>
        public List<NarrativeRow> Read(IReadOnlyList<SheetRow> rows)
        {
            var live = new List<NarrativeRow>();

            for (var index = 0; index < rows.Count; index++)
            {
                var row = TryRead(rows[index]);

                if (row != null)
                    live.Add(row);
            }

            CheckScenes(live);
            return live;
        }

        /// <summary>
        /// Разбирает одну строку. Пусто — строка пропускается (молча, «не хватает» или «сломана таблица»).
        /// </summary>
        private NarrativeRow TryRead(SheetRow row)
        {
            var sheet = row.Sheet.Label;

            if (string.IsNullOrWhiteSpace(row.Key))
            {
                if (!string.IsNullOrWhiteSpace(row.Person) || !string.IsNullOrWhiteSpace(row.Commands))
                    _report.Add(ImportMessageKind.MissingKey, sheet, row.Number, "строка с содержимым без ключа — пропущена");

                return null;
            }

            var sourceText = NarrativeMarks.ToReplyText(row.Texts[_source]);

            if (sourceText.Length == 0)
            {
                if (!string.IsNullOrWhiteSpace(row.Commands))
                    _report.Add(ImportMessageKind.MissingText, sheet, row.Number,
                        $"ключ '{row.Key}': команды потеряны — нет текста");

                return null;
            }

            var good = CheckKey(row) & CheckScene(row) & CheckPerson(row);

            if (!CommandCell.TryParse(row.Commands, out var commands, out var refusal))
            {
                _report.Broken(sheet, row.Number, refusal);
                return null;
            }

            var isCommand = string.Equals(row.Person.Trim(), _settings.CommandPerson, StringComparison.OrdinalIgnoreCase);

            if (isCommand && !CheckCommand(row, commands))
                return null;

            return good ? new NarrativeRow(row, isCommand, commands, TextsOf(row)) : null;
        }

        /// <summary>
        /// Проверяет ключ: годное имя и не повторяется ни в одном листе.
        /// </summary>
        private bool CheckKey(SheetRow row)
        {
            if (!NarrativeNames.IsValid(row.Key))
            {
                _report.Broken(row.Sheet.Label, row.Number, $"ключ '{row.Key}' — {NarrativeNames.Rule}");
                return false;
            }

            var where = $"{row.Sheet.Label}, строка {row.Number}";

            if (_keys.TryGetValue(row.Key, out var earlier))
            {
                _report.Broken(row.Sheet.Label, row.Number, $"ключ '{row.Key}' уже есть — {earlier}");
                return false;
            }

            _keys.Add(row.Key, where);
            return true;
        }

        /// <summary>
        /// Проверяет имя сцены: задано и годно.
        /// </summary>
        private bool CheckScene(SheetRow row)
        {
            if (string.IsNullOrWhiteSpace(row.ScriptName))
            {
                _report.Broken(row.Sheet.Label, row.Number, $"ключ '{row.Key}': не задано имя сцены");
                return false;
            }

            if (NarrativeNames.IsValid(row.ScriptName))
                return true;

            _report.Broken(row.Sheet.Label, row.Number, $"имя сцены '{row.ScriptName}' — {NarrativeNames.Rule}");
            return false;
        }

        /// <summary>
        /// Проверяет, что у строки с текстом задано, кто говорит.
        /// </summary>
        private bool CheckPerson(SheetRow row)
        {
            if (!string.IsNullOrWhiteSpace(row.Person))
                return true;

            _report.Broken(row.Sheet.Label, row.Number, $"ключ '{row.Key}': у строки с текстом не задано, кто говорит");
            return false;
        }

        /// <summary>
        /// Проверяет строку-команду: в командах есть места текста и ключа и нет места реплики.
        /// </summary>
        private bool CheckCommand(SheetRow row, CommandCell commands)
        {
            var text = string.Join("\n", commands.Lines);
            var good = true;

            if (text.IndexOf(NarrativeMarks.TextMark, StringComparison.Ordinal) < 0
                || text.IndexOf(NarrativeMarks.KeyMark, StringComparison.Ordinal) < 0)
            {
                _report.Broken(row.Sheet.Label, row.Number,
                    $"строка-команда без {NarrativeMarks.TextMark} или {NarrativeMarks.KeyMark} в командах");
                good = false;
            }

            if (commands.HasDialogue)
            {
                _report.Broken(row.Sheet.Label, row.Number, $"{NarrativeMarks.DialogueMark} в строке-команде");
                good = false;
            }

            return good;
        }

        /// <summary>
        /// Проверяет сцены листа: строки одной сцены идут подряд, имя сцены в листе не повторяется
        /// (в том числе с другим регистром букв — у файлов это одно имя).
        /// </summary>
        private void CheckScenes(List<NarrativeRow> rows)
        {
            var seen = new Dictionary<string, NarrativeRow>(StringComparer.OrdinalIgnoreCase);
            NarrativeRow current = null;

            for (var index = 0; index < rows.Count; index++)
            {
                var row = rows[index];

                if (current != null && string.Equals(current.Scene, row.Scene, StringComparison.Ordinal))
                    continue;

                if (seen.TryGetValue(row.Scene, out var first))
                {
                    var problem = string.Equals(first.Scene, row.Scene, StringComparison.Ordinal)
                        ? $"строки сцены '{row.Scene}' идут не подряд — сцена начата в строке {first.Number}"
                        : $"имя сцены '{row.Scene}' повторяет '{first.Scene}' из строки {first.Number}";
                    _report.Broken(row.Sheet, row.Number, problem);
                }
                else
                    seen.Add(row.Scene, row);

                current = row;
            }
        }

        /// <summary>
        /// Возвращает тексты строки по языкам: перенос строки — «&lt;br&gt;», пустой текст — пусто.
        /// </summary>
        private static IReadOnlyList<string> TextsOf(SheetRow row)
        {
            var texts = new string[row.Texts.Count];

            for (var index = 0; index < texts.Length; index++)
            {
                var text = NarrativeMarks.ToReplyText(row.Texts[index]);
                texts[index] = text.Length == 0 ? null : text;
            }

            return texts;
        }

        /// <summary>
        /// Возвращает индекс исходного языка в списке языков настройки.
        /// </summary>
        private static int IndexOfSource(NarrativeSheetSettings settings)
        {
            for (var index = 0; index < settings.Languages.Count; index++)
                if (settings.Languages[index].IsSource)
                    return index;

            throw new InvalidOperationException("В настройке таблицы нарратива нет исходного языка.");
        }
    }
}
