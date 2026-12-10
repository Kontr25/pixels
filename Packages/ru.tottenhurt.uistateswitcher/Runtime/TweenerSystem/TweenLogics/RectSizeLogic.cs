using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using Vortex.Tools.UI.TweenerSystem;

namespace Vortex.Tools.UI.TweenerSystem.TweenLogics
{
    /// <summary>
    /// Логика твинера: ведёт ширину и высоту RectTransform'ов от размера в начальной точке к размеру в конечной.
    /// Меняется настоящий размер, поэтому дочерние элементы, растянутые якорями, пересчитываются сами.
    /// Объект не включает и не выключает: видимостью распоряжается switcher.
    /// </summary>
    [Serializable]
    [MovedFrom(false, "BattleMiniGame.UI", "BattleMiniGame.UI", "RectSizeLogic")]
    public sealed class RectSizeLogic : TweenLogic
    {
        /// <summary>
        /// Какие стороны меняет твинер.
        /// </summary>
        private enum SizeMode
        {
            /// <summary>
            /// И ширина, и высота.
            /// </summary>
            Both = 0,

            /// <summary>
            /// Только ширина.
            /// </summary>
            X = 1,

            /// <summary>
            /// Только высота.
            /// </summary>
            Y = 2
        }

        /// <summary>
        /// Стороны, которые меняются; по остальным размер остаётся как есть.
        /// </summary>
        [Tooltip("Какие стороны меняет твинер")]
        [SerializeField] private SizeMode _mode = SizeMode.Both;

        /// <summary>
        /// Размер в начальной точке анимации.
        /// </summary>
        [Tooltip("Размер в начальной точке — свёрнуто")]
        [SerializeField] private Vector2 _startSize;

        /// <summary>
        /// Размер в конечной точке анимации.
        /// </summary>
        [Tooltip("Размер в конечной точке — развёрнуто")]
        [SerializeField] private Vector2 _endSize;

        /// <summary>
        /// Кому менять размер.
        /// </summary>
        [Tooltip("Кому менять размер")]
        [SerializeField] private RectTransform[] _rects = new RectTransform[0];

        /// <summary>
        /// Ставит размер по доле анимации. Доля берётся за пределами отрезка тоже — кривая с отскоком работает.
        /// </summary>
        protected override void SetValue(float value)
        {
            var size = Vector2.LerpUnclamped(_startSize, _endSize, value);

            foreach (var rect in _rects)
            {
                if (_mode != SizeMode.Y)
                    rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size.x);

                if (_mode != SizeMode.X)
                    rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.y);
            }
        }

        /// <summary>
        /// Показ объекта на краю анимации. Размер видимостью не распоряжается, поэтому ничего не делает.
        /// </summary>
        protected override void SwitchOn()
        {
        }

        /// <summary>
        /// Скрытие объекта на краю анимации. Размер видимостью не распоряжается, поэтому ничего не делает.
        /// </summary>
        protected override void SwitchOff()
        {
        }
    }
}
