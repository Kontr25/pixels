using System;
using System.Collections.Generic;
using StarterKit.UI;
using UnityEngine;

namespace Game.ShopView
{
    /// <summary>
    /// Панель этапа 1 дедукции: до четырёх слотов гипотез и кнопка подтверждения «Продолжить».
    /// </summary>
    public sealed class HypothesisPanelView : MonoBehaviour
    {
        /// <summary>
        /// Фиксированный набор слотов гипотез панели.
        /// </summary>
        [SerializeField] private HypothesisSlotView[] _slots = Array.Empty<HypothesisSlotView>();

        /// <summary>
        /// Кнопка подтверждения выбранной гипотезы («Продолжить»).
        /// </summary>
        [SerializeField] private StateButton _confirmButton;

        /// <summary>
        /// Выполнялась ли подписка панели.
        /// </summary>
        private bool _prepared;

        /// <summary>
        /// Игрок выбрал слот гипотезы с указанным индексом.
        /// </summary>
        public event Action<int> SlotClicked;

        /// <summary>
        /// Игрок нажал кнопку подтверждения гипотезы.
        /// </summary>
        public event Action ConfirmClicked;

        /// <summary>
        /// Подготавливает слоты и подписывается на события кнопок.
        /// </summary>
        public void Prepare()
        {
            if (_prepared)
                return;

            _prepared = true;

            for (var index = 0; index < _slots.Length; index++)
            {
                if (_slots[index] == null)
                    continue;

                _slots[index].Prepare(index);
                _slots[index].Clicked += OnSlotClicked;
            }

            if (_confirmButton != null)
                _confirmButton.Clicked += OnConfirmClicked;
        }

        /// <summary>
        /// Снимает подписки со слотов и кнопки подтверждения.
        /// </summary>
        public void DisposeView()
        {
            if (!_prepared)
                return;

            _prepared = false;

            for (var index = 0; index < _slots.Length; index++)
            {
                if (_slots[index] == null)
                    continue;

                _slots[index].Clicked -= OnSlotClicked;
                _slots[index].DisposeView();
            }

            if (_confirmButton != null)
                _confirmButton.Clicked -= OnConfirmClicked;
        }

        /// <summary>
        /// Отрисовывает переданный список гипотез и состояние доступности кнопки подтверждения.
        /// </summary>
        public void Bind(IReadOnlyList<HypothesisSlotViewData> items, bool canConfirm)
        {
            var count = items != null ? items.Count : 0;

            for (var index = 0; index < _slots.Length; index++)
            {
                if (_slots[index] == null)
                    continue;

                var data = index < count
                    ? items[index]
                    : new HypothesisSlotViewData(string.Empty, HypothesisSlotState.Hidden);
                _slots[index].Set(data);
            }

            if (_confirmButton != null)
                _confirmButton.SetInteractable(canConfirm);
        }

        /// <summary>
        /// Пробрасывает нажатие слота гипотезы наружу.
        /// </summary>
        private void OnSlotClicked(int index)
        {
            SlotClicked?.Invoke(index);
        }

        /// <summary>
        /// Пробрасывает нажатие кнопки подтверждения наружу.
        /// </summary>
        private void OnConfirmClicked(StateButton button)
        {
            ConfirmClicked?.Invoke();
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
