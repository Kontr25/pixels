using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Vortex.Tools.UI.StateSwitcher.Spine
{
    /// <summary>
    /// Элемент состояния switcher'а: при входе в состояние задаёт элементам интерфейса ширину и высоту.
    /// Размер ставится от текущих якорей, как поля Width и Height инспектора. При выходе ничего не делает —
    /// размер держится, пока другое состояние не задаст свой.
    /// </summary>
    [Serializable]
    public class SizeSwitch : StateItem
    {
        /// <summary>
        /// Ширина и высота.
        /// </summary>
        [SerializeField] [HorizontalGroup("h1")] [LabelText("Width / Height")]
        private Vector2 _size;

        /// <summary>
        /// Элементы, которым задаётся размер.
        /// </summary>
        [SerializeField] [LabelText("Объекты")]
        private RectTransform[] _targets = Array.Empty<RectTransform>();

        /// <summary>
        /// Задаёт размер всем элементам.
        /// </summary>
        public override void Set()
        {
            for (var index = 0; index < _targets.Length; index++)
            {
                var target = _targets[index];

                if (target == null)
                    throw new InvalidOperationException($"Switch Size: объект №{index + 1} не задан.");

                target.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, _size.x);
                target.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, _size.y);
            }
        }

        /// <summary>
        /// Выход из состояния размер не трогает.
        /// </summary>
        public override void DefaultState()
        {
        }

#if UNITY_EDITOR
        /// <summary>
        /// Название пункта в списке элементов switcher'а.
        /// </summary>
        public override string DropDownItemName => "Switch Size";

        /// <summary>
        /// Раздел списка элементов switcher'а.
        /// </summary>
        public override string DropDownGroupName => "Graphics";

        /// <summary>
        /// Копия элемента для дублирования состояния.
        /// </summary>
        public override StateItem Clone()
        {
            return new SizeSwitch
            {
                _size = _size,
                _targets = (RectTransform[])_targets.Clone()
            };
        }

        /// <summary>
        /// Берёт размер у первого объекта, как он стоит сейчас.
        /// </summary>
        [ShowIf("@_targets != null && _targets.Length > 0")]
        [Button("Get from...")]
        [GUIColor("@Color.green")]
        [HorizontalGroup("h1")]
        private void SetCurrent()
        {
            if (_targets.Length > 0 && _targets[0] != null)
                _size = _targets[0].rect.size;
        }
#endif
    }
}
