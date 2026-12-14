using System.Collections.Generic;

namespace Game.Shop
{
    /// <summary>
    /// Итог проверки контента рабочего дня: полный список найденных ошибок и множества
    /// задействованных гостей, скинов и товаров для последующей сверки с каталогами вида.
    /// </summary>
    public sealed class ShopContentValidationResult
    {
        /// <summary>
        /// Создаёт результат проверки контента дня.
        /// </summary>
        public ShopContentValidationResult(
            List<string> problems,
            Dictionary<string, HashSet<string>> participatingGuestSkins,
            HashSet<string> participatingProductIds)
        {
            Problems = problems;
            ParticipatingGuestSkins = participatingGuestSkins;
            ParticipatingProductIds = participatingProductIds;
        }

        /// <summary>
        /// Найденные ошибки настройки контента (пусто, если контент готов к запуску дня).
        /// </summary>
        public IReadOnlyList<string> Problems { get; }

        /// <summary>
        /// Задействованные в дне типы гостей и их ключи скинов для сверки с каталогом внешности гостей.
        /// </summary>
        public IReadOnlyDictionary<string, HashSet<string>> ParticipatingGuestSkins { get; }

        /// <summary>
        /// Задействованные в дне ключи товаров для сверки с каталогом вида и подсказок товаров.
        /// </summary>
        public IReadOnlyCollection<string> ParticipatingProductIds { get; }

        /// <summary>
        /// Прошёл ли контент проверку без единой ошибки.
        /// </summary>
        public bool IsValid => Problems.Count == 0;
    }
}
