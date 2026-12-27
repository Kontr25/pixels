using Game.Appearance;
using Game.Economy;
using Game.Ids;
using Game.Shop;
using Game.ShopView;
using UnityEngine;

namespace Game.Entry
{
    /// <summary>Проверяет кампанию перед изменением данных, запоминает только успех.</summary>
    internal sealed class ShopCampaignValidation
    {
        /// <summary>
        /// Проходила ли уже кампания успешную валидацию в этой игровой сессии.
        /// </summary>
        private bool _campaignValidated;

        /// <summary>Ключи контента.</summary>
        private readonly IdCatalog _idCatalog;

        /// <summary>Гости кампании.</summary>
        private readonly GuestCatalog _guestCatalog;

        /// <summary>Правила кампании.</summary>
        private readonly CampaignConfig _campaignConfig;

        /// <summary>Ингредиенты рецептов.</summary>
        private readonly IngredientCatalog _ingredientCatalog;

        /// <summary>Настройки экономики.</summary>
        private readonly EconomyConfig _economyConfig;

        /// <summary>Внешность Хорни.</summary>
        private readonly HorneyAppearanceCatalog _appearanceCatalog;

        /// <summary>Каталоги оформления.</summary>
        private readonly ShopLookCatalogs _looks;

        /// <summary>Нужна ли проверка внешности.</summary>
        private readonly bool _appearanceEnabled;

        /// <summary>Сообщения и подтверждения.</summary>
        private readonly ShopDayDialogs _dialogs;

        /// <summary>Связывает участников работы без запуска дня.</summary>
        public ShopCampaignValidation(
            IdCatalog idCatalog,
            GuestCatalog guestCatalog,
            CampaignConfig campaignConfig,
            IngredientCatalog ingredientCatalog,
            EconomyConfig economyConfig,
            HorneyAppearanceCatalog appearanceCatalog,
            ShopLookCatalogs looks,
            bool appearanceEnabled,
            ShopDayDialogs dialogs)
        {
            _idCatalog = idCatalog;
            _guestCatalog = guestCatalog;
            _campaignConfig = campaignConfig;
            _ingredientCatalog = ingredientCatalog;
            _economyConfig = economyConfig;
            _appearanceCatalog = appearanceCatalog;
            _looks = looks;
            _appearanceEnabled = appearanceEnabled;
            _dialogs = dialogs;
        }

        /// <summary>
        /// Проверяет контент кампании, экономики и каталоги вида; при ошибках выводит полный отчёт и показывает окно ошибки.
        /// </summary>
        public bool Validate()
        {
            if (_campaignValidated)
                return true;

            var problems = _appearanceEnabled
                ? ShopContentLookValidator.ValidateCampaign(
                    _idCatalog,
                    _guestCatalog,
                    _campaignConfig,
                    _ingredientCatalog,
                    _economyConfig,
                    _appearanceCatalog,
                    _looks.Biomes,
                    _looks.Guests,
                    _looks.Products,
                    _looks.Variants,
                    _looks.Ingredients,
                    _looks.HorneySkins,
                    _looks.HorneyOutfits)
                : ShopContentLookValidator.ValidateCampaign(
                    _idCatalog,
                    _guestCatalog,
                    _campaignConfig,
                    _ingredientCatalog,
                    _economyConfig,
                    _looks.Biomes,
                    _looks.Guests,
                    _looks.Products,
                    _looks.Variants,
                    _looks.Ingredients);

            if (problems.Count == 0)
            {
                _campaignValidated = true;
                return true;
            }

            _campaignValidated = false;
            Debug.LogError(ShopContentLookValidator.FormatReport(problems));
            _dialogs.ShowContentError();
            return false;
        }
    }
}
