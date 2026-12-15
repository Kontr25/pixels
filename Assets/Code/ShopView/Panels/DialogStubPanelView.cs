using System;
using StarterKit.Localization;
using StarterKit.UI;
using TMPro;
using UnityEngine;
using Vortex.Tools.UI.Attributes;
using Vortex.Tools.UI.StateSwitcher;

namespace Game.ShopView
{
    /// <summary>
    /// Панель-заглушка диалога с гостем: имя гостя, кнопка перехода к гипотезам и необязательная кнопка отказа.
    /// </summary>
    public sealed class DialogStubPanelView : MonoBehaviour
    {
        /// <summary>
        /// Поле отображаемого имени гостя.
        /// </summary>
        [SerializeField] private TMP_Text _guestNameText;

        /// <summary>
        /// Кнопка перехода к выбору гипотезы («К гипотезам»).
        /// </summary>
        [SerializeField] private StateButton _toHypothesesButton;

        /// <summary>
        /// Кнопка отказа от обслуживания («Отказать»).
        /// </summary>
        [SerializeField] private StateButton _refuseButton;

        /// <summary>
        /// Переключатель видимости кнопки отказа (скрывается, если заказ не разрешает отказ).
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _refuseVisibilitySwitcher;

        /// <summary>
        /// Ключ локализации имени текущего гостя.
        /// </summary>
        private string _guestNameKey = string.Empty;

        /// <summary>
        /// Выполнялась ли подписка панели.
        /// </summary>
        private bool _prepared;

        /// <summary>
        /// Игрок нажал «К гипотезам».
        /// </summary>
        public event Action ContinueToHypothesesClicked;

        /// <summary>
        /// Игрок нажал «Отказать».
        /// </summary>
        public event Action RefuseClicked;

        /// <summary>
        /// Подписывается на кнопки панели и смену языка.
        /// </summary>
        public void Prepare()
        {
            if (_prepared)
                return;

            _prepared = true;

            if (_toHypothesesButton != null)
                _toHypothesesButton.Clicked += OnToHypothesesClicked;

            if (_refuseButton != null)
                _refuseButton.Clicked += OnRefuseClicked;

            TextDictionary.LanguageChanged += RefreshText;
        }

        /// <summary>
        /// Снимает подписки панели.
        /// </summary>
        public void DisposeView()
        {
            if (!_prepared)
                return;

            _prepared = false;

            if (_toHypothesesButton != null)
                _toHypothesesButton.Clicked -= OnToHypothesesClicked;

            if (_refuseButton != null)
                _refuseButton.Clicked -= OnRefuseClicked;

            TextDictionary.LanguageChanged -= RefreshText;
        }

        /// <summary>
        /// Обновляет имя гостя и видимость кнопки отказа.
        /// </summary>
        public void Bind(string guestNameKey, bool canRefuse)
        {
            _guestNameKey = guestNameKey ?? string.Empty;
            RefreshText();

            if (_refuseVisibilitySwitcher != null)
                _refuseVisibilitySwitcher.Set(canRefuse ? VisibilityState.Visible : VisibilityState.Hidden);
        }

        /// <summary>
        /// Обновляет локализованное имя гостя.
        /// </summary>
        private void RefreshText()
        {
            if (_guestNameText != null)
                _guestNameText.text = TextDictionary.TranslateOrKey(_guestNameKey);
        }

        /// <summary>
        /// Сообщает о нажатии «К гипотезам».
        /// </summary>
        private void OnToHypothesesClicked(StateButton button)
        {
            ContinueToHypothesesClicked?.Invoke();
        }

        /// <summary>
        /// Сообщает о нажатии «Отказать».
        /// </summary>
        private void OnRefuseClicked(StateButton button)
        {
            RefuseClicked?.Invoke();
        }

        /// <summary>
        /// Снимает подписки при уничтожении объекта.
        /// </summary>
        private void OnDestroy()
        {
            DisposeView();
        }
    }
}
