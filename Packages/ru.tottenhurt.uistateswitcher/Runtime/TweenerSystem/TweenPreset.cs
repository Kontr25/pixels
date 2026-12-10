using UnityEngine;

namespace Vortex.Tools.UI.TweenerSystem
{
    [CreateAssetMenu(fileName = "TweenPreset", menuName = "Vortex Tools/Tween Preset")]
    public class TweenPreset : ScriptableObject
    {
        public AnimationCurve curve;
        [Range(0f, 5f)] public float duration;
        public bool offOnStartPoint;
        public bool offOnEndPoint;
    }
}