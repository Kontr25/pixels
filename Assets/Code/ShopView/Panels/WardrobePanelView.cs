using System;
using System.Collections.Generic;
using StarterKit.Tooltips;
using StarterKit.UI;
using UnityEngine;
using Vortex.Tools.UI.Attributes;
using Vortex.Tools.UI.StateSwitcher;

namespace Game.ShopView
{
    /// <summary>
    /// Черновая всплывающая панель «Гардероб Хорни»: отображает все скины из каталога,
    /// карточку «Базовый вид» выбранного скина и список его аутфитов, передавая все действия контроллеру.
    /// Закрывается первым нажатием Escape через <see cref="EscapeLayer"/> на объекте Content.
    /// </summary>
    public sealed class WardrobePanelView : MonoBehaviour
    {
        /// <summary>
        /// Переключатель видимости всей панели гардероба (управляет дочерним Content с EscapeLayer).
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField] private UIStateSwitcher _visibilitySwitcher;

        /// <summary>
        /// Кнопка закрытия панели (подключается в EscapeLayer на объекте Content).
        /// </summary>
        [SerializeField] private StateButton _closeButton;

        /// <summary>
        /// Контейнер карточек скинов Хорни.
        /// </summary>
        [SerializeField] private Transform _skinsContainer;

        /// <summary>
        /// Шаблон карточки скина Хорни.
        /// </summary>
        [SerializeField] private WardrobeItemView _skinItemTemplate;

        /// <summary>
        /// Выделенная карточка «Базовый вид» выбранного скина (с фиксированной локализованной подписью в префабе).
        /// </summary>
        [SerializeField] private WardrobeItemView _baseLookItem;

        /// <summary>
        /// Контейнер карточек аутфитов выбранного скина.
        /// </summary>
        [SerializeField] private Transform _outfitsContainer;

        /// <summary>
        /// Шаблон карточки аутфита Хорни.
        /// </summary>
        [SerializeField] private WardrobeItemView _outfitItemTemplate;

        /// <summary>
        /// Созданный пул карточек скинов Хорни.
        /// </summary>
        private readonly List<WardrobeItemView> _skinPool = new List<WardrobeItemView>();

        /// <summary>
        /// Созданный пул карточек аутфитов выбранного скина.
        /// </summary>
        private readonly List<WardrobeItemView> _outfitPool = new List<WardrobeItemView>();

        /// <summary>
        /// Каталог внешнего вида и подсказок скинов Хорни.
        /// </summary>
        private HorneySkinLookCatalog _skinLooks;

        /// <summary>
        /// Каталог внешнего вида и подсказок аутфитов Хорни.
        /// </summary>
        private HorneyOutfitLookCatalog _outfitLooks;

        /// <summary>
        /// Подписана ли панель на дочерние кнопки и карточки.
        /// </summary>
        private bool _prepared;

        /// <summary>
        /// Открыта ли панель гардероба сейчас.
        /// </summary>
        public bool IsOpen { get; private set; }

        /// <summary>
        /// Нажата кнопка закрытия панели (или Escape через EscapeLayer).
        /// </summary>
        public event Action CloseClicked;

        /// <summary>
        /// Выбран скин для просмотра его базового вида и аутфитов.
        /// </summary>
        public event Action<string> SkinSelected;

        /// <summary>
        /// Нажата кнопка покупки или получения скина.
        /// </summary>
        public event Action<string> SkinPurchaseClicked;

        /// <summary>
        /// Нажата кнопка надевания открытого скина.
        /// </summary>
        public event Action<string> SkinEquipClicked;

        /// <summary>
        /// Нажата кнопка покупки или получения аутфита (родительский скин, аутфит).
        /// </summary>
        public event Action<string, string> OutfitPurchaseClicked;

        /// <summary>
        /// Нажата кнопка надевания открытого аутфита или базового вида (родительский скин, аутфит или пусто).
        /// </summary>
        public event Action<string, string> OutfitEquipClicked;

        /// <summary>
        /// Передаёт каталоги вида Хорни и подписывается на кнопки и шаблоны панели.
        /// </summary>
        public void Prepare(HorneySkinLookCatalog skinLooks, HorneyOutfitLookCatalog outfitLooks)
        {
            _skinLooks = skinLooks;
            _outfitLooks = outfitLooks;

            if (_prepared)
                return;

            _prepared = true;

            if (_skinItemTemplate != null)
            {
                _skinItemTemplate.Prepare();
                _skinItemTemplate.Hide();
            }

            if (_outfitItemTemplate != null)
            {
                _outfitItemTemplate.Prepare();
                _outfitItemTemplate.Hide();
            }

            if (_baseLookItem != null)
            {
                _baseLookItem.Prepare();
                _baseLookItem.ActionClicked += OnOutfitActionClicked;
                _baseLookItem.Hide();
            }

            if (_closeButton != null)
                _closeButton.Clicked += OnCloseClicked;

            Hide();
        }

        /// <summary>
        /// Снимает все подписки панели и карточек пулов.
        /// </summary>
        public void DisposeView()
        {
            if (!_prepared)
                return;

            _prepared = false;

            if (_closeButton != null)
                _closeButton.Clicked -= OnCloseClicked;

            if (_baseLookItem != null)
            {
                _baseLookItem.ActionClicked -= OnOutfitActionClicked;
                _baseLookItem.DisposeView();
            }

            for (var index = 0; index < _skinPool.Count; index++)
            {
                var item = _skinPool[index];

                if (item == null)
                    continue;

                item.SelectClicked -= OnSkinSelected;
                item.ActionClicked -= OnSkinActionClicked;
                item.DisposeView();
            }

            for (var index = 0; index < _outfitPool.Count; index++)
            {
                var item = _outfitPool[index];

                if (item == null)
                    continue;

                item.ActionClicked -= OnOutfitActionClicked;
                item.DisposeView();
            }

            if (_skinItemTemplate != null)
                _skinItemTemplate.DisposeView();

            if (_outfitItemTemplate != null)
                _outfitItemTemplate.DisposeView();
        }

        /// <summary>
        /// Открывает панель гардероба и отображает переданный снимок данных.
        /// </summary>
        public void Show(WardrobeViewData data)
        {
            IsOpen = true;
            Bind(data);

            if (_visibilitySwitcher != null)
                _visibilitySwitcher.Set(VisibilityState.Visible);
        }

        /// <summary>
        /// Обновляет списки скинов, базовый вид и аутфиты без изменения видимости панели.
        /// </summary>
        public void Bind(WardrobeViewData data)
        {
            BindSkins(data.Skins);

            if (_baseLookItem != null)
            {
                if (data.HasSelectedSkin)
                    _baseLookItem.BindBaseLook(data.BaseLook, _skinLooks);
                else
                    _baseLookItem.Hide();
            }

            BindOutfits(data.HasSelectedSkin ? data.Outfits : Array.Empty<WardrobeItemViewData>());
        }

        /// <summary>
        /// Скрывает панель гардероба и гасит активные всплывающие подсказки.
        /// </summary>
        public void Hide()
        {
            IsOpen = false;
            TooltipController.HideAll();

            if (_visibilitySwitcher != null)
                _visibilitySwitcher.Set(VisibilityState.Hidden);
        }

        /// <summary>
        /// Обновляет карточки всех скинов Хорни, доращивая пул из шаблона при необходимости.
        /// </summary>
        private void BindSkins(IReadOnlyList<WardrobeItemViewData> skins)
        {
            EnsureSkinPoolSize(skins.Count);

            for (var index = 0; index < _skinPool.Count; index++)
            {
                var item = _skinPool[index];

                if (item == null)
                    continue;

                if (index < skins.Count)
                    item.BindSkin(skins[index], _skinLooks);
                else
                    item.Hide();
            }
        }

        /// <summary>
        /// Обновляет карточки аутфитов выбранного скина, доращивая пул из шаблона при необходимости.
        /// </summary>
        private void BindOutfits(IReadOnlyList<WardrobeItemViewData> outfits)
        {
            EnsureOutfitPoolSize(outfits.Count);

            for (var index = 0; index < _outfitPool.Count; index++)
            {
                var item = _outfitPool[index];

                if (item == null)
                    continue;

                if (index < outfits.Count)
                    item.BindOutfit(outfits[index], _outfitLooks);
                else
                    item.Hide();
            }
        }

        /// <summary>
        /// Гарантирует достаточное число инстансов карточек скинов в пуле.
        /// </summary>
        private void EnsureSkinPoolSize(int requiredCount)
        {
            if (_skinItemTemplate == null || _skinsContainer == null)
                return;

            while (_skinPool.Count < requiredCount)
            {
                var instance = Instantiate(_skinItemTemplate, _skinsContainer);
                instance.Prepare();
                instance.SelectClicked += OnSkinSelected;
                instance.ActionClicked += OnSkinActionClicked;
                _skinPool.Add(instance);
            }
        }

        /// <summary>
        /// Гарантирует достаточное число инстансов карточек аутфитов в пуле.
        /// </summary>
        private void EnsureOutfitPoolSize(int requiredCount)
        {
            if (_outfitItemTemplate == null || _outfitsContainer == null)
                return;

            while (_outfitPool.Count < requiredCount)
            {
                var instance = Instantiate(_outfitItemTemplate, _outfitsContainer);
                instance.Prepare();
                instance.ActionClicked += OnOutfitActionClicked;
                _outfitPool.Add(instance);
            }
        }

        /// <summary>
        /// Пробрасывает нажатие кнопки закрытия панели.
        /// </summary>
        private void OnCloseClicked(StateButton button) => CloseClicked?.Invoke();

        /// <summary>
        /// Пробрасывает выбор скина для просмотра его аутфитов.
        /// </summary>
        private void OnSkinSelected(string skinId) => SkinSelected?.Invoke(skinId);

        /// <summary>
        /// Направляет действие карточки скина в покупку или надевание.
        /// </summary>
        private void OnSkinActionClicked(WardrobeItemViewData data)
        {
            if (!data.CanPerformAction || string.IsNullOrEmpty(data.SkinId))
                return;

            if (data.State == WardrobeItemVisualState.Available)
                SkinPurchaseClicked?.Invoke(data.SkinId);
            else if (data.State == WardrobeItemVisualState.Owned)
                SkinEquipClicked?.Invoke(data.SkinId);
        }

        /// <summary>
        /// Направляет действие карточки аутфита или базового вида в покупку или надевание.
        /// </summary>
        private void OnOutfitActionClicked(WardrobeItemViewData data)
        {
            if (!data.CanPerformAction || string.IsNullOrEmpty(data.SkinId))
                return;

            if (!data.IsBaseLook && data.State == WardrobeItemVisualState.Available && !string.IsNullOrEmpty(data.ItemId))
                OutfitPurchaseClicked?.Invoke(data.SkinId, data.ItemId);
            else if (data.State == WardrobeItemVisualState.Owned)
                OutfitEquipClicked?.Invoke(data.SkinId, data.IsBaseLook ? string.Empty : data.ItemId);
        }

        /// <summary>
        /// Гарантирует снятие подписок при уничтожении объекта.
        /// </summary>
        private void OnDestroy()
        {
            DisposeView();
        }
    }
}
