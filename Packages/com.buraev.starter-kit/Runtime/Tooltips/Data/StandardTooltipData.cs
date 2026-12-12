using UnityEngine;

namespace StarterKit.Tooltips
{
    /// <summary>
    /// Готовые данные представления для стандартного окна подсказки: переведённые строки и иконка.
    /// </summary>
    public readonly struct StandardTooltipData
    {
        /// <summary>
        /// Собирает готовые данные для стандартного окна подсказки.
        /// </summary>
        public StandardTooltipData(string title, string text, Sprite icon)
        {
            Title = title ?? string.Empty;
            Text = text ?? string.Empty;
            Icon = icon;
        }

        /// <summary>
        /// Заголовок подсказки или пустая строка.
        /// </summary>
        public string Title { get; }

        /// <summary>
        /// Основной текст подсказки.
        /// </summary>
        public string Text { get; }

        /// <summary>
        /// Иконка подсказки или пусто.
        /// </summary>
        public Sprite Icon { get; }

        /// <summary>
        /// Есть ли заголовок для показа.
        /// </summary>
        public bool HasTitle => !string.IsNullOrEmpty(Title);

        /// <summary>
        /// Есть ли иконка для показа.
        /// </summary>
        public bool HasIcon => Icon != null;
    }
}
