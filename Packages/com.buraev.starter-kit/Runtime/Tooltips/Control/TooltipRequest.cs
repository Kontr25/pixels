using UnityEngine;

namespace StarterKit.Tooltips
{
    /// <summary>
    /// Неизменяемое описание одного запроса на показ подсказки: кто запросил, что показать и у какого якоря.
    /// </summary>
    public sealed class TooltipRequest
    {
        /// <summary>
        /// Собирает запрос на показ подсказки из каталога по идентификатору.
        /// </summary>
        public TooltipRequest(
            object owner,
            string tooltipId,
            RectTransform anchor,
            TooltipPlacement placement,
            object[] formatArgs)
        {
            Owner = owner;
            TooltipId = tooltipId;
            Anchor = anchor;
            Placement = placement;
            FormatArgs = formatArgs;
        }

        /// <summary>
        /// Собирает запрос на прямой показ динамических данных в окне указанного каталога.
        /// </summary>
        public TooltipRequest(
            object owner,
            TooltipCatalog directCatalog,
            object directData,
            RectTransform anchor,
            TooltipPlacement placement)
        {
            Owner = owner;
            DirectCatalog = directCatalog;
            DirectData = directData;
            Anchor = anchor;
            Placement = placement;
        }

        /// <summary>
        /// Владелец запроса: закрыть этот показ по <see cref="TooltipController.Hide"/> может только он.
        /// </summary>
        public object Owner { get; }

        /// <summary>
        /// Идентификатор записи в каталоге или пусто при прямом показе данных.
        /// </summary>
        public string TooltipId { get; }

        /// <summary>
        /// Прямоугольник элемента, рядом с которым появляется окно подсказки.
        /// </summary>
        public RectTransform Anchor { get; }

        /// <summary>
        /// Предпочтительная сторона появления окна подсказки.
        /// </summary>
        public TooltipPlacement Placement { get; }

        /// <summary>
        /// Необязательные параметры подстановки в шаблон текста.
        /// </summary>
        public object[] FormatArgs { get; }

        /// <summary>
        /// Каталог для прямого показа динамических данных или пусто при показе по идентификатору.
        /// </summary>
        public TooltipCatalog DirectCatalog { get; }

        /// <summary>
        /// Готовые динамические данные представления или пусто при показе по идентификатору.
        /// </summary>
        public object DirectData { get; }

        /// <summary>
        /// Идёт ли прямой показ готовых данных мимо поиска по идентификатору.
        /// </summary>
        public bool IsDirect => DirectCatalog != null;
    }
}
