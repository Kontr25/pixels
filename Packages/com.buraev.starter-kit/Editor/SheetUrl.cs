namespace StarterKit.Tools
{
    /// <summary>
    /// Ссылка на скачивание гугл-таблицы: складывает её из номера таблицы и номера листа — тех самых,
    /// что стоят в адресной строке браузера. Ничего не скачивает: только складывает адрес.
    /// </summary>
    internal static class SheetUrl
    {
        /// <summary>
        /// Устройство ссылки, по которой гугл отдаёт лист текстом.
        /// </summary>
        private const string DownloadFormat =
            "https://docs.google.com/spreadsheets/d/{0}/export?format=csv&gid={1}";

        /// <summary>
        /// Номер первого листа: его берём, когда номер листа не задан.
        /// </summary>
        private const string FirstSheet = "0";

        /// <summary>
        /// Складывает ссылку на скачивание листа. Ложь — номер таблицы пустой, или вместо номера вставлена
        /// целая ссылка, или номер листа не из цифр; причина — в отказе.
        /// </summary>
        internal static bool TryBuild(string sheetId, string sheetNumber, out string url, out string refusal)
        {
            url = null;
            refusal = null;

            if (string.IsNullOrWhiteSpace(sheetId))
            {
                refusal = "номер таблицы не задан";
                return false;
            }

            var id = sheetId.Trim();

            if (!IsPlainId(id))
            {
                refusal =
                    $"'{id}' — это ссылка, а не номер таблицы. Нужна только та часть ссылки, "
                    + "что идёт после '/spreadsheets/d/' и до следующей косой черты";
                return false;
            }

            if (!TryChooseSheet(sheetNumber, out var sheet, out refusal))
                return false;

            url = string.Format(DownloadFormat, id, sheet);
            return true;
        }

        /// <summary>
        /// Похоже ли значение на номер таблицы, а не на целую ссылку: без косых черт, двоеточий и пробелов.
        /// </summary>
        private static bool IsPlainId(string id)
        {
            for (var index = 0; index < id.Length; index++)
            {
                var symbol = id[index];

                if (symbol == '/' || symbol == ':' || symbol == '?' || symbol == '#' || char.IsWhiteSpace(symbol))
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Выбирает номер листа: заданный, иначе первый. Ложь — в номере листа не только цифры.
        /// </summary>
        private static bool TryChooseSheet(string sheetNumber, out string sheet, out string refusal)
        {
            refusal = null;

            if (string.IsNullOrWhiteSpace(sheetNumber))
            {
                sheet = FirstSheet;
                return true;
            }

            sheet = sheetNumber.Trim();

            for (var index = 0; index < sheet.Length; index++)
            {
                if (char.IsDigit(sheet[index]))
                    continue;

                refusal = $"номер листа '{sheet}' — не из одних цифр: это число после 'gid=' в ссылке";
                sheet = null;
                return false;
            }

            return true;
        }
    }
}
