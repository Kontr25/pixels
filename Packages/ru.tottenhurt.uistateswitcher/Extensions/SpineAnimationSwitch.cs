#if VORTEX_SPINE
using System;
using Sirenix.OdinInspector;
using Spine.Unity;
using UnityEngine;

namespace Vortex.Tools.UI.StateSwitcher.Spine
{
    /// <summary>
    /// Элемент состояния switcher'а: при входе в состояние включает анимацию Spine по имени.
    /// При выходе ничего не делает — анимация играет, пока другое состояние не включит свою.
    /// </summary>
    [Serializable]
    public class SpineAnimationSwitch : StateItem
    {
        /// <summary>
        /// Основная дорожка анимаций скелета.
        /// </summary>
        private const int MainTrack = 0;

        /// <summary>
        /// Скелет, которому включается анимация.
        /// </summary>
        [SerializeField] private SkeletonAnimation _skeleton;

        /// <summary>
        /// Имя анимации из данных скелета.
        /// </summary>
        [SerializeField] [ValueDropdown("$GetAnimationNames")]
        private string _animationName;

        /// <summary>
        /// Крутить анимацию по кругу.
        /// </summary>
        [SerializeField] private bool _loop = true;

        /// <summary>
        /// Включает выбранную анимацию на основной дорожке; переход сглаживается по настройке смешивания скелета.
        /// </summary>
        public override void Set()
        {
            if (_skeleton == null)
                throw new InvalidOperationException("Switch Spine Animation: не задан скелет.");

            var state = _skeleton.AnimationState;
            if (state == null)
                throw new InvalidOperationException(
                    $"Switch Spine Animation: у скелета '{_skeleton.name}' не задан или не читается Skeleton Data Asset.");

            if (state.Data.SkeletonData.FindAnimation(_animationName) == null)
                throw new InvalidOperationException(
                    $"Switch Spine Animation: у скелета '{_skeleton.name}' нет анимации '{_animationName}'.");

            state.SetAnimation(MainTrack, _animationName, _loop);
        }

        /// <summary>
        /// Выход из состояния анимацию не трогает.
        /// </summary>
        public override void DefaultState()
        {
        }

#if UNITY_EDITOR
        /// <summary>
        /// Название пункта в списке элементов switcher'а.
        /// </summary>
        public override string DropDownItemName => "Switch Spine Animation";

        /// <summary>
        /// Раздел списка элементов switcher'а.
        /// </summary>
        public override string DropDownGroupName => "SpineAnimatorControl";

        /// <summary>
        /// Копия элемента для дублирования состояния.
        /// </summary>
        public override StateItem Clone()
        {
            return new SpineAnimationSwitch
            {
                _skeleton = _skeleton,
                _animationName = _animationName,
                _loop = _loop
            };
        }

        /// <summary>
        /// Имена анимаций скелета для выпадающего списка в инспекторе.
        /// </summary>
        private string[] GetAnimationNames()
        {
            if (_skeleton == null || _skeleton.SkeletonDataAsset == null)
                return Array.Empty<string>();

            var data = _skeleton.SkeletonDataAsset.GetSkeletonData(true);
            if (data == null)
                return Array.Empty<string>();

            var names = new string[data.Animations.Count];
            for (var index = 0; index < names.Length; index++)
                names[index] = data.Animations.Items[index].Name;

            return names;
        }
#endif
    }
}
#endif
