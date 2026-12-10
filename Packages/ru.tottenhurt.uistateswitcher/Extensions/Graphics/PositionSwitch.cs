using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Vortex.Tools.UI.StateSwitcher.Spine
{
    /// <summary>
    /// Элемент состояния switcher'а: при входе в состояние ставит объектам локальную позицию — как поле Position
    /// инспектора. При выходе ничего не делает — позиция держится, пока другое состояние не задаст свою.
    /// </summary>
    [Serializable]
    public class PositionSwitch : StateItem
    {
        /// <summary>
        /// Локальная позиция.
        /// </summary>
        [SerializeField] [HorizontalGroup("h1")] [LabelText("Position")]
        private Vector3 _position;

        /// <summary>
        /// Объекты, которым задаётся позиция.
        /// </summary>
        [SerializeField] [LabelText("Объекты")]
        private Transform[] _targets = Array.Empty<Transform>();

        /// <summary>
        /// Ставит позицию всем объектам.
        /// </summary>
        public override void Set()
        {
            for (var index = 0; index < _targets.Length; index++)
            {
                var target = _targets[index];

                if (target == null)
                    throw new InvalidOperationException($"Switch Position: объект №{index + 1} не задан.");

                target.localPosition = _position;
            }
        }

        /// <summary>
        /// Выход из состояния позицию не трогает.
        /// </summary>
        public override void DefaultState()
        {
        }

#if UNITY_EDITOR
        /// <summary>
        /// Название пункта в списке элементов switcher'а.
        /// </summary>
        public override string DropDownItemName => "Switch Position";

        /// <summary>
        /// Раздел списка элементов switcher'а.
        /// </summary>
        public override string DropDownGroupName => "Graphics";

        /// <summary>
        /// Копия элемента для дублирования состояния.
        /// </summary>
        public override StateItem Clone()
        {
            return new PositionSwitch
            {
                _position = _position,
                _targets = (Transform[])_targets.Clone()
            };
        }

        /// <summary>
        /// Берёт позицию у первого объекта, как он стоит сейчас.
        /// </summary>
        [ShowIf("@_targets != null && _targets.Length > 0")]
        [Button("Get from...")]
        [GUIColor("@Color.green")]
        [HorizontalGroup("h1")]
        private void SetCurrent()
        {
            if (_targets.Length > 0 && _targets[0] != null)
                _position = _targets[0].localPosition;
        }
#endif
    }
}
