using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Naninovel;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Сборка сцен и переводов листа в памяти. Сцена — подряд идущие живые строки с одним именем сцены; первая
    /// строка файла — шапка, над выводом строки с описанием — комментарий с отступом её первой строки.
    /// Реплика встаёт на место метки «&lt;&lt;dialogue&gt;&gt;» с её отступом, без метки — после команд.
    /// Реплика того, кто говорит курсивом, обёрнута в курсив и в исходном языке, и в переводах.
    /// Переводы — тексты неисходных языков по ключам; нет текста — предупреждение, в игре исходный текст;
    /// в переводе нет подстановок «{…}» или «[…]» исходного текста — предупреждение.
    /// </summary>
    internal sealed class SceneBuilder
    {
        /// <summary>
        /// Шапка файла сцены; подставляется папка листа.
        /// </summary>
        private const string HeaderFormat = "Собрано из таблицы нарратива, лист {0}. Руками не править — перезапишется.";

        /// <summary>
        /// Подстановки текста, которые перевод должен сохранить: выражения «{…}» и команды «[…]».
        /// </summary>
        private static readonly Regex Insertions = new Regex(@"\{[^{}]*\}|\[[^\[\]]*\]", RegexOptions.Compiled);

        /// <summary>
        /// Настройка таблицы.
        /// </summary>
        private readonly NarrativeSheetSettings _settings;

        /// <summary>
        /// Отчёт загрузки.
        /// </summary>
        private readonly ImportReport _report;

        /// <summary>
        /// Сборка строк команд.
        /// </summary>
        private readonly CommandLines _commands;

        /// <summary>
        /// Сборка строк реплик.
        /// </summary>
        private readonly ReplyLines _replies;

        /// <summary>
        /// Индекс исходного языка в списке языков.
        /// </summary>
        private readonly int _source;

        /// <summary>
        /// Кто говорит курсивом: значения столбца «кто говорит» без пробелов по краям.
        /// </summary>
        private readonly HashSet<string> _italicPersons = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Создаёт сборку под настройку и персонажей Naninovel.
        /// </summary>
        public SceneBuilder(NarrativeSheetSettings settings, NaninovelCast cast, ImportReport report)
        {
            _settings = settings;
            _report = report;
            _commands = new CommandLines(settings.StandIns, cast, report);
            _replies = new ReplyLines(settings, cast, report);

            for (var index = 0; index < settings.Languages.Count; index++)
                if (settings.Languages[index].IsSource)
                    _source = index;

            for (var index = 0; index < settings.ItalicPersons.Count; index++)
                if (!string.IsNullOrWhiteSpace(settings.ItalicPersons[index]))
                    _italicPersons.Add(settings.ItalicPersons[index].Trim());
        }

        /// <summary>
        /// Собирает сцены одного листа из его живых строк по порядку.
        /// </summary>
        public List<NarrativeScene> Build(IReadOnlyList<NarrativeRow> rows)
        {
            var scenes = new List<NarrativeScene>();
            NarrativeScene scene = null;

            for (var index = 0; index < rows.Count; index++)
            {
                var row = rows[index];

                if (scene == null || !string.Equals(scene.Name, row.Scene, StringComparison.Ordinal))
                {
                    scene = Start(row);
                    scenes.Add(scene);
                }

                Add(scene, row);
            }

            _report.Scenes += scenes.Count;
            return scenes;
        }

        /// <summary>
        /// Начинает сцену с первой её строки: шапка, пустые переводы всех неисходных языков, позиции персонажей с чистого листа.
        /// </summary>
        private NarrativeScene Start(NarrativeRow row)
        {
            var scene = new NarrativeScene(row.Source.Sheet, row.Scene);
            _commands.StartScene();
            scene.Lines.Add(new SceneLine(Comment(string.Format(HeaderFormat, row.Source.Sheet.Folder)), row.Number));

            for (var index = 0; index < _settings.Languages.Count; index++)
                if (index != _source)
                    scene.Translations[_settings.Languages[index].Tag] = new List<KeyValuePair<string, string>>();

            return scene;
        }

        /// <summary>
        /// Добавляет строку таблицы в сцену: описание, строки команд и реплики, ключ и переводы.
        /// </summary>
        private void Add(NarrativeScene scene, NarrativeRow row)
        {
            var lines = LinesOf(row);
            var indent = lines.Count > 0 ? CommandCell.IndentOf(lines[0]) : string.Empty;
            AddDescription(scene, row, indent);

            for (var index = 0; index < lines.Count; index++)
                scene.Lines.Add(new SceneLine(lines[index], row.Number));

            scene.Keys.Add(row.Key);
            AddTranslations(scene, row);
            _report.Replies++;
        }

        /// <summary>
        /// Возвращает строки сцены одной строки таблицы: строка-команда — её команды с текстом и ключом;
        /// реплика — команды и строки реплики (курсивом у говорящего курсивом) на месте метки или после команд.
        /// </summary>
        private List<string> LinesOf(NarrativeRow row)
        {
            var text = row.Texts[_source];
            var commands = _commands.Prepare(row, row.Commands.Lines);

            if (row.IsCommand)
            {
                for (var index = 0; index < commands.Count; index++)
                    commands[index] = CommandLines.Fill(commands[index], text, row.Key);

                return commands;
            }

            var reply = _replies.Build(row, Styled(row, text));

            if (!row.Commands.HasDialogue)
            {
                commands.AddRange(reply);
                return commands;
            }

            var lines = new List<string>(commands.Count + reply.Count);
            lines.AddRange(commands.GetRange(0, row.Commands.DialogueAt));

            for (var index = 0; index < reply.Count; index++)
                lines.Add(row.Commands.DialogueIndent + reply[index]);

            lines.AddRange(commands.GetRange(row.Commands.DialogueAt, commands.Count - row.Commands.DialogueAt));
            return lines;
        }

        /// <summary>
        /// Добавляет описание строки комментарием с отступом её первой строки: по строке на строку описания.
        /// </summary>
        private static void AddDescription(NarrativeScene scene, NarrativeRow row, string indent)
        {
            var description = row.Source.Description;

            if (string.IsNullOrWhiteSpace(description))
                return;

            var parts = description.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

            for (var index = 0; index < parts.Length; index++)
                if (!string.IsNullOrWhiteSpace(parts[index]))
                    scene.Lines.Add(new SceneLine(indent + Comment(parts[index].Trim()), row.Number));
        }

        /// <summary>
        /// Добавляет переводы строки на неисходные языки. Нет текста — предупреждение и счёт; нет подстановки
        /// исходного текста — предупреждение. Перевод говорящего курсивом — в курсиве.
        /// </summary>
        private void AddTranslations(NarrativeScene scene, NarrativeRow row)
        {
            var source = row.Texts[_source];

            for (var index = 0; index < _settings.Languages.Count; index++)
            {
                if (index == _source)
                    continue;

                var tag = _settings.Languages[index].Tag;
                var text = row.Texts[index];

                if (text == null)
                {
                    _report.Add(ImportMessageKind.Warning, row.Sheet, row.Number,
                        $"нет перевода на '{tag}' — в игре будет исходный текст");
                    _report.CountUntranslated(tag);
                    continue;
                }

                CheckInsertions(row, tag, source, text);
                scene.Translations[tag].Add(new KeyValuePair<string, string>(row.Key, Styled(row, text)));
            }
        }

        /// <summary>
        /// Возвращает текст реплики в облике того, кто её говорит: у говорящего курсивом — в курсиве.
        /// Текст строки-команды не меняется.
        /// </summary>
        private string Styled(NarrativeRow row, string text)
        {
            return !row.IsCommand && _italicPersons.Contains(row.Source.Person.Trim()) ? NarrativeMarks.ToItalic(text) : text;
        }

        /// <summary>
        /// Предупреждает о каждой подстановке исходного текста, которой нет в переводе.
        /// </summary>
        private void CheckInsertions(NarrativeRow row, string tag, string source, string text)
        {
            var reported = new HashSet<string>(StringComparer.Ordinal);

            foreach (Match match in Insertions.Matches(source))
                if (text.IndexOf(match.Value, StringComparison.Ordinal) < 0 && reported.Add(match.Value))
                    _report.Add(ImportMessageKind.Warning, row.Sheet, row.Number,
                        $"ключ '{row.Key}': в переводе на '{tag}' нет {match.Value} из исходного текста");
        }

        /// <summary>
        /// Возвращает строку комментария Naninovel с этим текстом.
        /// </summary>
        private static string Comment(string text)
        {
            return $"{Compiler.Symbols.CommentLine} {text}";
        }
    }
}
