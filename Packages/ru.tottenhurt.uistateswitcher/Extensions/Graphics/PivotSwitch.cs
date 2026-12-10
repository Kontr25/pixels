using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Vortex.Tools.UI.StateSwitcher.Spine
{
    /// <summary>
    /// Элемент состояния switcher'а: при входе в состояние задаёт элементам интерфейса опорную точку (Pivot),
    /// как поле Pivot инспектора: положение якоря не меняется, поэтому прямоугольник сдвигается вокруг новой точки.
    /// При выходе ничего не делает — опорная точка держится, пока другое состояние не задаст свою.
    /// </summary>
    [Serializable]
    public class PivotSwitch : StateItem
    {
        /// <summary>
        /// Опорная точка: доли ширины и высоты от левого нижнего угла.
        /// </summary>
        [SerializeField] [HorizontalGroup("h1")] [LabelText("Pivot")]
        private Vector2 _pivot = new Vector2(0.5f, 0.5f);

        /// <summary>
        /// Элементы, которым задаётся опорная точка.
        /// </summary>
        [SerializeField] [LabelText("Объекты")]
        private RectTransform[] _targets = Array.Empty<RectTransform>();

        /// <summary>
        /// Задаёт опорную точку всем элементам.
        /// </summary>
        public override void Set()
        {
            for (var index = 0; index < _targets.Length; index++)
            {
                var target = _targets[index];

                if (target == null)
                    throw new InvalidOperationException($"Switch Pivot: объект №{index + 1} не задан.");

                target.pivot = _pivot;
            }
        }

        /// <summary>
        /// Выход из состояния опорную точку не трогает.
        /// </summary>
        public override void DefaultState()
        {
        }

#if UNITY_EDITOR
        /// <summary>
        /// Название пункта в списке элементов switcher'а.
        /// </summary>
        public override string DropDownItemName => "Switch Pivot";

        /// <summary>
        /// Раздел списка элементов switcher'а.
        /// </summary>
        public override string DropDownGroupName => "Graphics";

        /// <summary>
        /// Копия элемента для дублирования состояния.
        /// </summary>
        public override StateItem Clone()
        {
            return new PivotSwitch
            {
                _pivot = _pivot,
                _targets = (RectTransform[])_targets.Clone()
            };
        }

        /// <summary>
        /// Берёт опорную точку у первого объекта, как она стоит сейчас.
        /// </summary>
        [ShowIf("@_targets != null && _targets.Length > 0")]
        [Button("Get from...")]
        [GUIColor("@Color.green")]
        [HorizontalGroup("h1")]
        private void SetCurrent()
        {
            if (_targets.Length > 0 && _targets[0] != null)
                _pivot = _targets[0].pivot;
        }
#endif
    }
}
