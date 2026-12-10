using System.Collections.Generic;
using UnityEngine;

namespace StarterKit.UI
{
    /// <summary>
    /// Окна на экране, которые слушают Escape, и выбор верхнего из них. Верхнее — то, что игрок видит сверху:
    /// холст поверх экрана выше холста у камеры, затем выше камера с большей глубиной, слой сортировки и порядок
    /// холста; на одном холсте выше то, что ниже в иерархии; при полном равенстве — открытое позже. Нажатие и
    /// отпускание Escape приносит единственный слушатель клавиши; щелчок достаётся окну, только если между нажатием
    /// и отпусканием верхнее окно не сменилось. При входе в Play Mode список пуст и без перезагрузки домена.
    /// </summary>
    public static class EscapeLayers
    {
        /// <summary>
        /// Окна на экране в порядке появления: позднее — дальше.
        /// </summary>
        private static readonly List<EscapeLayer> Layers = new List<EscapeLayer>();

        /// <summary>
        /// Окно, получившее нажатие Escape и ждущее отпускания. Пусто, если нажатия нет.
        /// </summary>
        private static EscapeLayer _pressed;

        /// <summary>
        /// Взято ли нажатие Escape окном: отпускание тогда тоже принадлежит окнам, даже если окно уже ушло.
        /// </summary>
        private static bool _pressTaken;

        /// <summary>
        /// Escape нажат: верхнее окно получает нажатие. Окон нет — ложь, нажатие не взято.
        /// </summary>
        public static bool Press()
        {
            if (_pressTaken)
                return true;

            var top = FindTop();

            if (top == null)
                return false;

            _pressTaken = true;
            _pressed = top;
            top.Press();
            return true;
        }

        /// <summary>
        /// Escape отпущен: окно, взявшее нажатие, получает щелчок, если оно всё ещё верхнее; иначе нажатие
        /// сбрасывается. Ложь — нажатие окнам не принадлежало.
        /// </summary>
        public static bool Release()
        {
            if (!_pressTaken)
                return false;

            var pressed = _pressed;
            _pressTaken = false;
            _pressed = null;

            if (pressed == null || !Layers.Contains(pressed))
                return true;

            if (FindTop() == pressed)
                pressed.Release();
            else
                pressed.Abort();

            return true;
        }

        /// <summary>
        /// Отменяет взятое нажатие без щелчка: Escape сейчас ничего не должен делать.
        /// </summary>
        public static void Abort()
        {
            var pressed = _pressed;
            _pressTaken = false;
            _pressed = null;

            if (pressed != null && Layers.Contains(pressed))
                pressed.Abort();
        }

        /// <summary>
        /// Ставит окно в список, если его там нет.
        /// </summary>
        internal static void Add(EscapeLayer layer)
        {
            if (!Layers.Contains(layer))
                Layers.Add(layer);
        }

        /// <summary>
        /// Убирает окно из списка.
        /// </summary>
        internal static void Remove(EscapeLayer layer)
        {
            Layers.Remove(layer);
        }

        /// <summary>
        /// Верхнее на экране окно или пусто, если окон нет.
        /// </summary>
        private static EscapeLayer FindTop()
        {
            EscapeLayer top = null;

            for (var index = 0; index < Layers.Count; index++)
            {
                var layer = Layers[index];

                if (layer == null)
                    continue;

                if (top == null || !IsBelow(layer, top))
                    top = layer;
            }

            return top;
        }

        /// <summary>
        /// Лежит ли окно <paramref name="layer"/> на экране ниже окна <paramref name="other"/>, открытого раньше.
        /// Равенство по экрану решается в пользу открытого позже, то есть <paramref name="layer"/>.
        /// </summary>
        private static bool IsBelow(EscapeLayer layer, EscapeLayer other)
        {
            var canvas = SortingCanvasOf(layer.transform);
            var otherCanvas = SortingCanvasOf(other.transform);

            if (canvas == null || otherCanvas == null)
                return false;

            if (canvas == otherCanvas)
                return CompareHierarchy(canvas.transform, layer.transform, other.transform) < 0;

            return CompareCanvases(canvas, otherCanvas) < 0;
        }

        /// <summary>
        /// Холст, по которому сортируется объект: ближайший вверх с собственной сортировкой или корневой.
        /// Пусто, если объект не под холстом.
        /// </summary>
        private static Canvas SortingCanvasOf(Transform transform)
        {
            var canvas = transform.GetComponentInParent<Canvas>();

            while (canvas != null && !canvas.isRootCanvas && !canvas.overrideSorting)
            {
                var parent = canvas.transform.parent;
                canvas = parent != null ? parent.GetComponentInParent<Canvas>() : null;
            }

            return canvas;
        }

        /// <summary>
        /// Порядок двух разных холстов на экране: меньше нуля — первый ниже, ноль — не различить.
        /// </summary>
        private static int CompareCanvases(Canvas canvas, Canvas other)
        {
            var overlay = IsOverlay(canvas);
            var otherOverlay = IsOverlay(other);

            if (overlay != otherOverlay)
                return overlay ? 1 : -1;

            if (!overlay)
            {
                var depth = canvas.rootCanvas.worldCamera.depth.CompareTo(other.rootCanvas.worldCamera.depth);

                if (depth != 0)
                    return depth;
            }

            var sortingLayer = canvas.sortingLayerID == other.sortingLayerID
                ? 0
                : SortingLayer.GetLayerValueFromID(canvas.sortingLayerID)
                    .CompareTo(SortingLayer.GetLayerValueFromID(other.sortingLayerID));

            return sortingLayer != 0 ? sortingLayer : canvas.sortingOrder.CompareTo(other.sortingOrder);
        }

        /// <summary>
        /// Рисуется ли холст поверх экрана: режим «поверх экрана» или камера не задана.
        /// </summary>
        private static bool IsOverlay(Canvas canvas)
        {
            var root = canvas.rootCanvas;
            return root.renderMode == RenderMode.ScreenSpaceOverlay || root.worldCamera == null;
        }

        /// <summary>
        /// Порядок двух объектов под одним холстом: меньше нуля — первый рисуется раньше, то есть ниже.
        /// Потомок рисуется после предка.
        /// </summary>
        private static int CompareHierarchy(Transform root, Transform first, Transform second)
        {
            var firstPath = PathOf(root, first);
            var secondPath = PathOf(root, second);
            var length = Mathf.Min(firstPath.Count, secondPath.Count);

            for (var index = 0; index < length; index++)
                if (firstPath[index] != secondPath[index])
                    return firstPath[index].CompareTo(secondPath[index]);

            return firstPath.Count.CompareTo(secondPath.Count);
        }

        /// <summary>
        /// Номера среди братьев от холста вниз до объекта.
        /// </summary>
        private static List<int> PathOf(Transform root, Transform target)
        {
            var path = new List<int>();

            for (var current = target; current != null && current != root; current = current.parent)
                path.Add(current.GetSiblingIndex());

            path.Reverse();
            return path;
        }

        /// <summary>
        /// Забывает окна и нажатие прошлого запуска при входе в Play Mode, даже без перезагрузки домена.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ForgetPreviousRun()
        {
            Layers.Clear();
            _pressed = null;
            _pressTaken = false;
        }
    }
}
