namespace StarterKit.Tooltips
{
    /// <summary>
    /// Найденная в реестре связка «каталог + запись подсказки».
    /// </summary>
    public readonly struct TooltipLookup
    {
        /// <summary>
        /// Собирает связку каталога и записи.
        /// </summary>
        public TooltipLookup(TooltipCatalog catalog, TooltipEntry entry)
        {
            Catalog = catalog;
            Entry = entry;
        }

        /// <summary>
        /// Каталог, которому принадлежит запись и префаб окна.
        /// </summary>
        public TooltipCatalog Catalog { get; }

        /// <summary>
        /// Запись подсказки.
        /// </summary>
        public TooltipEntry Entry { get; }
    }
}
