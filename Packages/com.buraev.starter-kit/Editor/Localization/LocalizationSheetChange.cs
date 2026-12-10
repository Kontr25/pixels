namespace StarterKit.Tools
{
    /// <summary>
    /// Итог замены строк одного листа в ассете локализации: сколько строк заменено, добавлено и убрано.
    /// </summary>
    public readonly struct LocalizationSheetChange
    {
        /// <summary>
        /// Складывает итог.
        /// </summary>
        public LocalizationSheetChange(int replaced, int added, int removed)
        {
            Replaced = replaced;
            Added = added;
            Removed = removed;
        }

        /// <summary>
        /// Сколько строк с прежними ключами переписано.
        /// </summary>
        public int Replaced { get; }

        /// <summary>
        /// Сколько новых ключей добавлено.
        /// </summary>
        public int Added { get; }

        /// <summary>
        /// Сколько ключей, удалённых из листа, убрано из ассета.
        /// </summary>
        public int Removed { get; }
    }
}
