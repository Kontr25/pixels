using System;
using UnityEngine;

namespace StarterKit.Tools
{
    /// <summary>
    /// Лист в настройке загрузки таблицы игры: номер листа, подпись для сообщений и, если лист устроен иначе,
    /// чем листы таблицы игры, — из какой он таблицы, какой столбец у него ключ, какая приставка у ключей
    /// и пропускать ли строки без текста. Так в ассет попадают, например, имена говорящих из листа «ID»
    /// таблицы нарратива.
    /// </summary>
    [Serializable]
    public sealed class LocalizationSheet
    {
        /// <summary>
        /// Заголовок столбца ключа по умолчанию.
        /// </summary>
        private const string DefaultKeyColumn = "KEY";

        /// <summary>
        /// Номер листа: число после «gid=» в ссылке.
        /// </summary>
        [SerializeField, Tooltip("Номер листа — число после «gid=» в ссылке. Пусто — первый лист таблицы.")]
        private string _sheetNumber;

        /// <summary>
        /// Подпись листа для сообщений в консоли.
        /// </summary>
        [SerializeField, Tooltip("Как лист назван в сообщениях: обычно его имя в таблице.")]
        private string _label;

        /// <summary>
        /// Номер другой таблицы, если лист лежит не в таблице игры.
        /// </summary>
        [SerializeField, Tooltip("Номер таблицы, если лист лежит в другой таблице (например, в таблице нарратива). " +
                                 "Пусто — таблица игры из настройки.")]
        private string _documentId;

        /// <summary>
        /// Заголовок столбца, из которого берётся ключ.
        /// </summary>
        [SerializeField, Tooltip("Заголовок столбца ключа. Пусто — «KEY».")]
        private string _keyColumn;

        /// <summary>
        /// Приставка к ключу из ячейки.
        /// </summary>
        [SerializeField, Tooltip("Приставка к ключу: ключ в игре = приставка + значение ячейки. " +
                                 "Например «Narrative.Name.» и «Anna» дают «Narrative.Name.Anna». Пусто — без приставки.")]
        private string _keyPrefix;

        /// <summary>
        /// Пропускать ли строки, у которых есть ключ, но нет текста ни на одном языке.
        /// </summary>
        [SerializeField, Tooltip("Строку с ключом, но без текста ни на одном языке пропускать молча, а не считать " +
                                 "ошибкой. Для справочных листов, где есть служебные строки вроде «Command».")]
        private bool _skipRowsWithoutText;

        /// <summary>
        /// Возвращает номер листа.
        /// </summary>
        internal string SheetNumber => _sheetNumber;

        /// <summary>
        /// Возвращает подпись листа, а без подписи — его номер.
        /// </summary>
        internal string Label => string.IsNullOrWhiteSpace(_label) ? $"лист {_sheetNumber}" : $"лист '{_label}'";

        /// <summary>
        /// Возвращает заголовок столбца ключа: заданный или «KEY».
        /// </summary>
        internal string KeyColumn => string.IsNullOrWhiteSpace(_keyColumn) ? DefaultKeyColumn : _keyColumn.Trim();

        /// <summary>
        /// Возвращает приставку к ключу или пустую строку.
        /// </summary>
        internal string KeyPrefix => _keyPrefix ?? string.Empty;

        /// <summary>
        /// Пропускать ли строки с ключом, но без текста.
        /// </summary>
        internal bool SkipRowsWithoutText => _skipRowsWithoutText;

        /// <summary>
        /// Возвращает номер таблицы листа: свой, если задан, иначе номер таблицы игры из настройки.
        /// </summary>
        internal string DocumentIdOr(string gameSheetId)
        {
            return string.IsNullOrWhiteSpace(_documentId) ? gameSheetId : _documentId;
        }
    }
}
