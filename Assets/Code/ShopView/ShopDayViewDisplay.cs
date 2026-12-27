using System.Collections.Generic;
using UnityEngine;

namespace Game.ShopView
{
    /// <summary>Отображение гостя, панелей и прогресса рабочего дня.</summary>
    public sealed partial class ShopDayView
    {
        /// <summary>
        /// Включает или отключает доступность общей кнопки-компьютера магазина ресурсов.
        /// </summary>
        public void SetResourceShopAvailable(bool available)
        {
            if (_resourceShopButton != null)
                _resourceShopButton.SetInteractable(available);
        }

        /// <summary>
        /// Включает или отключает доступность кнопки открытия гардероба Хорни.
        /// </summary>
        public void SetWardrobeAvailable(bool available)
        {
            if (_wardrobeButton != null)
                _wardrobeButton.SetInteractable(available);
        }

        /// <summary>
        /// Обновляет спрайт текущего облика Хорни на экране дня по ключам скина и аутфита.
        /// </summary>
        public void SetHorneyAppearance(string skinId, string outfitId)
        {
            if (_horneyImage == null)
                return;

            Sprite sprite = null;

            if (!string.IsNullOrEmpty(outfitId)
                && _horneyOutfitLooks != null
                && _horneyOutfitLooks.TryGetEntry(outfitId, out var outfitEntry))
            {
                sprite = outfitEntry.ShopSprite;
            }
            else if (_horneySkinLooks != null
                && _horneySkinLooks.TryGetEntry(skinId, out var skinEntry))
            {
                sprite = skinEntry.ShopSprite;
            }

            _horneyImage.sprite = sprite;
        }

        /// <summary>
        /// Блокирует или возвращает ввод экрана магазина (используется при паузе).
        /// </summary>
        public void SetInputBlocked(bool blocked)
        {
            if (_inputCanvasGroup == null)
                return;

            _inputCanvasGroup.interactable = !blocked;
            _inputCanvasGroup.blocksRaycasts = !blocked;
        }

        /// <summary>
        /// Обновляет название биома, номер дня в HUD и опциональный фон магазина по ключу биома.
        /// </summary>
        public void SetBiomeAndDay(string biomeId, int dayNumber, int totalDaysInBiome)
        {
            var nameKey = biomeId ?? string.Empty;
            Sprite background = null;

            if (_biomeLooks != null && _biomeLooks.TryGetBiome(biomeId, out var entry))
            {
                nameKey = entry.DisplayNameKey;
                background = entry.BackgroundSprite;
            }

            _hud?.SetProgress(nameKey, dayNumber, totalDaysInBiome);

            if (_backgroundImage != null)
                _backgroundImage.sprite = background != null ? background : _defaultBackgroundSprite;
        }

        /// <summary>
        /// Обновляет счётчик гостей в HUD.
        /// </summary>
        public void SetGuestCounter(int current, int total)
        {
            _hud?.SetGuestCounter(current, total);
        }

        /// <summary>Подключает показания визита к верхней панели.</summary>
        public void BindService(Game.Shop.ServiceIndicators service)
        {
            _hud?.BindService(service);
        }


        /// <summary>
        /// Показывает гостя в окне магазина по паре идентификаторов (тип гостя, скин).
        /// </summary>
        public void ShowGuest(string guestId, string skinId)
        {
            if (_guestLooks != null && _guestLooks.TryGetSkin(guestId, skinId, out var skin))
                _guestWindow?.ShowGuest(skin.Sprite, skin.NameKey);
            else
                _guestWindow?.ShowGuest(null, guestId);
        }

        /// <summary>
        /// Очищает окно магазина (скрывает гостя).
        /// </summary>
        public void ClearGuest()
        {
            _guestWindow?.HideGuest();
        }

        /// <summary>
        /// Скрывает все панели действий (например, на время показа сцены новеллы).
        /// </summary>
        public void HidePanels()
        {
            SetPanelMode(ShopPanelMode.None);
        }

        /// <summary>
        /// Показывает панель-заглушку утреннего инструктажа.
        /// </summary>
        public void ShowMorningStub()
        {
            SetPanelMode(ShopPanelMode.MorningStub);
        }

        /// <summary>
        /// Показывает панель свободного времени с кнопкой «Следующий».
        /// </summary>
        public void ShowFreeTime()
        {
            SetPanelMode(ShopPanelMode.FreeTime);
        }

        /// <summary>
        /// Показывает панель-заглушку диалога с именем гостя и опциональной кнопкой отказа.
        /// </summary>
        public void ShowDialogStub(string guestId, string skinId, bool canRefuse)
        {
            var nameKey = _guestLooks != null && _guestLooks.TryGetSkin(guestId, skinId, out var skin)
                ? skin.NameKey
                : guestId;
            _dialogStub?.Bind(nameKey, canRefuse);
            SetPanelMode(ShopPanelMode.DialogStub);
        }

        /// <summary>
        /// Показывает панель выбора гипотезы и обновляет её слоты.
        /// </summary>
        public void ShowHypotheses(IReadOnlyList<HypothesisSlotViewData> slots, bool canConfirm)
        {
            _hypothesisPanel?.Bind(slots, canConfirm);
            SetPanelMode(ShopPanelMode.HypothesisSelection);
        }

        /// <summary>
        /// Показывает панель выбора товара, обновляет её слоты с подсказками и видимость кнопки отпуска гостя.
        /// </summary>
        public void ShowProducts(IReadOnlyList<ProductSlotViewData> slots, bool canReleaseGuest = false)
        {
            _productPanel?.Bind(slots, _productLooks, _variantLooks, canReleaseGuest);
            SetPanelMode(ShopPanelMode.ProductSelection);
        }

        /// <summary>
        /// Показывает панель-заглушку режима крафта для указанного товара или его визуального варианта.
        /// </summary>
        public void ShowCraftStub(string productId, string variantId = "")
        {
            var icon = ProductLookCatalog.Resolve(productId, variantId, _productLooks, _variantLooks, out var nameKey);
            _craftStub?.Bind(icon, nameKey);
            SetPanelMode(ShopPanelMode.CraftStub);
        }

        /// <summary>
        /// Показывает панель-заглушку реакции или ухода гостя.
        /// </summary>
        public void ShowReactionStub(ReactionStubKind kind, string messageKey)
        {
            _reactionStub?.Bind(kind, messageKey);
            SetPanelMode(ShopPanelMode.ReactionStub);
        }

        /// <summary>
        /// Показывает экран итогов рабочего дня.
        /// </summary>
        public void ShowDayEnd(DaySummaryViewData summary)
        {
            _dayEndPanel?.Bind(summary);
            SetPanelMode(ShopPanelMode.DayEnd);
        }

        /// <summary>
        /// Переключает активную панель действий через свитчер состояний.
        /// </summary>
        private void SetPanelMode(ShopPanelMode mode)
        {
            if (_panelSwitcher != null)
                _panelSwitcher.Set(mode);
        }
    }
}
