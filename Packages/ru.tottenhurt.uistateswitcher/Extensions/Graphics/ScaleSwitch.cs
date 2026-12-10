using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Vortex.Tools.UI.StateSwitcher.Spine
{
    /// <summary>
    /// Элемент состояния switcher'а: при входе в состояние задаёт объектам масштаб — например, отражает фон
    /// зеркально масштабом −1 по X. При выходе ничего не делает — масштаб держится, пока другое состояние
    /// не задаст свой.
    /// </summary>
    [Serializable]
    public class ScaleSwitch : StateItem
    {
        /// <summary>
        /// Масштаб.
        /// </summary>
        [SerializeField] [HorizontalGroup("h1")] [LabelText("Scale")]
        private Vector3 _scale = Vector3.one;

        /// <summary>
        /// Объекты, которым задаётся масштаб.
        /// </summary>
        [SerializeField] [LabelText("Объекты")]
        private Transform[] _targets = Array.Empty<Transform>();

        /// <summary>
        /// Задаёт масштаб всем объектам.
        /// </summary>
        public override void Set()
        {
            for (var index = 0; index < _targets.Length; index++)
            {
                var target = _targets[index];

                if (target == null)
                    throw new InvalidOperationException($"Switch Scale: объект №{index + 1} не задан.");

                target.localScale = _scale;
            }
        }

        /// <summary>
        /// Выход из состояния масштаб не трогает.
        /// </summary>
        public override void DefaultState()
        {
        }

#if UNITY_EDITOR
        /// <summary>
        /// Название пункта в списке элементов switcher'а.
        /// </summary>
        public override string DropDownItemName => "Switch Scale";

        /// <summary>
        /// Раздел списка элементов switcher'а.
        /// </summary>
        public override string DropDownGroupName => "Graphics";

        /// <summary>
        /// Копия элемента для дублирования состояния.
        /// </summary>
        public override StateItem Clone()
        {
            return new ScaleSwitch
            {
                _scale = _scale,
                _targets = (Transform[])_targets.Clone()
            };
        }

        /// <summary>
        /// Берёт масштаб у первого объекта, как он стоит сейчас.
        /// </summary>
        [ShowIf("@_targets != null && _targets.Length > 0")]
        [Button("Get from...")]
        [GUIColor("@Color.green")]
        [HorizontalGroup("h1")]
        private void SetCurrent()
        {
            if (_targets.Length > 0 && _targets[0] != null)
                _scale = _targets[0].localScale;
        }
#endif
    }
}
