using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace StarterKit.Localization
{
    /// <summary>
    /// Порядок запасных шрифтов TextMeshPro по выбранному языку: шрифты языка встают в начало общего списка,
    /// остальные шрифты списка остаются за ними в прежнем порядке. Так иероглиф, который есть и в упрощённом,
    /// и в традиционном китайском шрифте, рисуется шрифтом выбранного языка.
    /// Список лежит в общем ассете настроек TextMeshPro: это осознанное исключение из правила «во время игры
    /// в ассеты не пишут». Прежний порядок запоминается при первой перестановке и возвращается при выходе
    /// из игры (в редакторе — при выходе из Play Mode), поэтому на диск перестановка не попадает.
    /// </summary>
    internal static class LanguageFonts
    {
        /// <summary>
        /// Порядок запасных шрифтов до первой перестановки. Пусто, пока порядок не менялся.
        /// </summary>
        private static List<TMP_FontAsset> _original;

        /// <summary>
        /// Ставит шрифты языка в начало списка запасных шрифтов, сбрасывает запомненный выбор шрифта для букв
        /// и перерисовывает тексты на экране.
        /// У языка нет своих шрифтов и порядок ещё не менялся — ничего не делает.
        /// </summary>
        public static void Apply(LocalizationLanguage language)
        {
            var fonts = language.Fonts;

            if (_original == null)
            {
                if (fonts.Count == 0)
                    return;

                Remember();
            }

            var list = TMP_Settings.fallbackFontAssets;
            list.Clear();
            list.AddRange(fonts);

            for (var index = 0; index < _original.Count; index++)
                if (!Contains(fonts, _original[index]))
                    list.Add(_original[index]);

            RefreshShownTexts();
        }

        /// <summary>
        /// Запоминает прежний порядок запасных шрифтов и подписывается на выход из игры, чтобы его вернуть.
        /// </summary>
        private static void Remember()
        {
            if (TMP_Settings.fallbackFontAssets == null)
                TMP_Settings.fallbackFontAssets = new List<TMP_FontAsset>();

            _original = new List<TMP_FontAsset>(TMP_Settings.fallbackFontAssets);
            Application.quitting += Restore;
        }

        /// <summary>
        /// Возвращает прежний порядок запасных шрифтов и забывает его.
        /// </summary>
        private static void Restore()
        {
            Application.quitting -= Restore;

            var list = TMP_Settings.fallbackFontAssets;
            list.Clear();
            list.AddRange(_original);
            _original = null;
        }

        /// <summary>
        /// Забывает, из какого запасного шрифта шрифты текстов уже брали буквы (TextMeshPro запоминает это
        /// у шрифта текста), и просит включённые тексты заново подобрать шрифт для каждой буквы.
        /// Выключенные подберут его сами при включении.
        /// </summary>
        private static void RefreshShownTexts()
        {
            TMP_ResourceManager.ClearFontAssetGlyphCache();

            var texts = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

            for (var index = 0; index < texts.Length; index++)
                texts[index].havePropertiesChanged = true;
        }

        /// <summary>
        /// Есть ли шрифт в списке шрифтов языка.
        /// </summary>
        private static bool Contains(IReadOnlyList<TMP_FontAsset> fonts, TMP_FontAsset font)
        {
            for (var index = 0; index < fonts.Count; index++)
                if (fonts[index] == font)
                    return true;

            return false;
        }
    }
}
