using System;
using StarterKit.Localization;
using UnityEngine;

namespace StarterKit.Tooltips
{
    /// <summary>
    /// Каталог стандартных подсказок: текст с необязательными заголовком и иконкой.
    /// Переводит ключи через <see cref="TextDictionary"/> и подставляет форматирующие параметры, если они переданы.
    /// </summary>
    [CreateAssetMenu(menuName = "StarterKit/Tooltips/Standard Catalog", fileName = "StandardTooltipCatalog")]
    public sealed class StandardTooltipCatalog : TooltipCatalog<StandardTooltipEntry, StandardTooltipData>
    {
        /// <summary>
        /// Собирает переведённые строки и иконку для стандартного окна подсказки.
        /// </summary>
        protected override StandardTooltipData BuildViewData(StandardTooltipEntry entry, object[] formatArgs)
        {
            var title = ResolveText(entry.TitleKey, entry.TitleFallback, formatArgs);
            var text = ResolveText(entry.TextKey, entry.TextFallback, formatArgs);
            return new StandardTooltipData(title, text, entry.Icon);
        }

        /// <summary>
        /// Переводит текст по ключу словаря или берёт запасной текст и при необходимости подставляет значения.
        /// </summary>
        private static string ResolveText(string key, string fallback, object[] formatArgs)
        {
            var hasArgs = formatArgs != null && formatArgs.Length > 0;

            if (!string.IsNullOrEmpty(key) && TextDictionary.IsReady)
                return hasArgs ? TextDictionary.Format(key, formatArgs) : TextDictionary.Translate(key);

            var raw = string.IsNullOrEmpty(fallback) ? key ?? string.Empty : fallback;

            if (!hasArgs || string.IsNullOrEmpty(raw))
                return raw;

            try
            {
                return string.Format(TextDictionary.Culture, raw, formatArgs);
            }
            catch (FormatException exception)
            {
                Debug.LogError($"[Tooltips] Шаблон подсказки '{raw}' не сходится с подстановками: {exception.Message}");
                return raw;
            }
        }
    }
}
