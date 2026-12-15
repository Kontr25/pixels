using System;
using DG.Tweening;
using StarterKit.UI;
using UnityEngine;
using Vortex.Tools.UI.Attributes;
using Vortex.Tools.UI.StateSwitcher;

namespace Game.MainMenu
{
    /// <summary>
    /// Окно главного меню: показывает себя, отображает фоновую загрузку с недоступными кнопками старта
    /// и вращающейся иконкой, а также сообщает о нажатых кнопках. Что делать по нажатию, решает контроллер.
    /// </summary>
    public sealed class MainMenuView : MonoBehaviour
    {
        /// <summary>
        /// Кнопка «Продолжить».
        /// </summary>
        [SerializeField] private StateButton _continueButton;

        /// <summary>
        /// Кнопка «Новая игра».
        /// </summary>
        [SerializeField] private StateButton _newGameButton;

        /// <summary>
        /// Кнопка «Выход».
        /// </summary>
        [SerializeField] private StateButton _quitButton;

        /// <summary>
        /// Переключатель видимости окна.
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _visibilitySwitcher;

        /// <summary>
        /// Переключатель видимости кнопки «Продолжить».
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _continueSwitcher;

        /// <summary>
        /// Переключатель видимости индикатора фоновой загрузки.
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _loadingSwitcher;

        /// <summary>
        /// Вращающаяся иконка индикатора загрузки.
        /// </summary>
        [SerializeField] private RectTransform _loadingIcon;

        /// <summary>
        /// Длительность одного полного оборота иконки загрузки в секундах.
        /// </summary>
        [SerializeField, Min(0.1f)] private float _loadingRotationDuration = 1f;

        /// <summary>
        /// Активная анимация вращения иконки загрузки.
        /// </summary>
        private Tween _loadingTween;

        /// <summary>
        /// Показывается ли сейчас состояние фоновой загрузки.
        /// </summary>
        private bool _isLoading;

        /// <summary>
        /// Открыто ли сейчас главное меню.
        /// </summary>
        private bool _isVisible;

        /// <summary>
        /// Нажата «Продолжить».
        /// </summary>
        public event Action ContinueClicked;

        /// <summary>
        /// Нажата «Новая игра».
        /// </summary>
        public event Action NewGameClicked;

        /// <summary>
        /// Нажата «Выход».
        /// </summary>
        public event Action QuitClicked;

        /// <summary>
        /// Показывает меню с кнопкой «Продолжить» (или без неё) и состоянием фоновой загрузки.
        /// </summary>
        public void Show(bool canContinue, bool isLoading = false)
        {
            _isVisible = true;
            _continueSwitcher.Set(canContinue && !isLoading ? VisibilityState.Visible : VisibilityState.Hidden);
            _visibilitySwitcher.Set(VisibilityState.Visible);
            ApplyLoading(isLoading);
        }

        /// <summary>
        /// Обновляет состояние фоновой загрузки без скрытия окна: блокирует кнопки старта и крутит иконку.
        /// </summary>
        public void SetLoading(bool isLoading, bool canContinue)
        {
            if (!_isVisible)
                return;

            _continueSwitcher.Set(canContinue && !isLoading ? VisibilityState.Visible : VisibilityState.Hidden);
            ApplyLoading(isLoading);
        }

        /// <summary>
        /// Прячет меню и останавливает анимацию загрузки.
        /// </summary>
        public void Hide()
        {
            _isVisible = false;
            _isLoading = false;
            StopLoadingTween();
            _loadingSwitcher?.Set(VisibilityState.Hidden);
            _visibilitySwitcher.Set(VisibilityState.Hidden);
        }

        /// <summary>
        /// Применяет доступность кнопок старта, видимость и анимацию индикатора загрузки.
        /// </summary>
        private void ApplyLoading(bool isLoading)
        {
            _isLoading = isLoading;
            _newGameButton.SetInteractable(!isLoading);
            _continueButton.SetInteractable(!isLoading);
            _loadingSwitcher?.Set(isLoading ? VisibilityState.Visible : VisibilityState.Hidden);

            if (isLoading)
                StartLoadingTween();
            else
                StopLoadingTween();
        }

        /// <summary>
        /// Запускает бесконечное вращение иконки загрузки через DOTween.
        /// </summary>
        private void StartLoadingTween()
        {
            if (_loadingIcon == null)
                return;

            if (_loadingTween != null && _loadingTween.IsActive())
                return;

            _loadingIcon.localRotation = Quaternion.identity;
            _loadingTween = _loadingIcon
                .DOLocalRotate(new Vector3(0f, 0f, -360f), _loadingRotationDuration, RotateMode.FastBeyond360)
                .SetEase(Ease.Linear)
                .SetLoops(-1, LoopType.Incremental)
                .SetUpdate(true);
        }

        /// <summary>
        /// Останавливает и освобождает активную анимацию вращения иконки загрузки.
        /// </summary>
        private void StopLoadingTween()
        {
            if (_loadingTween == null)
                return;

            _loadingTween.Kill();
            _loadingTween = null;
        }

        /// <summary>
        /// Начинает слушать кнопки.
        /// </summary>
        private void Awake()
        {
            _continueButton.Clicked += OnContinueClicked;
            _newGameButton.Clicked += OnNewGameClicked;
            _quitButton.Clicked += OnQuitClicked;
        }

        /// <summary>
        /// Перестаёт слушать кнопки и останавливает анимацию загрузки.
        /// </summary>
        private void OnDestroy()
        {
            StopLoadingTween();
            _continueButton.Clicked -= OnContinueClicked;
            _newGameButton.Clicked -= OnNewGameClicked;
            _quitButton.Clicked -= OnQuitClicked;
        }

        /// <summary>
        /// Сообщает о нажатии «Продолжить», если загрузка не активна.
        /// </summary>
        private void OnContinueClicked(StateButton button)
        {
            if (!_isLoading)
                ContinueClicked?.Invoke();
        }

        /// <summary>
        /// Сообщает о нажатии «Новая игра», если загрузка не активна.
        /// </summary>
        private void OnNewGameClicked(StateButton button)
        {
            if (!_isLoading)
                NewGameClicked?.Invoke();
        }

        /// <summary>
        /// Сообщает о нажатии «Выход».
        /// </summary>
        private void OnQuitClicked(StateButton button) => QuitClicked?.Invoke();
    }
}
