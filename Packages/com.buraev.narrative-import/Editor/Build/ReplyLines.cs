using System;
using System.Collections.Generic;
using Naninovel;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Строки сцены одной реплики (без отступа). Рассказчик — текст без автора и эмоции; если Naninovel прочёл бы
    /// такой текст иначе, чем текст (похож на «Автор: текст» или начинается со служебного знака), — команда
    /// вывода текста. Подставной — смена облика «{переменная}.Эмоция» и вывод текста с автором «{переменная}».
    /// Остальные — «Персонаж.Эмоция: текст». Эмоция и запасная эмоция пишутся маленькими буквами: так названы
    /// анимации персонажей. Эмоции сверяются с Naninovel: нет — запасная, нет и запасной — облик не меняется;
    /// всё недостающее — «не хватает».
    /// </summary>
    internal sealed class ReplyLines
    {
        /// <summary>
        /// Команда вывода текста Naninovel.
        /// </summary>
        private const string PrintCommand = "print";

        /// <summary>
        /// Параметр автора команды вывода текста.
        /// </summary>
        private const string AuthorParameter = "author";

        /// <summary>
        /// Команда смены персонажа Naninovel.
        /// </summary>
        private const string CharCommand = "char";

        /// <summary>
        /// Настройка таблицы.
        /// </summary>
        private readonly NarrativeSheetSettings _settings;

        /// <summary>
        /// Персонажи Naninovel.
        /// </summary>
        private readonly NaninovelCast _cast;

        /// <summary>
        /// Отчёт загрузки.
        /// </summary>
        private readonly ImportReport _report;

        /// <summary>
        /// Создаёт сборку реплик.
        /// </summary>
        public ReplyLines(NarrativeSheetSettings settings, NaninovelCast cast, ImportReport report)
        {
            _settings = settings;
            _cast = cast;
            _report = report;
        }

        /// <summary>
        /// Собирает строки реплики по тому, кто говорит, с текстом исходного языка и ключом.
        /// </summary>
        public List<string> Build(NarrativeRow row, string text)
        {
            var person = row.Source.Person.Trim();

            if (string.Equals(person, _settings.Narrator, StringComparison.OrdinalIgnoreCase))
                return new List<string> { Narrator(text, row.Key) };

            var standIn = FindStandIn(person);

            if (standIn != null)
                return StandIn(row, standIn, text);

            var emotion = Pick(row, person, row.Source.Emotion);
            var author = emotion == null ? person : person + Compiler.Symbols.AuthorAppearance + emotion;
            return new List<string> { $"{author}{Compiler.Symbols.AuthorAssign}{text}{CommandLines.TextId(row.Key)}" };
        }

        /// <summary>
        /// Строка рассказчика: текст без автора, а если Naninovel прочтёт его иначе — команда вывода текста.
        /// </summary>
        private static string Narrator(string text, string key)
        {
            var plain = text + CommandLines.TextId(key);
            var line = Compiler.ParseLine(plain);

            if (line is Naninovel.Syntax.GenericLine generic && generic.Prefix == null)
                return plain;

            return $"{Compiler.Symbols.CommandLine}{PrintCommand} \"{CommandLines.Escape(text)}{CommandLines.TextId(key)}\"";
        }

        /// <summary>
        /// Строки подставного: смена облика по переменной, если эмоция есть, и вывод текста с автором-переменной.
        /// </summary>
        private List<string> StandIn(NarrativeRow row, NarrativeStandIn standIn, string text)
        {
            var variable = $"{Compiler.Symbols.ExpressionOpen}{standIn.Variable}{Compiler.Symbols.ExpressionClose}";
            var lines = new List<string>();
            var emotion = PickForStandIn(row, standIn, row.Source.Emotion);

            if (emotion != null)
                lines.Add($"{Compiler.Symbols.CommandLine}{CharCommand} {variable}{Compiler.Symbols.AuthorAppearance}{emotion}");

            lines.Add($"{Compiler.Symbols.CommandLine}{PrintCommand} \"{CommandLines.Escape(text)}{CommandLines.TextId(row.Key)}\" " +
                      $"{AuthorParameter}{Compiler.Symbols.ParameterAssign}{variable}");
            return lines;
        }

        /// <summary>
        /// Возвращает подставного персонажа с этим именем или пусто.
        /// </summary>
        private NarrativeStandIn FindStandIn(string person)
        {
            var standIns = _settings.StandIns;

            for (var index = 0; index < standIns.Count; index++)
                if (string.Equals(standIns[index].Name, person, StringComparison.Ordinal))
                    return standIns[index];

            return null;
        }

        /// <summary>
        /// Выбирает эмоцию персонажа: пусто или «None» — без эмоции; персонажа нет — без эмоции и «не хватает»;
        /// эмоция есть — она; нет — запасная с «не хватает»; нет и запасной — без эмоции с «не хватает».
        /// </summary>
        private string Pick(NarrativeRow row, string character, string emotion)
        {
            if (!_cast.Has(character))
            {
                _report.Add(ImportMessageKind.MissingCharacter, row.Sheet, row.Number, $"персонажа {character} нет в Naninovel");
                return null;
            }

            var wanted = WantedEmotion(emotion);

            if (wanted == null || _cast.HasEmotion(character, wanted))
                return wanted;

            var fallback = Fallback();

            if (fallback != null && _cast.HasEmotion(character, fallback))
            {
                _report.Add(ImportMessageKind.MissingEmotion, row.Sheet, row.Number,
                    $"у {character} нет эмоции {wanted} — показана {fallback}");
                return fallback;
            }

            _report.Add(ImportMessageKind.MissingEmotion, row.Sheet, row.Number, NoChange(character, wanted, fallback));
            return null;
        }

        /// <summary>
        /// Выбирает эмоцию подставного: эмоция есть у всех вариантов — она; иначе запасная, если она есть у всех;
        /// иначе без эмоции. Каждый вариант без эмоции или без персонажа в Naninovel — «не хватает» с его именем.
        /// </summary>
        private string PickForStandIn(NarrativeRow row, NarrativeStandIn standIn, string emotion)
        {
            var variants = standIn.Variants;
            var present = true;

            for (var index = 0; index < variants.Count; index++)
            {
                if (_cast.Has(variants[index]))
                    continue;

                _report.Add(ImportMessageKind.MissingCharacter, row.Sheet, row.Number,
                    $"персонажа {variants[index]} (вариант {standIn.Name}) нет в Naninovel");
                present = false;
            }

            var wanted = WantedEmotion(emotion);

            if (wanted == null || !present)
                return null;

            if (AllHave(variants, wanted))
                return wanted;

            var fallback = Fallback();
            var useFallback = fallback != null && AllHave(variants, fallback);

            for (var index = 0; index < variants.Count; index++)
                if (!_cast.HasEmotion(variants[index], wanted))
                    _report.Add(ImportMessageKind.MissingEmotion, row.Sheet, row.Number,
                        useFallback
                            ? $"у {variants[index]} нет эмоции {wanted} — показана {fallback}"
                            : NoChange(variants[index], wanted, fallback));

            return useFallback ? fallback : null;
        }

        /// <summary>
        /// Есть ли эмоция у всех вариантов.
        /// </summary>
        private bool AllHave(IReadOnlyList<string> variants, string emotion)
        {
            for (var index = 0; index < variants.Count; index++)
                if (!_cast.HasEmotion(variants[index], emotion))
                    return false;

            return true;
        }

        /// <summary>
        /// Возвращает запрошенную эмоцию маленькими буквами или пусто, если ячейка пуста или в ней «None».
        /// </summary>
        private static string WantedEmotion(string emotion)
        {
            var wanted = emotion?.Trim();

            return string.IsNullOrEmpty(wanted) || string.Equals(wanted, NarrativeMarks.NoEmotion, StringComparison.OrdinalIgnoreCase)
                ? null
                : wanted.ToLowerInvariant();
        }

        /// <summary>
        /// Возвращает запасную эмоцию маленькими буквами или пусто, если её нет в настройке.
        /// </summary>
        private string Fallback()
        {
            return string.IsNullOrWhiteSpace(_settings.FallbackEmotion) ? null : _settings.FallbackEmotion.Trim().ToLowerInvariant();
        }

        /// <summary>
        /// Текст «не хватает», когда облик не меняется.
        /// </summary>
        private static string NoChange(string character, string wanted, string fallback)
        {
            return fallback == null || string.Equals(fallback, wanted, StringComparison.Ordinal)
                ? $"у {character} нет эмоции {wanted} — облик не меняется"
                : $"у {character} нет ни {wanted}, ни {fallback} — облик не меняется";
        }
    }
}
