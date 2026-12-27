using System;

namespace Game.Player
{
    /// <summary>Баланс игрока для наблюдения без доступа к командам и разделам.</summary>
    public sealed class PlayerCurrencies
    {
        /// <summary>Единственный источник значений и уведомлений.</summary>
        private readonly PlayerState _player;

        /// <summary>Связывает доступ с одним игроком на весь срок его жизни.</summary>
        internal PlayerCurrencies(PlayerState player) => _player = player;

        /// <summary>Текущие монеты.</summary>
        public int Coins => _player.Coins;

        /// <summary>Текущая похоть.</summary>
        public int Lust => _player.Lust;

        /// <summary>Прямая подписка на изменение обеих валют игрока.</summary>
        public event Action<int, int> CurrenciesChanged
        {
            add => _player.CurrenciesChanged += value;
            remove => _player.CurrenciesChanged -= value;
        }
    }
}
