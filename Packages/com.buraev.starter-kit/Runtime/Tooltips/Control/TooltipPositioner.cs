using UnityEngine;

namespace StarterKit.Tooltips
{
    /// <summary>
    /// Чистый расчёт позиции окна подсказки относительно якоря в локальных координатах канваса:
    /// выбирает сторону, переворачивает при нехватке места и зажимает окно в границах экрана.
    /// </summary>
    public static class TooltipPositioner
    {
        /// <summary>
        /// Число углов прямоугольника при чтении мировых координат.
        /// </summary>
        private const int RectCornerCount = 4;

        /// <summary>
        /// Вычисляет локальный центр окна подсказки внутри <paramref name="canvasRect"/>.
        /// </summary>
        public static Vector2 CalculateCenterPosition(
            Rect canvasRect,
            Rect anchorRect,
            Vector2 tooltipSize,
            TooltipPlacement placement,
            float anchorOffset,
            Vector2 screenPadding)
        {
            var safeRect = ShrinkRect(canvasRect, screenPadding);
            var side = ResolveSide(safeRect, anchorRect, tooltipSize, placement, anchorOffset);
            var center = RawCenterForSide(anchorRect, tooltipSize, side, anchorOffset);
            return ClampCenter(center, tooltipSize, safeRect);
        }

        /// <summary>
        /// Переводит прямоугольник <paramref name="target"/> в локальное пространство <paramref name="relativeTo"/>.
        /// </summary>
        public static Rect GetLocalRect(RectTransform target, RectTransform relativeTo, Vector3[] cornersBuffer)
        {
            target.GetWorldCorners(cornersBuffer);

            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);

            for (var index = 0; index < RectCornerCount; index++)
            {
                var local = relativeTo.InverseTransformPoint(cornersBuffer[index]);

                if (local.x < min.x)
                    min.x = local.x;
                if (local.y < min.y)
                    min.y = local.y;
                if (local.x > max.x)
                    max.x = local.x;
                if (local.y > max.y)
                    max.y = local.y;
            }

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>
        /// Выбирает итоговую сторону показа с учётом доступного места и автопереворота.
        /// </summary>
        private static TooltipPlacement ResolveSide(
            Rect safeRect,
            Rect anchorRect,
            Vector2 tooltipSize,
            TooltipPlacement placement,
            float anchorOffset)
        {
            var topSpace = safeRect.yMax - anchorRect.yMax - anchorOffset;
            var bottomSpace = anchorRect.yMin - safeRect.yMin - anchorOffset;
            var rightSpace = safeRect.xMax - anchorRect.xMax - anchorOffset;
            var leftSpace = anchorRect.xMin - safeRect.xMin - anchorOffset;

            switch (placement)
            {
                case TooltipPlacement.Top:
                    return topSpace >= tooltipSize.y || topSpace >= bottomSpace
                        ? TooltipPlacement.Top
                        : TooltipPlacement.Bottom;
                case TooltipPlacement.Bottom:
                    return bottomSpace >= tooltipSize.y || bottomSpace >= topSpace
                        ? TooltipPlacement.Bottom
                        : TooltipPlacement.Top;
                case TooltipPlacement.Right:
                    return rightSpace >= tooltipSize.x || rightSpace >= leftSpace
                        ? TooltipPlacement.Right
                        : TooltipPlacement.Left;
                case TooltipPlacement.Left:
                    return leftSpace >= tooltipSize.x || leftSpace >= rightSpace
                        ? TooltipPlacement.Left
                        : TooltipPlacement.Right;
                default:
                    return ResolveAutoSide(tooltipSize, topSpace, bottomSpace, rightSpace, leftSpace);
            }
        }

        /// <summary>
        /// Подбирает первую подходящую сторону по порядку Top → Bottom → Right → Left,
        /// либо сторону с наибольшим запасом, если окно не помещается полностью нигде.
        /// </summary>
        private static TooltipPlacement ResolveAutoSide(
            Vector2 tooltipSize,
            float topSpace,
            float bottomSpace,
            float rightSpace,
            float leftSpace)
        {
            if (topSpace >= tooltipSize.y)
                return TooltipPlacement.Top;
            if (bottomSpace >= tooltipSize.y)
                return TooltipPlacement.Bottom;
            if (rightSpace >= tooltipSize.x)
                return TooltipPlacement.Right;
            if (leftSpace >= tooltipSize.x)
                return TooltipPlacement.Left;

            var bestSide = TooltipPlacement.Top;
            var bestMargin = topSpace - tooltipSize.y;

            var bottomMargin = bottomSpace - tooltipSize.y;
            if (bottomMargin > bestMargin)
            {
                bestMargin = bottomMargin;
                bestSide = TooltipPlacement.Bottom;
            }

            var rightMargin = rightSpace - tooltipSize.x;
            if (rightMargin > bestMargin)
            {
                bestMargin = rightMargin;
                bestSide = TooltipPlacement.Right;
            }

            var leftMargin = leftSpace - tooltipSize.x;
            if (leftMargin > bestMargin)
                bestSide = TooltipPlacement.Left;

            return bestSide;
        }

        /// <summary>
        /// Вычисляет не зажатый центр окна подсказки с указанной стороны от якоря.
        /// </summary>
        private static Vector2 RawCenterForSide(
            Rect anchorRect,
            Vector2 tooltipSize,
            TooltipPlacement side,
            float anchorOffset)
        {
            var anchorCenter = anchorRect.center;
            var halfWidth = tooltipSize.x * 0.5f;
            var halfHeight = tooltipSize.y * 0.5f;

            switch (side)
            {
                case TooltipPlacement.Bottom:
                    return new Vector2(anchorCenter.x, anchorRect.yMin - anchorOffset - halfHeight);
                case TooltipPlacement.Left:
                    return new Vector2(anchorRect.xMin - anchorOffset - halfWidth, anchorCenter.y);
                case TooltipPlacement.Right:
                    return new Vector2(anchorRect.xMax + anchorOffset + halfWidth, anchorCenter.y);
                default:
                    return new Vector2(anchorCenter.x, anchorRect.yMax + anchorOffset + halfHeight);
            }
        }

        /// <summary>
        /// Ужимает прямоугольник канваса на заданные отступы от краёв.
        /// </summary>
        private static Rect ShrinkRect(Rect rect, Vector2 padding)
        {
            var padX = Mathf.Max(0f, padding.x);
            var padY = Mathf.Max(0f, padding.y);
            var xMin = rect.xMin + padX;
            var xMax = rect.xMax - padX;
            var yMin = rect.yMin + padY;
            var yMax = rect.yMax - padY;

            if (xMin > xMax)
            {
                var midX = rect.center.x;
                xMin = midX;
                xMax = midX;
            }

            if (yMin > yMax)
            {
                var midY = rect.center.y;
                yMin = midY;
                yMax = midY;
            }

            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        /// <summary>
        /// Зажимает центр окна подсказки так, чтобы окно оставалось внутри безопасной области канваса.
        /// </summary>
        private static Vector2 ClampCenter(Vector2 center, Vector2 tooltipSize, Rect safeRect)
        {
            var halfWidth = tooltipSize.x * 0.5f;
            var halfHeight = tooltipSize.y * 0.5f;

            var minX = safeRect.xMin + halfWidth;
            var maxX = safeRect.xMax - halfWidth;
            var clampedX = minX <= maxX ? Mathf.Clamp(center.x, minX, maxX) : safeRect.center.x;

            var minY = safeRect.yMin + halfHeight;
            var maxY = safeRect.yMax - halfHeight;
            var clampedY = minY <= maxY ? Mathf.Clamp(center.y, minY, maxY) : safeRect.center.y;

            return new Vector2(clampedX, clampedY);
        }
    }
}
