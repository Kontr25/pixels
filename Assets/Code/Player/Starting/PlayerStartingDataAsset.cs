using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Стартовые значения валют игрока при начале новой игры.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Player/Starting Data", fileName = "PlayerStartingData")]
    public sealed class PlayerStartingDataAsset : ScriptableObject
    {
        /// <summary>
        /// Стартовое количество монет.
        /// </summary>
        [SerializeField, Min(0), Tooltip("Начальное количество монет при старте новой игры.")]
        private int _startingCoins;

        /// <summary>
        /// Стартовое количество похоти.
        /// </summary>
        [SerializeField, Min(0), Tooltip("Начальное количество похоти при старте новой игры.")]
        private int _startingLust;

        /// <summary>
        /// Стартовое количество монет.
        /// </summary>
        public int StartingCoins => _startingCoins;

        /// <summary>
        /// Стартовое количество похоти.
        /// </summary>
        public int StartingLust => _startingLust;

        /// <summary>
        /// Задаёт стартовые значения валют программно (используется при создании ассета и в проверках).
        /// </summary>
        internal void Configure(int startingCoins, int startingLust)
        {
            _startingCoins = startingCoins < 0 ? 0 : startingCoins;
            _startingLust = startingLust < 0 ? 0 : startingLust;
        }
    }
}
