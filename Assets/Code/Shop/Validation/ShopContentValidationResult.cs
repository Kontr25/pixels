using System.Collections.Generic;

namespace Game.Shop
{
    /// <summary>
    /// Итог проверки контента кампании: полный список найденных ошибок и множества
    /// задействованных биомов, гостей, скинов и товаров для последующей сверки с каталогами вида.
    /// </summary>
    public sealed class ShopContentValidationResult
    {
        /// <summary>
        /// Создаёт результат проверки контента кампании.
        /// </summary>
        public ShopContentValidationResult(
            List<string> problems,
            HashSet<string> participatingBiomeIds,
            Dictionary<string, HashSet<string>> participatingGuestSkins,
            HashSet<string> participatingProductIds)
        {
            Problems = problems;
            ParticipatingBiomeIds = participatingBiomeIds;
            ParticipatingGuestSkins = participatingGuestSkins;
            ParticipatingProductIds = participatingProductIds;
        }

        /// <summary>
        /// Найденные ошибки настройки контента (пусто, если кампания готова к запуску).
        /// </summary>
        public IReadOnlyList<string> Problems { get; }

        /// <summary>
        /// Задействованные в кампании ключи биомов для сверки с каталогом вида биомов.
        /// </summary>
        public IReadOnlyCollection<string> ParticipatingBiomeIds { get; }

        /// <summary>
        /// Задействованные в кампании типы гостей и их ключи скинов для сверки с каталогом внешности гостей.
        /// </summary>
        public IReadOnlyDictionary<string, HashSet<string>> ParticipatingGuestSkins { get; }

        /// <summary>
        /// Задействованные в кампании ключи товаров для сверки с каталогом вида и подсказок товаров.
        /// </summary>
        public IReadOnlyCollection<string> ParticipatingProductIds { get; }

        /// <summary>
        /// Прошёл ли контент проверку без единой ошибки.
        /// </summary>
        public bool IsValid => Problems.Count == 0;
    }
}
