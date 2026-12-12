using NUnit.Framework;
using UnityEngine;

namespace StarterKit.Tooltips.Tests
{
    /// <summary>
    /// Проверяет <see cref="TooltipPositioner"/>: размещение со всех сторон, автопереворот у края
    /// и зажатие окна подсказки внутри границ канваса с отступами.
    /// </summary>
    public sealed class TooltipPositionerTests
    {
        /// <summary>
        /// Эталонный канвас 1920x1080 с центром в (0, 0).
        /// </summary>
        private static readonly Rect Canvas = Rect.MinMaxRect(-960f, -540f, 960f, 540f);

        /// <summary>
        /// Отступы от краёв экрана.
        /// </summary>
        private static readonly Vector2 Padding = new Vector2(16f, 16f);

        /// <summary>
        /// В центре экрана Auto ставит окно сверху от якоря с точным отступом.
        /// </summary>
        [Test]
        public void Positioner_AutoInCenter_PlacesAboveAnchor()
        {
            var anchor = Rect.MinMaxRect(-50f, -25f, 50f, 25f);
            var size = new Vector2(200f, 100f);

            var center = TooltipPositioner.CalculateCenterPosition(
                Canvas, anchor, size, TooltipPlacement.Auto, 10f, Padding);

            Assert.AreEqual(0f, center.x, 0.01f);
            Assert.AreEqual(25f + 10f + 50f, center.y, 0.01f);
        }

        /// <summary>
        /// У верхнего края экрана Top автоматически переворачивается вниз.
        /// </summary>
        [Test]
        public void Positioner_TopNearTopEdge_FlipsToBottom()
        {
            var anchor = Rect.MinMaxRect(-50f, 470f, 50f, 520f);
            var size = new Vector2(200f, 100f);

            var center = TooltipPositioner.CalculateCenterPosition(
                Canvas, anchor, size, TooltipPlacement.Top, 10f, Padding);

            Assert.AreEqual(0f, center.x, 0.01f);
            Assert.AreEqual(470f - 10f - 50f, center.y, 0.01f);
        }

        /// <summary>
        /// У правого края экрана Right переворачивается влево.
        /// </summary>
        [Test]
        public void Positioner_RightNearRightEdge_FlipsToLeft()
        {
            var anchor = Rect.MinMaxRect(860f, -25f, 940f, 25f);
            var size = new Vector2(200f, 100f);

            var center = TooltipPositioner.CalculateCenterPosition(
                Canvas, anchor, size, TooltipPlacement.Right, 10f, Padding);

            Assert.AreEqual(860f - 10f - 100f, center.x, 0.01f);
            Assert.AreEqual(0f, center.y, 0.01f);
        }

        /// <summary>
        /// Широкая подсказка у правого угла зажимается внутри границ канваса с учётом ScreenPadding.
        /// </summary>
        [Test]
        public void Positioner_NearCorner_ClampsInsideSafeBounds()
        {
            var anchor = Rect.MinMaxRect(880f, -50f, 950f, 0f);
            var size = new Vector2(300f, 120f);

            var center = TooltipPositioner.CalculateCenterPosition(
                Canvas, anchor, size, TooltipPlacement.Top, 8f, Padding);

            var maxRight = center.x + size.x * 0.5f;
            var maxTop = center.y + size.y * 0.5f;
            Assert.LessOrEqual(maxRight, Canvas.xMax - Padding.x + 0.01f);
            Assert.LessOrEqual(maxTop, Canvas.yMax - Padding.y + 0.01f);
        }
    }
}
