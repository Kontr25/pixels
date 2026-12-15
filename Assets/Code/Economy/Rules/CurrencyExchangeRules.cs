namespace Game.Economy
{
    /// <summary>
    /// Чистые правила обмена валют: проверка отсутствия арбитража и расчёт атомарной сделки по целым порциям
    /// с защитой от переполнения <see cref="int.MaxValue"/>.
    /// </summary>
    public static class CurrencyExchangeRules
    {
        /// <summary>
        /// Проверяет, что пара курсов покупки и продажи похоти не позволяет получать бесконечную прибыль по кругу.
        /// </summary>
        public static bool IsAntiArbitrageValid(CurrencyExchangeRate buyLustRate, CurrencyExchangeRate sellLustRate)
        {
            if (!buyLustRate.IsValid || !sellLustRate.IsValid)
                return false;

            var receiveProduct = (long)buyLustRate.ReceiveAmount * sellLustRate.ReceiveAmount;
            var giveProduct = (long)buyLustRate.GiveAmount * sellLustRate.GiveAmount;
            return receiveProduct <= giveProduct;
        }

        /// <summary>
        /// Возвращает курс для указанного направления обмена из конфига экономики.
        /// </summary>
        public static CurrencyExchangeRate GetRate(EconomyConfig config, CurrencyExchangeDirection direction)
        {
            if (config == null)
                return default;

            return direction == CurrencyExchangeDirection.CoinsToLust
                ? config.BuyLustRate
                : config.SellLustRate;
        }

        /// <summary>
        /// Рассчитывает дельты монет и похоти для обмена указанного числа порций.
        /// Возвращает истину только при открытом обмене, валидных курсах без арбитража, достаточности исходной валюты
        /// и отсутствии переполнения <see cref="int.MaxValue"/>.
        /// </summary>
        public static bool TryCalculateExchange(
            EconomyConfig config,
            InventorySection inventory,
            CurrencyExchangeDirection direction,
            int portions,
            int playerCoins,
            int playerLust,
            out int coinsDelta,
            out int lustDelta)
        {
            coinsDelta = 0;
            lustDelta = 0;

            if (config == null || inventory == null || !inventory.IsCurrencyExchangeUnlocked)
                return false;

            if (portions < 1 || playerCoins < 0 || playerLust < 0)
                return false;

            if (!IsAntiArbitrageValid(config.BuyLustRate, config.SellLustRate))
                return false;

            var rate = GetRate(config, direction);

            if (!rate.IsValid)
                return false;

            var giveTotal = (long)rate.GiveAmount * portions;
            var receiveTotal = (long)rate.ReceiveAmount * portions;

            if (giveTotal > int.MaxValue || receiveTotal > int.MaxValue)
                return false;

            if (direction == CurrencyExchangeDirection.CoinsToLust)
            {
                if (giveTotal > playerCoins || (long)playerLust + receiveTotal > int.MaxValue)
                    return false;

                coinsDelta = -(int)giveTotal;
                lustDelta = (int)receiveTotal;
                return true;
            }

            if (giveTotal > playerLust || (long)playerCoins + receiveTotal > int.MaxValue)
                return false;

            coinsDelta = (int)receiveTotal;
            lustDelta = -(int)giveTotal;
            return true;
        }

        /// <summary>
        /// Вычисляет максимальное допустимое число порций для указанного направления обмена при текущих валютах игрока.
        /// </summary>
        public static int CalculateMaxPortions(
            EconomyConfig config,
            InventorySection inventory,
            CurrencyExchangeDirection direction,
            int playerCoins,
            int playerLust)
        {
            if (config == null || inventory == null || !inventory.IsCurrencyExchangeUnlocked)
                return 0;

            if (playerCoins < 0 || playerLust < 0)
                return 0;

            if (!IsAntiArbitrageValid(config.BuyLustRate, config.SellLustRate))
                return 0;

            var rate = GetRate(config, direction);

            if (!rate.IsValid)
                return 0;

            var source = direction == CurrencyExchangeDirection.CoinsToLust ? playerCoins : playerLust;
            var target = direction == CurrencyExchangeDirection.CoinsToLust ? playerLust : playerCoins;
            var maxBySource = source / rate.GiveAmount;
            var targetRoom = (long)int.MaxValue - target;
            var maxByTarget = targetRoom / rate.ReceiveAmount;
            var max = maxBySource < maxByTarget ? maxBySource : maxByTarget;
            return max > int.MaxValue ? int.MaxValue : (int)max;
        }
    }
}
