using UnityEngine;
using UnityEngine.EventSystems;

namespace StarterKit.Tooltips
{
    /// <summary>
    /// Триггер подсказки: отдельный компонент на любой кнопке или иконке интерфейса с Raycast Target.
    /// Передаёт в <see cref="TooltipController"/> идентификатор подсказки и свой прямоугольник при наведении,
    /// а при уходе мыши, выключении или уничтожении объекта гасит свою подсказку.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        /// <summary>
        /// Идентификатор подсказки из каталога. Пусто — подсказка не показывается.
        /// </summary>
        [SerializeField, Tooltip("Идентификатор подсказки из каталога. Пусто — подсказка не показывается.")]
        private string _tooltipId;

        /// <summary>
        /// Предпочтительная сторона появления окна подсказки относительно этого элемента.
        /// </summary>
        [SerializeField, Tooltip("Предпочтительная сторона показа подсказки. Auto — выбирается автоматически.")]
        private TooltipPlacement _placement = TooltipPlacement.Auto;

        /// <summary>
        /// Находится ли курсор над элементом сейчас.
        /// </summary>
        private bool _isHovered;

        /// <summary>
        /// Необязательные параметры подстановки, передаваемые каталогу подсказок при показе.
        /// </summary>
        private object[] _formatArgs;

        /// <summary>
        /// Текущий идентификатор подсказки.
        /// </summary>
        public string TooltipId => _tooltipId;

        /// <summary>
        /// Предпочтительная сторона показа подсказки.
        /// </summary>
        public TooltipPlacement Placement => _placement;

        /// <summary>
        /// Меняет идентификатор подсказки в рантайме (например, для переиспользуемых слотов).
        /// Если курсор уже наведён, подсказка сразу обновляется или скрывается.
        /// </summary>
        public void SetTooltip(string tooltipId)
        {
            SetTooltip(tooltipId, null);
        }

        /// <summary>
        /// Меняет идентификатор подсказки и параметры подстановки в рантайме.
        /// Если курсор уже наведён, подсказка сразу обновляется или скрывается.
        /// </summary>
        public void SetTooltip(string tooltipId, params object[] formatArgs)
        {
            _tooltipId = tooltipId;
            _formatArgs = formatArgs;

            if (!_isHovered)
                return;

            if (string.IsNullOrEmpty(_tooltipId))
                TooltipController.Hide(this);
            else
                TooltipController.Show(this, _tooltipId, (RectTransform)transform, _placement, _formatArgs);
        }

        /// <summary>
        /// Убирает подсказку у этого триггера и скрывает её, если она открыта.
        /// </summary>
        public void ClearTooltip()
        {
            SetTooltip(string.Empty, null);
        }

        /// <summary>
        /// Курсор зашёл на элемент: запрашивает показ подсказки, если задан идентификатор.
        /// </summary>
        public void OnPointerEnter(PointerEventData eventData)
        {
            _isHovered = true;

            if (!string.IsNullOrEmpty(_tooltipId))
                TooltipController.Show(this, _tooltipId, (RectTransform)transform, _placement, _formatArgs);
        }

        /// <summary>
        /// Курсор ушёл с элемента: просит скрыть свою подсказку.
        /// </summary>
        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            TooltipController.Hide(this);
        }

        /// <summary>
        /// Объект выключили: забывает наведение и скрывает свою подсказку, чтобы она не зависла на экране.
        /// </summary>
        private void OnDisable()
        {
            _isHovered = false;
            TooltipController.Hide(this);
        }

        /// <summary>
        /// Объект уничтожают: скрывает свою подсказку.
        /// </summary>
        private void OnDestroy()
        {
            _isHovered = false;
            TooltipController.Hide(this);
        }
    }
}
