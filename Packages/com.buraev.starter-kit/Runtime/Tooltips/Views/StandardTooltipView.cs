using StarterKit.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Vortex.Tools.UI.Attributes;
using Vortex.Tools.UI.StateSwitcher;

namespace StarterKit.Tooltips
{
    /// <summary>
    /// Стандартное окно подсказки: основной текст и необязательные заголовок с иконкой.
    /// При отсутствии заголовка или иконки скрывает соответствующий блок через <see cref="UIStateSwitcher"/>.
    /// </summary>
    public sealed class StandardTooltipView : TooltipView<StandardTooltipData>
    {
        /// <summary>
        /// Текст заголовка подсказки.
        /// </summary>
        [SerializeField, Tooltip("Текстовое поле заголовка.")]
        private TMP_Text _title;

        /// <summary>
        /// Основной текст подсказки.
        /// </summary>
        [SerializeField, Tooltip("Текстовое поле основного текста.")]
        private TMP_Text _body;

        /// <summary>
        /// Картинка иконки подсказки.
        /// </summary>
        [SerializeField, Tooltip("Картинка иконки подсказки.")]
        private Image _icon;

        /// <summary>
        /// Переключатель видимости блока заголовка.
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField, Tooltip("Переключатель видимости заголовка (Hidden / Visible).")]
        private UIStateSwitcher _titleSwitcher;

        /// <summary>
        /// Переключатель видимости блока иконки.
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField, Tooltip("Переключатель видимости иконки (Hidden / Visible).")]
        private UIStateSwitcher _iconSwitcher;

        /// <summary>
        /// Заполняет текст, заголовок и иконку; пустые заголовок и иконка скрываются переключателями.
        /// </summary>
        public override void Bind(StandardTooltipData data)
        {
            _body.text = data.Text;
            _title.text = data.HasTitle ? data.Title : string.Empty;
            _titleSwitcher.Set(data.HasTitle ? VisibilityState.Visible : VisibilityState.Hidden);
            _icon.sprite = data.Icon;
            _iconSwitcher.Set(data.HasIcon ? VisibilityState.Visible : VisibilityState.Hidden);
        }
    }
}
