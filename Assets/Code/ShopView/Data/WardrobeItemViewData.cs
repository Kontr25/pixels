namespace Game.ShopView
{
    /// <summary>
    /// Данные одной карточки скина, аутфита или базового вида на панели гардероба Хорни.
    /// </summary>
    public readonly struct WardrobeItemViewData
    {
        /// <summary>
        /// Создаёт данные карточки позиции гардероба.
        /// </summary>
        public WardrobeItemViewData(
            string skinId,
            string itemId,
            bool isBaseLook,
            bool isSelected,
            WardrobeItemVisualState state,
            WardrobeActionButtonState actionState,
            bool canPerformAction,
            int coinsCost,
            int lustCost)
        {
            SkinId = skinId ?? string.Empty;
            ItemId = itemId ?? string.Empty;
            IsBaseLook = isBaseLook;
            IsSelected = isSelected;
            State = state;
            ActionState = actionState;
            CanPerformAction = canPerformAction;
            CoinsCost = coinsCost < 0 ? 0 : coinsCost;
            LustCost = lustCost < 0 ? 0 : lustCost;
        }

        /// <summary>
        /// Идентификатор скина (для карточки скина — сам скин; для аутфита и базового вида — родительский скин).
        /// </summary>
        public string SkinId { get; }

        /// <summary>
        /// Идентификатор позиции (для скина — SkinId; для аутфита — OutfitId; для базового вида — пустая строка).
        /// </summary>
        public string ItemId { get; }

        /// <summary>
        /// Является ли карточка вариантом «Базовый вид» выбранного скина.
        /// </summary>
        public bool IsBaseLook { get; }

        /// <summary>
        /// Выделена ли карточка скина как текущая просматриваемая в панели.
        /// </summary>
        public bool IsSelected { get; }

        /// <summary>
        /// Визуальное состояние карточки (закрыта, доступна, открыта, надета).
        /// </summary>
        public WardrobeItemVisualState State { get; }

        /// <summary>
        /// Состояние подписи и вида кнопки действия карточки.
        /// </summary>
        public WardrobeActionButtonState ActionState { get; }

        /// <summary>
        /// Интерактивна ли кнопка действия сейчас (истина при покупке с достаточной валютой или надевании открытой позиции).
        /// </summary>
        public bool CanPerformAction { get; }

        /// <summary>
        /// Отображаемая цена в монетах (ноль — блок монет скрывается).
        /// </summary>
        public int CoinsCost { get; }

        /// <summary>
        /// Отображаемая цена в похоти (ноль — блок похоти скрывается).
        /// </summary>
        public int LustCost { get; }
    }
}
