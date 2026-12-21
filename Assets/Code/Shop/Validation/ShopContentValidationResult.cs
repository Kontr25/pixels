using System;
using System.Collections.Generic;

namespace Game.Shop
{
    /// <summary>
    /// Итог проверки контента кампании: полный список найденных ошибок и множества
    /// задействованных биомов, гостей, скинов, товаров, вариантов товаров и ингредиентов
    /// для последующей сверки с каталогами вида и экономики.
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
            HashSet<string> participatingProductIds,
            HashSet<string> participatingVariantIds = null,
            HashSet<string> participatingIngredientIds = null,
            HashSet<string> participatingHorneySkinIds = null,
            HashSet<string> participatingHorneyOutfitIds = null)
        {
            Problems = problems;
            ParticipatingBiomeIds = participatingBiomeIds;
            ParticipatingGuestSkins = participatingGuestSkins;
            ParticipatingProductIds = participatingProductIds;
            ParticipatingVariantIds = participatingVariantIds ?? new HashSet<string>(StringComparer.Ordinal);
            ParticipatingIngredientIds = participatingIngredientIds ?? new HashSet<string>(StringComparer.Ordinal);
            ParticipatingHorneySkinIds = participatingHorneySkinIds ?? new HashSet<string>(StringComparer.Ordinal);
            ParticipatingHorneyOutfitIds = participatingHorneyOutfitIds ?? new HashSet<string>(StringComparer.Ordinal);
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
        /// Задействованные в кампании ключи визуальных вариантов товаров для сверки с каталогом вида вариантов.
        /// </summary>
        public IReadOnlyCollection<string> ParticipatingVariantIds { get; }

        /// <summary>
        /// Задействованные в рецептах товаров и вариантов ключи ингредиентов для перекрёстной сверки с каталогом экономики.
        /// </summary>
        public IReadOnlyCollection<string> ParticipatingIngredientIds { get; }

        /// <summary>
        /// Задействованные в предпочтениях гостей и заказов ключи скинов Хорни для перекрёстной сверки с каталогом внешности.
        /// </summary>
        public IReadOnlyCollection<string> ParticipatingHorneySkinIds { get; }

        /// <summary>
        /// Задействованные в предпочтениях гостей и заказов ключи аутфитов Хорни для перекрёстной сверки с каталогом внешности.
        /// </summary>
        public IReadOnlyCollection<string> ParticipatingHorneyOutfitIds { get; }

        /// <summary>
        /// Прошёл ли контент проверку без единой ошибки.
        /// </summary>
        public bool IsValid => Problems.Count == 0;
    }
}
