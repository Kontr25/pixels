using System;
using System.Collections.Generic;
using Game.Ids;
using Game.Modifiers;

namespace Game.Shop
{
    /// <summary>
    /// Валидатор готовности контента кампании: собирает все ошибки конфигурации до старта игры
    /// (справочник ключей, кампания, биомы, дни, пулы рядовых, сюжетные и заскриптованные визиты,
    /// гости, заказы, гипотезы, товары, рецепты, варианты товаров и источники реплик ухода).
    /// </summary>
    public static class ShopContentValidator
    {
        /// <summary>
        /// Выполняет полную проверку контента кампании и возвращает список всех проблем вместе с множествами
        /// задействованных идентификаторов для сверки с каталогами вида и экономики.
        /// </summary>
        public static ShopContentValidationResult Validate(
            IdCatalog idCatalog,
            GuestCatalog guestCatalog,
            CampaignConfig campaignConfig)
        {
            return Validate(idCatalog, guestCatalog, campaignConfig, sharedIdCheck: null);
        }

        /// <summary>
        /// Выполняет полную проверку контента кампании с возможностью переиспользовать общий <see cref="IdCheck"/>
        /// без повторной индексации <see cref="IdCatalog"/>. Если <paramref name="sharedIdCheck"/> передан извне,
        /// его ошибки выгружает вызывающий.
        /// </summary>
        public static ShopContentValidationResult Validate(
            IdCatalog idCatalog,
            GuestCatalog guestCatalog,
            CampaignConfig campaignConfig,
            IdCheck sharedIdCheck)
        {
            var state = new ValidationState();
            var ownsIdCheck = sharedIdCheck == null;

            if (idCatalog == null)
            {
                state.Problems.Add("Не задан каталог идентификаторов (IdCatalog).");
            }
            else
            {
                var catalogProblems = new List<string>();
                idCatalog.CollectProblems(catalogProblems);

                for (var index = 0; index < catalogProblems.Count; index++)
                    state.Problems.Add($"IdCatalog '{idCatalog.name}': {catalogProblems[index]}");

                state.IdCheck = sharedIdCheck ?? new IdCheck(idCatalog);
            }

            if (guestCatalog == null)
                state.Problems.Add("Не задан каталог гостей (GuestCatalog).");

            if (campaignConfig == null)
                state.Problems.Add("Не задан конфиг кампании (CampaignConfig).");

            if (guestCatalog != null)
                GuestContentValidator.ValidateGuestCatalog(guestCatalog, state);

            if (campaignConfig != null)
                CampaignScheduleValidator.ValidateCampaignConfig(campaignConfig, guestCatalog, state);

            if (ownsIdCheck && state.IdCheck != null && state.IdCheck.HasProblems)
            {
                for (var index = 0; index < state.IdCheck.Problems.Count; index++)
                    state.Problems.Add($"Неизвестный ключ: {state.IdCheck.Problems[index]}");
            }

            return new ShopContentValidationResult(
                state.Problems,
                state.BiomeIds,
                state.GuestSkins,
                state.ProductIds,
                state.VariantIds,
                state.IngredientIds,
                state.HorneySkinIds,
                state.HorneyOutfitIds);
        }
    }
}
