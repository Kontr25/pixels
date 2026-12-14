using StarterKit.Localization;

namespace Game.ShopView
{
    /// <summary>
    /// Вспомогательное чтение локализованных строк для экрана магазина с безопасным возвратом ключа,
    /// пока словарь не собран или ключ ещё не импортирован из Google-таблицы.
    /// </summary>
    internal static class ShopLocalization
    {
        /// <summary>
        /// Возвращает перевод по ключу из <see cref="TextDictionary"/> или сам ключ, если перевод ещё не загружен.
        /// </summary>
        public static string Resolve(string key)
        {
            if (string.IsNullOrEmpty(key))
                return string.Empty;

            if (TextDictionary.IsReady && TextDictionary.TryTranslate(key, out var translated))
                return translated;

            return key;
        }
    }
}
