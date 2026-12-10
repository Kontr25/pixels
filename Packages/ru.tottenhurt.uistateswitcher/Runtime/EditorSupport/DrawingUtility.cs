#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Vortex.Tools.EditorSupport.Elements
{
    /// <summary>
    /// Мелкие помощники отрисовки инспектора.
    /// Из одноимённого класса Vortex Framework перенесено только то,
    /// чем реально пользуется <c>StateSwitcherDrawer</c>.
    /// </summary>
    public static class DrawingUtility
    {
        /// <summary>
        /// Рамка вокруг прямоугольника. <paramref name="raise"/> меняет местами цвета
        /// «света» и «тени», давая эффект выпуклости/вдавленности.
        /// </summary>
        public static void DrawBoxBorder(Rect r, Color c, Color? c2 = null, bool raise = true,
            bool drawTop = true, bool drawBottom = true, bool drawLeft = true, bool drawRight = true)
        {
            c2 ??= c;
            if (drawTop) EditorGUI.DrawRect(new Rect(r.x, r.y, r.width, 1f), raise ? c2.Value : c);
            if (drawBottom) EditorGUI.DrawRect(new Rect(r.x, r.yMax - 1f, r.width, 1f), raise ? c : c2.Value);
            if (drawLeft) EditorGUI.DrawRect(new Rect(r.x, r.y, 1f, r.height), raise ? c2.Value : c);
            if (drawRight) EditorGUI.DrawRect(new Rect(r.xMax - 1f, r.y, 1f, r.height), raise ? c : c2.Value);
        }
    }
}
#endif
