using StarterKit.UI;
using UnityEngine;
using Vortex.Tools.UI.Attributes;
using Vortex.Tools.UI.StateSwitcher;

namespace Game.MainMenu
{
    /// <summary>
    /// Блокирующий оверлей ожидания для тяжёлых операций (переходы, загрузка, старт и завершение финала):
    /// перекрывает ввод, поглощает Escape через слой на Content и вращает индикатор загрузки.
    /// </summary>
    public sealed class BusyOverlayView : MonoBehaviour
    {
        /// <summary>
        /// Переключатель видимости содержимого оверлея.
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _visibilitySwitcher;

        /// <summary>
        /// Вращающаяся иконка индикатора ожидания.
        /// </summary>
        [SerializeField] private RectTransform _loadingIcon;

        /// <summary>
        /// Длительность одного полного оборота иконки в секундах.
        /// </summary>
        [SerializeField, Min(0.1f)] private float _loadingRotationDuration = 1f;

        /// <summary>
        /// Показан ли сейчас оверлей ожидания.
        /// </summary>
        private bool _isBusy;

        /// <summary>
        /// Активная анимация вращения индикатора.
        /// </summary>
        private readonly LoadingSpinner _spinner = new LoadingSpinner();

        /// <summary>
        /// Показывает или скрывает блокирующий оверлей ожидания.
        /// </summary>
        public void SetBusy(bool busy)
        {
            if (_isBusy == busy)
                return;

            _isBusy = busy;

            if (busy)
            {
                if (_visibilitySwitcher != null)
                    _visibilitySwitcher.Set(VisibilityState.Visible);

                _spinner.Start(_loadingIcon, _loadingRotationDuration);
                return;
            }

            _spinner.Stop();

            if (_visibilitySwitcher != null)
                _visibilitySwitcher.Set(VisibilityState.Hidden);
        }

        /// <summary>
        /// Скрывает оверлей на старте, если блокирующая операция ещё не активна.
        /// </summary>
        private void Awake()
        {
            if (!_isBusy && _visibilitySwitcher != null)
                _visibilitySwitcher.Set(VisibilityState.Hidden);
        }

        /// <summary>
        /// Останавливает анимацию при деактивации объекта.
        /// </summary>
        private void OnDisable()
        {
            _spinner.Stop();
        }

        /// <summary>
        /// Останавливает анимацию при уничтожении объекта.
        /// </summary>
        private void OnDestroy()
        {
            _spinner.Stop();
        }
    }
}
