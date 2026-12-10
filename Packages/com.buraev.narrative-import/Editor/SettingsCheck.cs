using System;
using System.Collections.Generic;
using Naninovel;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Проверка настройки до сети: документ, листы и папки, языки, столбцы, особые значения «кто говорит»,
    /// подставные персонажи, говорящие курсивом и совпадение с Naninovel — исходный язык, известные ему теги языков, корень сцен.
    /// Любая нехватка — «сломана таблица», в сеть загрузка не ходит.
    /// </summary>
    internal static class SettingsCheck
    {
        /// <summary>
        /// Подпись настройки в сообщениях.
        /// </summary>
        private const string Where = "настройка";

        /// <summary>
        /// Проверяет настройку целиком, сверяя её с настройками Naninovel в проекте.
        /// </summary>
        internal static void Collect(NarrativeSheetSettings settings, ImportReport report)
        {
            CollectTable(settings, report);
            var localization = ProjectConfigurationProvider.LoadOrDefault<LocalizationConfiguration>();
            CollectNaninovel(settings, localization.SourceLocale, PackagePath.ScenarioRoot, report);
        }

        /// <summary>
        /// Проверяет то, что видно в самой настройке: документ, листы, языки, столбцы, особые значения,
        /// подставных персонажей и тех, кто говорит курсивом.
        /// </summary>
        internal static void CollectTable(NarrativeSheetSettings settings, ImportReport report)
        {
            if (!SheetLink.IsDocument(settings.DocumentId))
                report.Broken(Where, 0, "не задан номер документа (часть ссылки после «/spreadsheets/d/»)");

            CheckSheets(settings, report);
            CheckLanguages(settings, report);
            CheckColumns(settings, report);
            CheckPersons(settings, report);
            CheckStandIns(settings, report);
            CheckItalicPersons(settings, report);

            if (string.IsNullOrWhiteSpace(settings.ScenesFolder))
                report.Broken(Where, 0, "не задана папка сцен");

            if (string.IsNullOrWhiteSpace(settings.TranslationsFolder))
                report.Broken(Where, 0, "не задана папка переводов");
        }

        /// <summary>
        /// Сверяет настройку с Naninovel: исходный язык тот же, теги языков Naninovel знает, папка сцен —
        /// корень сцен Naninovel.
        /// </summary>
        internal static void CollectNaninovel(
            NarrativeSheetSettings settings,
            string naninovelSource,
            string scenarioRoot,
            ImportReport report)
        {
            var source = settings.SourceLanguage;

            if (source != null && !string.Equals(source.Tag, naninovelSource, StringComparison.Ordinal))
                report.Broken(Where, 0,
                    $"исходный язык '{source.Tag}' не совпадает с исходным языком Naninovel '{naninovelSource}' " +
                    "(настройка локализации Naninovel)");

            var languages = settings.Languages;

            for (var index = 0; index < languages.Count; index++)
                if (languages[index] != null && !string.IsNullOrWhiteSpace(languages[index].Tag)
                    && !Languages.ContainsTag(languages[index].Tag))
                    report.Broken(Where, 0, $"язык '{languages[index].Tag}': такого тега Naninovel не знает");

            if (!string.IsNullOrWhiteSpace(settings.ScenesFolder)
                && !string.Equals(NarrativePaths.Normalize(settings.ScenesFolder), NarrativePaths.Normalize(scenarioRoot),
                    StringComparison.OrdinalIgnoreCase))
                report.Broken(Where, 0,
                    $"папка сцен '{settings.ScenesFolder}' не совпадает с корнем сцен Naninovel '{scenarioRoot}'");
        }

        /// <summary>
        /// Проверяет листы: есть хоть один, у каждого номер из цифр и годная папка, папки не повторяются.
        /// </summary>
        private static void CheckSheets(NarrativeSheetSettings settings, ImportReport report)
        {
            var sheets = settings.Sheets;

            if (sheets.Count == 0)
                report.Broken(Where, 0, "нет ни одного листа");

            var folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (var index = 0; index < sheets.Count; index++)
            {
                var sheet = sheets[index];
                var where = $"лист №{index + 1}";

                if (sheet == null)
                {
                    report.Broken(Where, 0, $"{where}: пустая строка списка");
                    continue;
                }

                if (!SheetLink.IsSheet(sheet.SheetNumber))
                    report.Broken(Where, 0,
                        $"{where}: номер листа '{sheet.SheetNumber}' — нужно число после «gid=» в ссылке на лист");

                if (!NarrativeNames.IsValid(sheet.Folder))
                    report.Broken(Where, 0, $"{where}: папка '{sheet.Folder}' — {NarrativeNames.Rule}");
                else if (!folders.Add(sheet.Folder))
                    report.Broken(Where, 0, $"{where}: папка '{sheet.Folder}' уже есть у другого листа");
            }
        }

        /// <summary>
        /// Проверяет языки: есть, теги заданы и не повторяются, у каждого столбец, исходный ровно один.
        /// </summary>
        private static void CheckLanguages(NarrativeSheetSettings settings, ImportReport report)
        {
            var languages = settings.Languages;

            if (languages.Count == 0)
                report.Broken(Where, 0, "нет ни одного языка");

            var tags = new HashSet<string>(StringComparer.Ordinal);
            var sources = 0;

            for (var index = 0; index < languages.Count; index++)
            {
                var language = languages[index];
                var where = $"язык №{index + 1}";

                if (language == null)
                {
                    report.Broken(Where, 0, $"{where}: пустая строка списка");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(language.Tag))
                    report.Broken(Where, 0, $"{where}: не задан тег");
                else if (!tags.Add(language.Tag))
                    report.Broken(Where, 0, $"{where}: тег '{language.Tag}' уже есть в списке");

                if (string.IsNullOrWhiteSpace(language.Column))
                    report.Broken(Where, 0, $"{where} '{language.Tag}': не задан заголовок столбца");

                if (language.IsSource)
                    sources++;
            }

            if (languages.Count > 0 && sources != 1)
                report.Broken(Where, 0, $"исходный язык должен быть ровно один, а отмечено {sources}");
        }

        /// <summary>
        /// Проверяет, что заголовки обязательных столбцов заданы.
        /// </summary>
        private static void CheckColumns(NarrativeSheetSettings settings, ImportReport report)
        {
            var columns = settings.Columns;

            if (columns == null)
            {
                report.Broken(Where, 0, "не заданы заголовки столбцов");
                return;
            }

            var titles = new[]
            {
                columns.Key, columns.ScriptName, columns.Description, columns.Commands, columns.Person, columns.Emotion
            };

            for (var index = 0; index < titles.Length; index++)
                if (string.IsNullOrWhiteSpace(titles[index]))
                    report.Broken(Where, 0, $"не задан заголовок обязательного столбца №{index + 1}");
        }

        /// <summary>
        /// Проверяет особые значения «кто говорит»: признак команды и рассказчик заданы и различны.
        /// </summary>
        private static void CheckPersons(NarrativeSheetSettings settings, ImportReport report)
        {
            if (string.IsNullOrWhiteSpace(settings.CommandPerson))
                report.Broken(Where, 0, "не задан признак команды");

            if (string.IsNullOrWhiteSpace(settings.Narrator))
                report.Broken(Where, 0, "не задан рассказчик");

            if (string.Equals(settings.CommandPerson, settings.Narrator, StringComparison.OrdinalIgnoreCase))
                report.Broken(Where, 0, "признак команды и рассказчик совпадают");
        }

        /// <summary>
        /// Проверяет подставных персонажей: имя и переменная заданы, имя не повторяется и не совпадает
        /// с признаком команды и рассказчиком, есть хоть один вариант.
        /// </summary>
        private static void CheckStandIns(NarrativeSheetSettings settings, ImportReport report)
        {
            var standIns = settings.StandIns;
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (var index = 0; index < standIns.Count; index++)
            {
                var standIn = standIns[index];
                var where = $"подставной №{index + 1}";

                if (standIn == null)
                {
                    report.Broken(Where, 0, $"{where}: пустая строка списка");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(standIn.Name))
                    report.Broken(Where, 0, $"{where}: не задано имя");
                else if (!names.Add(standIn.Name))
                    report.Broken(Where, 0, $"{where}: имя '{standIn.Name}' уже есть в списке");
                else if (string.Equals(standIn.Name, settings.CommandPerson, StringComparison.OrdinalIgnoreCase)
                         || string.Equals(standIn.Name, settings.Narrator, StringComparison.OrdinalIgnoreCase))
                    report.Broken(Where, 0, $"{where}: имя '{standIn.Name}' совпадает с признаком команды или рассказчиком");

                if (!NarrativeNames.IsValid(standIn.Variable))
                    report.Broken(Where, 0, $"{where} '{standIn.Name}': переменная '{standIn.Variable}' — {NarrativeNames.Rule}");

                if (!HasVariants(standIn))
                    report.Broken(Where, 0, $"{where} '{standIn.Name}': нет ни одного варианта");
            }
        }

        /// <summary>
        /// Проверяет тех, кто говорит курсивом: имя задано, не повторяется и не совпадает с признаком команды —
        /// у строки-команды реплики нет.
        /// </summary>
        private static void CheckItalicPersons(NarrativeSheetSettings settings, ImportReport report)
        {
            var persons = settings.ItalicPersons;
            var names = new HashSet<string>(StringComparer.Ordinal);

            for (var index = 0; index < persons.Count; index++)
            {
                var where = $"курсив №{index + 1}";

                if (string.IsNullOrWhiteSpace(persons[index]))
                    report.Broken(Where, 0, $"{where}: не задано, кто говорит");
                else if (!names.Add(persons[index].Trim()))
                    report.Broken(Where, 0, $"{where}: '{persons[index]}' уже есть в списке");
                else if (string.Equals(persons[index].Trim(), settings.CommandPerson, StringComparison.OrdinalIgnoreCase))
                    report.Broken(Where, 0, $"{where}: '{persons[index]}' — признак команды, у неё нет реплики");
            }
        }

        /// <summary>
        /// Есть ли у подставного хоть один вариант и все варианты заданы.
        /// </summary>
        private static bool HasVariants(NarrativeStandIn standIn)
        {
            var variants = standIn.Variants;

            if (variants == null || variants.Count == 0)
                return false;

            for (var index = 0; index < variants.Count; index++)
                if (string.IsNullOrWhiteSpace(variants[index]))
                    return false;

            return true;
        }
    }
}
