namespace Game.Appearance
{
    /// <summary>
    /// Вычисленный статус одной позиции гардероба Хорни: состояние, платёжеспособность игрока и цены.
    /// </summary>
    public readonly struct WardrobeItemStatus
    {
        /// <summary>
        /// Создаёт вычисленный статус позиции гардероба.
        /// </summary>
        public WardrobeItemStatus(
            WardrobeItemState state,
            bool canAfford,
            int coinsCost,
            int lustCost)
        {
            State = state;
            CanAfford = canAfford;
            CoinsCost = coinsCost < 0 ? 0 : coinsCost;
            LustCost = lustCost < 0 ? 0 : lustCost;
        }

        /// <summary>
        /// Текущее логическое состояние позиции (закрыта, доступна, открыта, надета).
        /// </summary>
        public WardrobeItemState State { get; }

        /// <summary>
        /// Хватает ли у игрока валют для покупки или получения позиции (значимо для состояния <see cref="WardrobeItemState.Available"/>).
        /// </summary>
        public bool CanAfford { get; }

        /// <summary>
        /// Цена позиции в монетах.
        /// </summary>
        public int CoinsCost { get; }

        /// <summary>
        /// Цена позиции в похоти.
        /// </summary>
        public int LustCost { get; }

        /// <summary>
        /// Бесплатна ли позиция (обе цены равны нулю).
        /// </summary>
        public bool IsFree => CoinsCost == 0 && LustCost == 0;
    }
}
