using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace StarterKit.Localization
{
    /// <summary>
    /// Словарь игры: тексты выбранного языка по ключу, сам выбранный язык и его культура для дат и чисел;
    /// при выборе языка ставит его шрифты первыми в список запасных (<see cref="LanguageFonts"/>).
    /// Собирается из ассета локализации при запуске (ассет приносит точка сборки) и пересобирается при смене
    /// языка. О готовности и смене сообщает событиями; кто и зачем просит текст, не знает.
    /// Перевода на выбранный язык нет — текст исходного языка.
    /// </summary>
    public static class TextDictionary
    {
        /// <summary>
        /// Префикс сообщений узла локализации.
        /// </summary>
        internal const string Prefix = "[Localization] ";

        /// <summary>
        /// Тексты выбранного языка по ключу.
        /// </summary>
        private static readonly Dictionary<string, string> Texts = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Пустой список языков: его отдаёт словарь, пока не собран.
        /// </summary>
        private static readonly LocalizationLanguage[] NoLanguages = new LocalizationLanguage[0];

        /// <summary>
        /// Ассет, из которого собран словарь. Пусто, пока словарь не собран.
        /// </summary>
        private static GameLocalizationAsset _asset;

        /// <summary>
        /// Полный путь файла языка.
        /// </summary>
        private static string _filePath;

        /// <summary>
        /// Словарь собран: компоненты на текстах могут ставить переводы.
        /// </summary>
        public static event Action Ready;

        /// <summary>
        /// Язык сменился и словарь пересобран: тексты на экране пора поставить заново.
        /// </summary>
        public static event Action LanguageChanged;

        /// <summary>
        /// Собран ли словарь.
        /// </summary>
        public static bool IsReady { get; private set; }

        /// <summary>
        /// Выбранный язык. Пусто, пока словарь не собран.
        /// </summary>
        public static LocalizationLanguage Current { get; private set; }

        /// <summary>
        /// Культура выбранного языка: по ней пишутся даты и числа. До сборки — независимая от языка.
        /// </summary>
        public static CultureInfo Culture { get; private set; } = CultureInfo.InvariantCulture;

        /// <summary>
        /// Языки игры в порядке перебора. Пусто, пока словарь не собран.
        /// </summary>
        public static IReadOnlyList<LocalizationLanguage> Languages =>
            _asset != null ? _asset.Languages : (IReadOnlyList<LocalizationLanguage>)NoLanguages;

        /// <summary>
        /// Тег исходного языка: на него падает ключ без перевода. Пусто, пока словарь не собран.
        /// </summary>
        public static string SourceLanguage => _asset != null ? _asset.SourceLanguage : string.Empty;

        /// <summary>
        /// Проверяет ассет, выбирает язык (файл языка в папке, иначе правило первого запуска), собирает словарь
        /// и сообщает о готовности. Ложь — ассет поломан: все поломки одним сообщением, словаря нет.
        /// Нехватка переводов — предупреждения в консоль, словарь собирается.
        /// </summary>
        public static bool TryStart(
            GameLocalizationAsset asset,
            string folder,
            SystemLanguage systemLanguage,
            out string problems)
        {
            if (asset == null)
                throw new ArgumentNullException(nameof(asset));

            Reset();

            var found = new List<string>();
            var warnings = new List<string>();
            LocalizationAssetCheck.Collect(asset, found, warnings);

            if (found.Count > 0)
            {
                problems = LocalizationAssetCheck.Report($"Ассет локализации '{asset.name}' не годится", found);
                return false;
            }

            for (var index = 0; index < warnings.Count; index++)
                Debug.LogWarning($"{Prefix}ассет '{asset.name}': {warnings[index]}.", asset);

            _asset = asset;
            _filePath = Path.Combine(folder, asset.LanguageFileName);
            Rebuild(StartLanguage.Choose(asset, _filePath, systemLanguage));
            IsReady = true;
            problems = string.Empty;
            Ready?.Invoke();
            return true;
        }

        /// <summary>
        /// Ищет текст по ключу. Ложь — такого ключа в словаре нет. Словарь не собран — ошибка вызывающего.
        /// </summary>
        public static bool TryTranslate(string key, out string text)
        {
            EnsureReady();
            text = null;
            return !string.IsNullOrEmpty(key) && Texts.TryGetValue(key, out text);
        }

        /// <summary>
        /// Ищет текст по ключу на языке с этим тегом, не меняя выбранного языка: перевода нет — текст исходного
        /// языка, как в собранном словаре. Ложь — ключа нет в ассете. Нужно проверкам, которые смотрят все языки
        /// при запуске. Словарь не собран — ошибка вызывающего.
        /// </summary>
        public static bool TryTranslate(string key, string tag, out string text)
        {
            EnsureReady();
            text = null;

            if (string.IsNullOrEmpty(key))
                return false;

            var entries = _asset.Entries;

            for (var index = 0; index < entries.Count; index++)
            {
                var entry = entries[index];

                if (string.Equals(entry.Key, key, StringComparison.Ordinal))
                    return entry.TryGetText(tag, out text) || entry.TryGetText(_asset.SourceLanguage, out text);
            }

            return false;
        }

        /// <summary>
        /// Возвращает текст по ключу. Ключа нет — ошибка в консоль с ключом и сам ключ вместо текста.
        /// </summary>
        public static string Translate(string key)
        {
            if (TryTranslate(key, out var text))
                return text;

            Debug.LogError($"{Prefix}ключа '{key}' нет в словаре.");
            return key;
        }

        /// <summary>
        /// Возвращает текст записи, у которой есть и ключ, и текст как есть: ключ задан — перевод по ключу;
        /// ключа нет — текст как есть, без перевода (так живут тестовые записи, которых нет в таблице игры).
        /// </summary>
        public static string KeyOrText(string key, string text)
        {
            return string.IsNullOrEmpty(key) ? text ?? string.Empty : Translate(key);
        }

        /// <summary>
        /// Возвращает перевод по ключу или сам ключ, если словарь ещё не собран либо ключа пока нет в таблице.
        /// Для пустого ключа возвращает пустую строку без ошибок в консоль.
        /// </summary>
        public static string TranslateOrKey(string key)
        {
            if (string.IsNullOrEmpty(key))
                return string.Empty;

            if (IsReady && TryTranslate(key, out var translated))
                return translated;

            return key;
        }

        /// <summary>
        /// Переводит шаблон по ключу и подставляет в него значения по культуре выбранного языка.
        /// Шаблон не сходится с подстановками — ошибка в консоль с ключом и шаблон как есть.
        /// </summary>
        public static string Format(string key, params object[] values)
        {
            var template = Translate(key);

            try
            {
                return string.Format(Culture, template, values);
            }
            catch (FormatException exception)
            {
                Debug.LogError($"{Prefix}шаблон ключа '{key}' не сходится с подстановками: {exception.Message}");
                return template;
            }
        }

        /// <summary>
        /// Меняет язык: пересобирает словарь, по просьбе пишет выбор в файл языка и сообщает о смене.
        /// Тот же язык — ничего не происходит; языка нет в списке — ошибка в консоль. Сбой записи файла —
        /// предупреждение: язык в игре уже сменён.
        /// </summary>
        public static void Change(string tag, bool remember)
        {
            EnsureReady();

            if (Current != null && string.Equals(Current.Tag, tag, StringComparison.Ordinal))
                return;

            if (_asset.FindLanguage(tag) == null)
            {
                Debug.LogError($"{Prefix}языка '{tag}' нет в списке ассета '{_asset.name}' — язык не сменён.", _asset);
                return;
            }

            Rebuild(tag);

            if (remember)
                Remember(tag);

            LanguageChanged?.Invoke();
        }

        /// <summary>
        /// Пишет выбранный язык в файл языка. Сбой — предупреждение.
        /// </summary>
        private static void Remember(string tag)
        {
            try
            {
                LanguageFile.Write(_filePath, tag);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"{Prefix}файл языка '{_filePath}' не записан: {exception.Message}.");
            }
        }

        /// <summary>
        /// Собирает тексты языка из ассета: перевода нет — текст исходного языка. Ставит язык, культуру
        /// и порядок запасных шрифтов языка.
        /// </summary>
        private static void Rebuild(string tag)
        {
            var language = _asset.FindLanguage(tag);
            var entries = _asset.Entries;

            Texts.Clear();

            for (var index = 0; index < entries.Count; index++)
            {
                var entry = entries[index];

                if (entry.TryGetText(tag, out var text) || entry.TryGetText(_asset.SourceLanguage, out text))
                    Texts[entry.Key] = text;
            }

            Current = language;
            Culture = CultureInfo.GetCultureInfo(language.Culture);
            LanguageFonts.Apply(language);
        }

        /// <summary>
        /// Забывает собранный словарь: перед новой сборкой и после неудачной.
        /// </summary>
        private static void Reset()
        {
            IsReady = false;
            _asset = null;
            _filePath = null;
            Current = null;
            Culture = CultureInfo.InvariantCulture;
            Texts.Clear();
        }

        /// <summary>
        /// Бросает понятную ошибку, если словарь ещё не собран.
        /// </summary>
        private static void EnsureReady()
        {
            if (!IsReady)
                throw new InvalidOperationException(
                    "Словарь локализации не собран: его собирает точка сборки игры при запуске.");
        }
    }
}
