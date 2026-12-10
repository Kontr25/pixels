using System;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Ссылки гугл-таблицы: достаёт номер документа и номер листа из вставленной ссылки и складывает
    /// ссылку на скачивание листа текстом CSV. Ничего не скачивает.
    /// </summary>
    internal static class SheetLink
    {
        /// <summary>
        /// Устройство ссылки, по которой гугл отдаёт лист текстом CSV.
        /// </summary>
        private const string DownloadFormat = "https://docs.google.com/spreadsheets/d/{0}/export?format=csv&gid={1}";

        /// <summary>
        /// Часть ссылки перед номером документа.
        /// </summary>
        private const string DocumentMark = "/d/";

        /// <summary>
        /// Часть ссылки перед номером листа.
        /// </summary>
        private const string SheetMark = "gid=";

        /// <summary>
        /// Возвращает номер документа: из ссылки — часть после «/d/» до следующей косой черты, иначе значение
        /// как есть без пробелов по краям.
        /// </summary>
        internal static string DocumentOf(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            var text = value.Trim();
            var start = text.IndexOf(DocumentMark, StringComparison.Ordinal);

            if (start < 0)
                return text;

            start += DocumentMark.Length;
            var end = text.IndexOf('/', start);
            return end < 0 ? text.Substring(start) : text.Substring(start, end - start);
        }

        /// <summary>
        /// Возвращает номер листа: из ссылки — цифры после «gid=», иначе значение как есть без пробелов по краям.
        /// </summary>
        internal static string SheetOf(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            var text = value.Trim();
            var start = text.IndexOf(SheetMark, StringComparison.Ordinal);

            if (start < 0)
                return text;

            start += SheetMark.Length;
            var end = start;

            while (end < text.Length && char.IsDigit(text[end]))
                end++;

            return text.Substring(start, end - start);
        }

        /// <summary>
        /// Годится ли номер документа: не пуст, без косых черт, двоеточий, знаков вопроса, решёток и пробелов.
        /// </summary>
        internal static bool IsDocument(string document)
        {
            if (string.IsNullOrEmpty(document))
                return false;

            for (var index = 0; index < document.Length; index++)
            {
                var symbol = document[index];

                if (symbol == '/' || symbol == ':' || symbol == '?' || symbol == '#' || char.IsWhiteSpace(symbol))
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Годится ли номер листа: не пуст и только из цифр.
        /// </summary>
        internal static bool IsSheet(string sheet)
        {
            if (string.IsNullOrEmpty(sheet))
                return false;

            for (var index = 0; index < sheet.Length; index++)
                if (!char.IsDigit(sheet[index]))
                    return false;

            return true;
        }

        /// <summary>
        /// Складывает ссылку на скачивание листа текстом CSV.
        /// </summary>
        internal static string Download(string document, string sheet)
        {
            return string.Format(DownloadFormat, document, sheet);
        }
    }
}
