using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Vortex.Tools.UI.StateSwitcher.Spine
{
    /// <summary>
    /// Элемент состояния switcher'а: включает компоненты в состоянии, где он стоит, и выключает при выходе из него —
    /// как «GameObjects Switch», только для компонентов: например, коллайдер бойца, который не должен ловить щелчок,
    /// пока бойца не видно. Понимает скрипты и 2D-коллайдеры (<see cref="Behaviour"/>), 3D-коллайдеры
    /// и рендереры; компонент, который нельзя выключить, — ошибка с его номером.
    /// </summary>
    [Serializable]
    public class ComponentsSwitch : StateItem
    {
        /// <summary>
        /// Компоненты, включённые в этом состоянии.
        /// </summary>
        [SerializeField] [LabelText("Компоненты")]
        private Component[] _targets = Array.Empty<Component>();

        /// <summary>
        /// Включает все компоненты.
        /// </summary>
        public override void Set()
        {
            SetEnabled(true);
        }

        /// <summary>
        /// Выключает все компоненты.
        /// </summary>
        public override void DefaultState()
        {
            SetEnabled(false);
        }

        /// <summary>
        /// Включает или выключает все компоненты.
        /// </summary>
        private void SetEnabled(bool value)
        {
            for (var index = 0; index < _targets.Length; index++)
            {
                var target = _targets[index];

                if (target == null)
                    throw new InvalidOperationException($"Switch Components: компонент №{index + 1} не задан.");

                SetEnabled(target, value, index);
            }
        }

        /// <summary>
        /// Включает или выключает один компонент по его виду.
        /// </summary>
        private static void SetEnabled(Component target, bool value, int index)
        {
            switch (target)
            {
                case Behaviour behaviour:
                    behaviour.enabled = value;
                    break;
                case Collider collider:
                    collider.enabled = value;
                    break;
                case Renderer renderer:
                    renderer.enabled = value;
                    break;
                default:
                    throw new InvalidOperationException(
                        $"Switch Components: компонент №{index + 1} ({target.GetType().Name}) нельзя выключить.");
            }
        }

#if UNITY_EDITOR
        /// <summary>
        /// Название пункта в списке элементов switcher'а.
        /// </summary>
        public override string DropDownItemName => "Components Switch";

        /// <summary>
        /// Раздел списка элементов switcher'а.
        /// </summary>
        public override string DropDownGroupName => "Objects";

        /// <summary>
        /// Копия элемента для дублирования состояния.
        /// </summary>
        public override StateItem Clone()
        {
            return new ComponentsSwitch
            {
                _targets = (Component[])_targets.Clone()
            };
        }
#endif
    }
}
