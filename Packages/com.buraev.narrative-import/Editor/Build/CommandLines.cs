using System;
using System.Collections.Generic;
using System.Text;
using Naninovel;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Строки команд для сцены: в командах (строках с «@») имя подставного персонажа вне кавычек заменяется
    /// переменной «{переменная}», места текста и ключа строки-команды — текстом и ключом. В команде «@char»
    /// эмоция пишется маленькими буквами («@char Hero.Angry» → «@char Hero.angry»), как и в репликах; эмоция-выражение
    /// «{…}» не трогается; в позиции дописываются пропущенные горизонталь и высота (<see cref="ScenePositions"/>),
    /// персонажу с позицией и без поворота — поворот к центру экрана (<see cref="CenterFacing"/>). «@char» с персонажем, которого нет в Naninovel, не переписывается,
    /// но даёт «не хватает».
    /// </summary>
    internal sealed class CommandLines
    {
        /// <summary>
        /// Имя команды смены персонажа после знака команды.
        /// </summary>
        private const string CharCommand = "char";

        /// <summary>
        /// Подставные персонажи.
        /// </summary>
        private readonly IReadOnlyList<NarrativeStandIn> _standIns;

        /// <summary>
        /// Персонажи Naninovel.
        /// </summary>
        private readonly NaninovelCast _cast;

        /// <summary>
        /// Отчёт загрузки.
        /// </summary>
        private readonly ImportReport _report;

        /// <summary>
        /// Позиции персонажей в текущей сцене.
        /// </summary>
        private readonly ScenePositions _positions = new ScenePositions();

        /// <summary>
        /// Создаёт сборку строк команд.
        /// </summary>
        public CommandLines(IReadOnlyList<NarrativeStandIn> standIns, NaninovelCast cast, ImportReport report)
        {
            _standIns = standIns;
            _cast = cast;
            _report = report;
        }

        /// <summary>
        /// Начинает новую сцену: позиции персонажей прошлой сцены забываются.
        /// </summary>
        public void StartScene()
        {
            _positions.StartScene();
        }

        /// <summary>
        /// Готовит строки команд строки таблицы: подставные — переменными, эмоция «@char» — маленькими буквами,
        /// пропущенные числа позиции, поворот к центру экрана, проверка персонажа «@char».
        /// </summary>
        public List<string> Prepare(NarrativeRow row, IReadOnlyList<string> lines)
        {
            var prepared = new List<string>(lines.Count);

            for (var index = 0; index < lines.Count; index++)
            {
                var line = IsCommand(lines[index])
                    ? CenterFacing.Apply(_positions.Apply(LowerEmotion(ReplaceStandIns(lines[index]))))
                    : lines[index];
                CheckCharacter(row, line);
                prepared.Add(line);
            }

            return prepared;
        }

        /// <summary>
        /// Ставит текст и ключ строки-команды на их места: текст — с экранированными кавычками.
        /// </summary>
        public static string Fill(string line, string text, string key)
        {
            return line
                .Replace(NarrativeMarks.TextMark, Escape(text))
                .Replace(NarrativeMarks.KeyMark, TextId(key));
        }

        /// <summary>
        /// Возвращает ключ текста в записи Naninovel: «|#ключ|».
        /// </summary>
        public static string TextId(string key)
        {
            return $"{Compiler.Symbols.TextIdOpen}{key}{Compiler.Symbols.TextIdClose}";
        }

        /// <summary>
        /// Экранирует кавычки текста для значения в кавычках.
        /// </summary>
        public static string Escape(string text)
        {
            return text.Replace("\"", "\\\"");
        }

        /// <summary>
        /// Команда ли строка: после отступа идёт знак команды.
        /// </summary>
        private static bool IsCommand(string line)
        {
            return line.TrimStart().StartsWith(Compiler.Symbols.CommandLine, StringComparison.Ordinal);
        }

        /// <summary>
        /// Заменяет имена подставных персонажей вне кавычек их переменными. Имя меняется только целым словом.
        /// </summary>
        private string ReplaceStandIns(string line)
        {
            for (var index = 0; index < _standIns.Count; index++)
                line = ReplaceWord(line, _standIns[index].Name, $"{{{_standIns[index].Variable}}}");

            return line;
        }

        /// <summary>
        /// Заменяет слово целиком вне кавычек; экранированная кавычка внутри кавычек кавычки не закрывает.
        /// </summary>
        private static string ReplaceWord(string line, string word, string replacement)
        {
            var result = new StringBuilder(line.Length);
            var quoted = false;

            for (var index = 0; index < line.Length; index++)
            {
                var symbol = line[index];

                if (symbol == '\\' && quoted && index + 1 < line.Length)
                {
                    result.Append(symbol).Append(line[index + 1]);
                    index++;
                    continue;
                }

                if (symbol == '"')
                    quoted = !quoted;

                if (!quoted && IsWordAt(line, index, word))
                {
                    result.Append(replacement);
                    index += word.Length - 1;
                    continue;
                }

                result.Append(symbol);
            }

            return result.ToString();
        }

        /// <summary>
        /// Стоит ли в строке с этого места слово целиком: до и после него нет букв, цифр и «_».
        /// </summary>
        private static bool IsWordAt(string line, int index, string word)
        {
            if (string.CompareOrdinal(line, index, word, 0, word.Length) != 0)
                return false;

            var end = index + word.Length;
            return (index == 0 || !IsWordSymbol(line[index - 1])) && (end >= line.Length || !IsWordSymbol(line[end]));
        }

        /// <summary>
        /// Часть ли слова этот знак: буква, цифра или «_».
        /// </summary>
        private static bool IsWordSymbol(char symbol)
        {
            return char.IsLetterOrDigit(symbol) || symbol == '_';
        }

        /// <summary>
        /// Проверяет команду «@char»: персонаж без переменной в имени должен быть в Naninovel, иначе «не хватает».
        /// </summary>
        private void CheckCharacter(NarrativeRow row, string line)
        {
            if (!TryFindCharTarget(line, out var start, out var end))
                return;

            var id = line.Substring(start, end - start);
            var dot = id.IndexOf(Compiler.Symbols.AuthorAppearance, StringComparison.Ordinal);

            if (dot >= 0)
                id = id.Substring(0, dot);

            if (id.Length == 0 || id.IndexOf(Compiler.Symbols.ExpressionOpen, StringComparison.Ordinal) >= 0
                || _cast.Has(id))
                return;

            _report.Add(ImportMessageKind.MissingCharacter, row.Sheet, row.Number, $"персонажа {id} нет в Naninovel");
        }

        /// <summary>
        /// Пишет эмоцию команды «@char Персонаж.Эмоция» маленькими буквами. Нет эмоции или она выражение «{…}» —
        /// строка как есть.
        /// </summary>
        private static string LowerEmotion(string line)
        {
            if (!TryFindCharTarget(line, out var start, out var end))
                return line;

            var target = line.Substring(start, end - start);
            var dot = target.IndexOf(Compiler.Symbols.AuthorAppearance, StringComparison.Ordinal);

            if (dot < 0)
                return line;

            var split = dot + Compiler.Symbols.AuthorAppearance.Length;
            var emotion = target.Substring(split);

            if (emotion.IndexOf(Compiler.Symbols.ExpressionOpen, StringComparison.Ordinal) >= 0)
                return line;

            return line.Substring(0, start) + target.Substring(0, split) + emotion.ToLowerInvariant() + line.Substring(end);
        }

        /// <summary>
        /// Находит в команде «@char» место её цели «Персонаж» или «Персонаж.Эмоция»: начало и конец в строке.
        /// Ложь — строка не команда «@char» или цели нет.
        /// </summary>
        internal static bool TryFindCharTarget(string line, out int start, out int end)
        {
            start = 0;
            end = 0;
            var body = line.TrimStart();
            var head = Compiler.Symbols.CommandLine + CharCommand;

            if (!body.StartsWith(head, StringComparison.Ordinal) || body.Length == head.Length
                || !char.IsWhiteSpace(body[head.Length]))
                return false;

            start = line.Length - body.Length + head.Length;

            while (start < line.Length && char.IsWhiteSpace(line[start]))
                start++;

            end = start;

            while (end < line.Length && !char.IsWhiteSpace(line[end]))
                end++;

            return end > start;
        }
    }
}
