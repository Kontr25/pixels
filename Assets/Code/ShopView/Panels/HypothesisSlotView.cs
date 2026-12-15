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
    /// Один слот гипотезы на панели дедукции: кнопка, текст гипотезы и переключатель состояния слота.
    /// </summary>
    public sealed class HypothesisSlotView : MonoBehaviour
    {
        /// <summary>
        /// Кнопка выбора гипотезы.
        /// </summary>
        [SerializeField] private StateButton _button;

        /// <summary>
        /// Поле переведённого текста гипотезы.
        /// </summary>
        [SerializeField] private TMP_Text _label;

        /// <summary>
        /// Переключатель видимости содержимого слота (скрыт или виден).
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _visibilitySwitcher;

        /// <summary>
        /// Переключатель визуального состояния слота (доступен, выбран, отброшен).
        /// </summary>
        [StateSwitcher(typeof(HypothesisSlotState))]
        [SerializeField] private UIStateSwitcher _stateSwitcher;

        /// <summary>
        /// Индекс слота в панели.
        /// </summary>
        private int _index;

        /// <summary>
        /// Текущий ключ текста гипотезы.
        /// </summary>
        private string _textKey = string.Empty;

        /// <summary>
        /// Выполнялась ли подписка слота.
        /// </summary>
        private bool _prepared;

        /// <summary>
        /// Игрок нажал на этот слот гипотезы.
        /// </summary>
        public event Action<int> Clicked;

        /// <summary>
        /// Запоминает индекс слота и подписывается на кнопку и смену языка.
        /// </summary>
        public void Prepare(int index)
        {
            _index = index;

            if (_prepared)
                return;

            _prepared = true;

            if (_button != null)
                _button.Clicked += OnButtonClicked;

            TextDictionary.LanguageChanged += RefreshText;
        }

        /// <summary>
        /// Снимает подписки слота.
        /// </summary>
        public void DisposeView()
        {
            if (!_prepared)
                return;

            _prepared = false;

            if (_button != null)
                _button.Clicked -= OnButtonClicked;

            TextDictionary.LanguageChanged -= RefreshText;
        }

        /// <summary>
        /// Применяет данные отображения слота и переключает его состояние.
        /// </summary>
        public void Set(HypothesisSlotViewData data)
        {
            _textKey = data.TextKey;
            RefreshText();

            if (_visibilitySwitcher != null)
                _visibilitySwitcher.Set(data.State == HypothesisSlotState.Hidden ? VisibilityState.Hidden : VisibilityState.Visible);

            if (_stateSwitcher != null)
                _stateSwitcher.Set(data.State);

            if (_button != null)
            {
                var interactable = data.State == HypothesisSlotState.Available
                    || data.State == HypothesisSlotState.Selected;
                _button.SetInteractable(interactable);
            }
        }

        /// <summary>
        /// Передаёт индекс нажатого слота наружу.
        /// </summary>
        private void OnButtonClicked(StateButton button)
        {
            Clicked?.Invoke(_index);
        }

        /// <summary>
        /// Обновляет текст слота по текущему ключу локализации.
        /// </summary>
        private void RefreshText()
        {
            if (_label != null)
                _label.text = TextDictionary.TranslateOrKey(_textKey);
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
