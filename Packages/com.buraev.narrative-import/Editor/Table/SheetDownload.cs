using System;
using System.Net.Http;
using System.Threading.Tasks;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Скачивание листа таблицы текстом CSV. Не ответил за срок, не скачался или вместо листа пришла страница
    /// входа — отказ с понятной причиной.
    /// </summary>
    internal static class SheetDownload
    {
        /// <summary>
        /// Начала страницы вместо таблицы: гугл отдаёт страницу входа, если таблица закрыта.
        /// </summary>
        private static readonly string[] PageStarts = { "<!doctype", "<html" };

        /// <summary>
        /// Качает лист. Ложь — причина в отказе.
        /// </summary>
        internal static async Task<(bool ok, string text, string refusal)> TryLoad(string url, int seconds)
        {
            try
            {
                var text = await Load(url, seconds);

                if (IsPage(text))
                    return (false, null, "вместо листа пришла страница входа — таблица закрыта, откройте доступ по ссылке");

                return (true, text, null);
            }
            catch (OperationCanceledException)
            {
                return (false, null, $"лист не ответил за {seconds} секунд");
            }
            catch (Exception exception)
            {
                return (false, null,
                    $"лист не скачался: {exception.Message}. Проверьте номер листа и что таблица открыта на чтение по ссылке");
            }
        }

        /// <summary>
        /// Пришла ли вместо листа веб-страница.
        /// </summary>
        private static bool IsPage(string text)
        {
            var start = text.TrimStart();

            for (var index = 0; index < PageStarts.Length; index++)
                if (start.StartsWith(PageStarts[index], StringComparison.OrdinalIgnoreCase))
                    return true;

            return false;
        }

        /// <summary>
        /// Скачивает лист как текст. Не ответили за отведённый срок — отмена запроса.
        /// </summary>
        private static async Task<string> Load(string url, int seconds)
        {
            using (var client = new HttpClient())
            {
                client.Timeout = TimeSpan.FromSeconds(seconds);
                var response = await client.GetAsync(url);
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsStringAsync();
            }
        }
    }
}
