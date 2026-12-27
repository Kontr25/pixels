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
            Problems = new List<string>(problems).AsReadOnly();
            ParticipatingBiomeIds = CopyIds(participatingBiomeIds);
            var skins = new Dictionary<string, IReadOnlyCollection<string>>(StringComparer.Ordinal);
            foreach (var pair in participatingGuestSkins)
                skins.Add(pair.Key, CopyIds(pair.Value));
            ParticipatingGuestSkins = new System.Collections.ObjectModel.ReadOnlyDictionary<string, IReadOnlyCollection<string>>(skins);
            ParticipatingProductIds = CopyIds(participatingProductIds);
            ParticipatingVariantIds = CopyIds(participatingVariantIds);
            ParticipatingIngredientIds = CopyIds(participatingIngredientIds);
            ParticipatingHorneySkinIds = CopyIds(participatingHorneySkinIds);
            ParticipatingHorneyOutfitIds = CopyIds(participatingHorneyOutfitIds);
        }

        /// <summary>Отделяет результат от рабочих множеств проверки.</summary>
        private static IReadOnlyCollection<string> CopyIds(HashSet<string> ids)
        {
            return ids == null ? Array.Empty<string>() : new List<string>(ids).AsReadOnly();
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
        public IReadOnlyDictionary<string, IReadOnlyCollection<string>> ParticipatingGuestSkins { get; }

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
