using DG.Tweening;
using UnityEngine;

namespace Game.MainMenu
{
    /// <summary>Управляет независимым от паузы вращением одного индикатора загрузки.</summary>
    internal sealed class LoadingSpinner
    {
        /// <summary>Активное вращение индикатора.</summary>
        private Tween _loadingTween;

        /// <summary>
        /// Запускает бесконечное вращение индикатора ожидания.
        /// </summary>
        public void Start(RectTransform icon, float rotationDuration)
        {
            if (icon == null)
                return;

            if (_loadingTween != null && _loadingTween.IsActive())
                return;

            var duration = Mathf.Max(0.1f, rotationDuration);
            icon.localRotation = Quaternion.identity;
            _loadingTween = icon
                .DOLocalRotate(new Vector3(0f, 0f, -360f), duration, RotateMode.FastBeyond360)
                .SetEase(Ease.Linear)
                .SetLoops(-1, LoopType.Incremental)
                .SetUpdate(true)
                .SetLink(icon.gameObject);
        }

        /// <summary>
        /// Останавливает и освобождает текущую анимацию вращения.
        /// </summary>
        public void Stop()
        {
            if (_loadingTween == null)
                return;

            _loadingTween.Kill();
            _loadingTween = null;
        }
    }
}
