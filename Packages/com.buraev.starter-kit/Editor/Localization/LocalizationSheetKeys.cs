using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarterKit.Tools
{
    /// <summary>
    /// Какие ключи пришли из листа таблицы игры при последней удачной загрузке: номер листа и его ключи.
    /// По ним обновление одного листа узнаёт, какие строки ассета его, — убирает ключи, удалённые из листа,
    /// и ловит повтор ключа с другим листом. Пишет только загрузка таблицы.
    /// </summary>
    [Serializable]
    public sealed class LocalizationSheetKeys
    {
        /// <summary>
        /// Номер листа: число после «gid=» в ссылке.
        /// </summary>
        [SerializeField] private string _sheetNumber;

        /// <summary>
        /// Ключи листа при последней удачной загрузке.
        /// </summary>
        [SerializeField] private List<string> _keys = new List<string>();

        /// <summary>
        /// Складывает запись листа с его ключами.
        /// </summary>
        public LocalizationSheetKeys(string sheetNumber, IEnumerable<string> keys)
        {
            _sheetNumber = sheetNumber;
            _keys = new List<string>(keys);
        }

        /// <summary>
        /// Возвращает номер листа.
        /// </summary>
        internal string SheetNumber => _sheetNumber;

        /// <summary>
        /// Возвращает ключи листа.
        /// </summary>
        internal IReadOnlyList<string> Keys => _keys;
    }
}
