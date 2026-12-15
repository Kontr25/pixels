using System;
using UnityEngine;

namespace Game.Economy
{
    /// <summary>
    /// Целочисленный курс одного направления обмена валют: сколько исходной валюты отдаёт игрок
    /// и сколько целевой валюты получает за одну порцию.
    /// </summary>
    [Serializable]
    public struct CurrencyExchangeRate
    {
        /// <summary>
        /// Сколько единиц исходной валюты списывается за одну порцию обмена.
        /// </summary>
        [SerializeField, Min(1), Tooltip("Сколько единиц исходной валюты отдаёт игрок за 1 порцию.")]
        private int _giveAmount;

        /// <summary>
        /// Сколько единиц целевой валюты начисляется за одну порцию обмена.
        /// </summary>
        [SerializeField, Min(1), Tooltip("Сколько единиц целевой валюты получает игрок за 1 порцию.")]
        private int _receiveAmount;

        /// <summary>
        /// Создаёт курс одного направления обмена.
        /// </summary>
        public CurrencyExchangeRate(int giveAmount, int receiveAmount)
        {
            _giveAmount = giveAmount;
            _receiveAmount = receiveAmount;
        }

        /// <summary>
        /// Сколько единиц исходной валюты отдаёт игрок за одну порцию.
        /// </summary>
        public int GiveAmount => _giveAmount;

        /// <summary>
        /// Сколько единиц целевой валюты получает игрок за одну порцию.
        /// </summary>
        public int ReceiveAmount => _receiveAmount;

        /// <summary>
        /// Корректны ли обе величины курса (не меньше единицы).
        /// </summary>
        public bool IsValid => _giveAmount >= 1 && _receiveAmount >= 1;
    }
}
