namespace Game.ShopView
{
    /// <summary>
    /// Данные отображения секции обмена валют в панели магазина ресурсов.
    /// </summary>
    public readonly struct ResourceShopExchangeViewData
    {
        /// <summary>
        /// Создаёт снимок данных секции обмена валют.
        /// </summary>
        public ResourceShopExchangeViewData(
            bool isUnlocked,
            CurrencyExchangeDirectionView direction,
            int givePerPortion,
            int receivePerPortion,
            int portions,
            int totalGive,
            int totalReceive,
            bool canIncrement,
            bool canDecrement,
            bool canExchange)
        {
            IsUnlocked = isUnlocked;
            Direction = direction;
            GivePerPortion = givePerPortion < 0 ? 0 : givePerPortion;
            ReceivePerPortion = receivePerPortion < 0 ? 0 : receivePerPortion;
            Portions = portions < 0 ? 0 : portions;
            TotalGive = totalGive < 0 ? 0 : totalGive;
            TotalReceive = totalReceive < 0 ? 0 : totalReceive;
            CanIncrement = canIncrement;
            CanDecrement = canDecrement;
            CanExchange = canExchange;
        }

        /// <summary>
        /// Открыт ли обмен валют игроку.
        /// </summary>
        public bool IsUnlocked { get; }

        /// <summary>
        /// Выбранное направление обмена.
        /// </summary>
        public CurrencyExchangeDirectionView Direction { get; }

        /// <summary>
        /// Сколько исходной валюты отдаётся за одну порцию.
        /// </summary>
        public int GivePerPortion { get; }

        /// <summary>
        /// Сколько целевой валюты получается за одну порцию.
        /// </summary>
        public int ReceivePerPortion { get; }

        /// <summary>
        /// Текущее выбранное число порций.
        /// </summary>
        public int Portions { get; }

        /// <summary>
        /// Итоговая списываемая сумма исходной валюты.
        /// </summary>
        public int TotalGive { get; }

        /// <summary>
        /// Итоговая начисляемая сумма целевой валюты.
        /// </summary>
        public int TotalReceive { get; }

        /// <summary>
        /// Активна ли кнопка увеличения числа порций.
        /// </summary>
        public bool CanIncrement { get; }

        /// <summary>
        /// Активна ли кнопка уменьшения числа порций.
        /// </summary>
        public bool CanDecrement { get; }

        /// <summary>
        /// Активна ли кнопка «Обменять».
        /// </summary>
        public bool CanExchange { get; }
    }
}
