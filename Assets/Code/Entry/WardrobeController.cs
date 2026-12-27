using System;
using System.Collections.Generic;
using Game.Appearance;
using Game.Host;
using Game.ShopView;

namespace Game.Entry
{
    /// <summary>
    /// Узкий контроллер гардероба Хорни: управляет черновой панелью <see cref="WardrobePanelView"/>,
    /// покупкой без автонадевания, переодеванием с памятью последнего аутфита, нормализацией при старте дня
    /// и программным API сюжетных открытий и выдач. Спроектирован для переиспользования в Компьютере (Узел 09).
    /// </summary>
    public sealed class WardrobeController : IDisposable
    {
        /// <summary>
        /// Хозяин игры (единственная точка изменения валют, секции гардероба и автосохранений).
        /// </summary>
        private readonly GameHost _host;

        /// <summary>
        /// Каталог скинов и аутфитов Хорни в правилах.
        /// </summary>
        private readonly HorneyAppearanceCatalog _catalog;

        /// <summary>
        /// Подключённое представление всплывающей панели гардероба.
        /// </summary>
        private WardrobePanelView _view;

        /// <summary>
        /// 0-based индекс биома, для которого открыто окно.
        /// </summary>
        private int _currentBiomeIndex;

        /// <summary>
        /// 0-based индекс дня в биоме, для которого открыто окно.
        /// </summary>
        private int _currentDayIndex;

        /// <summary>
        /// Идентификатор скина, выбранного игроком в окне гардероба для просмотра его аутфитов.
        /// </summary>
        private string _selectedSkinId = string.Empty;

        /// <summary>
        /// Открыта ли панель гардероба сейчас.
        /// </summary>
        private bool _isOpen;

        /// <summary>
        /// Освобождён ли контроллер.
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// Создаёт контроллер гардероба Хорни.
        /// </summary>
        public WardrobeController(GameHost host, HorneyAppearanceCatalog catalog)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _catalog = catalog;
            _host.CurrenciesChanged += OnHostCurrenciesChanged;
        }

        /// <summary>
        /// Поднимается непосредственно перед открытием панели гардероба (используется для взаимоисключения окон).
        /// </summary>
        public event Action Opening;

        /// <summary>
        /// Изменился текущий надетый облик Хорни (передаёт новый SkinId и OutfitId).
        /// </summary>
        public event Action<string, string> AppearanceChanged;

        /// <summary>
        /// Изменилось состояние гардероба (покупка, выдача, сюжетное открытие или переодевание).
        /// </summary>
        public event Action WardrobeStateChanged;

        /// <summary>
        /// Открыта ли панель гардероба сейчас.
        /// </summary>
        public bool IsOpen => _isOpen;

        /// <summary>
        /// Текущий надетый скин Хорни из сохранённой секции.
        /// </summary>
        public string EquippedSkinId => _host.ReadSection<WardrobeSection, string>(section => section.EquippedSkinId);

        /// <summary>
        /// Текущий надетый аутфит Хорни из сохранённой секции (пусто для базового вида).
        /// </summary>
        public string EquippedOutfitId => _host.ReadSection<WardrobeSection, string>(section => section.EquippedOutfitId);

        /// <summary>
        /// Подключает представление панели гардероба и подписывается на все её события.
        /// </summary>
        public void AttachView(WardrobePanelView view)
        {
            if (_view == view)
                return;

            DetachView();
            _view = view;

            if (_view == null)
                return;

            _view.CloseClicked += Close;
            _view.SkinSelected += OnSkinSelected;
            _view.SkinPurchaseClicked += OnSkinPurchaseClicked;
            _view.SkinEquipClicked += OnSkinEquipClicked;
            _view.OutfitPurchaseClicked += OnOutfitPurchaseClicked;
            _view.OutfitEquipClicked += OnOutfitEquipClicked;
        }

        /// <summary>
        /// Отключает текущее представление панели и закрывает активную сессию окна.
        /// </summary>
        public void DetachView()
        {
            Close();

            if (_view == null)
                return;

            _view.CloseClicked -= Close;
            _view.SkinSelected -= OnSkinSelected;
            _view.SkinPurchaseClicked -= OnSkinPurchaseClicked;
            _view.SkinEquipClicked -= OnSkinEquipClicked;
            _view.OutfitPurchaseClicked -= OnOutfitPurchaseClicked;
            _view.OutfitEquipClicked -= OnOutfitEquipClicked;
            _view = null;
        }

        /// <summary>
        /// Освобождает контроллер и снимает все подписки.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            DetachView();
            _host.CurrenciesChanged -= OnHostCurrenciesChanged;
        }

        /// <summary>
        /// Открывает панель гардероба для указанной позиции кампании, выбирая для просмотра текущий надетый скин.
        /// </summary>
        public void Open(int biomeIndex, int dayIndex)
        {
            Opening?.Invoke();
            _currentBiomeIndex = biomeIndex;
            _currentDayIndex = dayIndex;
            _selectedSkinId = ResolveSelectedSkinId(EquippedSkinId);
            _isOpen = true;

            if (_view != null)
                _view.Show(BuildViewData());
        }

        /// <summary>
        /// Закрывает панель гардероба и скрывает подсказки.
        /// </summary>
        public void Close()
        {
            var wasOpen = _isOpen;
            _isOpen = false;

            if (_view != null && (wasOpen || _view.IsOpen))
                _view.Hide();
        }

        /// <summary>
        /// Нормализует состояние секции гардероба относительно актуального каталога при старте или восстановлении дня
        /// без лишней записи на диск (Inv-1, Inv-8).
        /// </summary>
        public bool NormalizeOnDayStart(bool notifyAppearance = true)
        {
            if (_catalog == null)
                return false;

            var normalized = false;

            if (_host.Stage == GameStage.ShopDay)
            {
                _host.ChangeTogether(
                    () => normalized = _host.ChangeSection<WardrobeSection, bool>(
                        section => WardrobeRules.NormalizeToCatalog(_catalog, section)),
                    writeAutosave: false);
            }
            else
            {
                normalized = _host.ChangeSection<WardrobeSection, bool>(
                    section => WardrobeRules.NormalizeToCatalog(_catalog, section));
            }

            if (normalized)
            {
                RefreshIfOpen();
                WardrobeStateChanged?.Invoke();
                if (notifyAppearance)
                    AppearanceChanged?.Invoke(EquippedSkinId, EquippedOutfitId);
            }

            return normalized;
        }

        /// <summary>
        /// Покупает или получает доступный скин Хорни одной операцией через <see cref="GameHost.ChangeTogether"/>
        /// без изменения текущего надетого облика (Inv-3).
        /// </summary>
        public bool TryPurchaseSkin(string skinId)
        {
            var section = ReadWardrobe();

            if (!WardrobeRules.CanPurchaseSkin(
                _catalog,
                skinId,
                section,
                _currentBiomeIndex,
                _currentDayIndex,
                _host.Coins,
                _host.Lust,
                out var skin))
            {
                return false;
            }

            var added = false;
            var committed = _host.ChangeTogether(
                () =>
                {
                    if (skin.CoinsCost > 0 || skin.LustCost > 0)
                        _host.ApplyCurrenciesDelta(-skin.CoinsCost, -skin.LustCost);

                    added = _host.ChangeSection<WardrobeSection, bool>(s => s.AddOwnedSkin(skin.Id));
                },
                writeAutosave: true);

            if (!committed || !added)
                return false;

            RefreshIfOpen();
            WardrobeStateChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Покупает или получает доступный аутфит Хорни одной операцией через <see cref="GameHost.ChangeTogether"/>
        /// без изменения текущего надетого облика (Inv-3).
        /// </summary>
        public bool TryPurchaseOutfit(string outfitId)
        {
            return TryPurchaseOutfit(string.Empty, outfitId);
        }

        /// <summary>
        /// Покупает или получает доступный аутфит Хорни с проверкой принадлежности указанному родительскому скину.
        /// </summary>
        public bool TryPurchaseOutfit(string expectedSkinId, string outfitId)
        {
            var section = ReadWardrobe();

            if (!WardrobeRules.CanPurchaseOutfit(
                _catalog,
                outfitId,
                section,
                _currentBiomeIndex,
                _currentDayIndex,
                _host.Coins,
                _host.Lust,
                out var parentSkin,
                out var outfit))
            {
                return false;
            }

            if (!string.IsNullOrEmpty(expectedSkinId)
                && !string.Equals(parentSkin.Id, expectedSkinId, StringComparison.Ordinal))
            {
                return false;
            }

            var added = false;
            var committed = _host.ChangeTogether(
                () =>
                {
                    if (outfit.CoinsCost > 0 || outfit.LustCost > 0)
                        _host.ApplyCurrenciesDelta(-outfit.CoinsCost, -outfit.LustCost);

                    added = _host.ChangeSection<WardrobeSection, bool>(s => s.AddOwnedOutfit(outfit.Id));
                },
                writeAutosave: true);

            if (!committed || !added)
                return false;

            RefreshIfOpen();
            WardrobeStateChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Надевает открытый скин Хорни вместе с последним выбранным для него аутфитом (или базовым видом)
        /// и сохраняет выбор одной операцией (Inv-6).
        /// </summary>
        public bool TryEquipSkin(string skinId)
        {
            var section = ReadWardrobe();

            if (!WardrobeRules.TryResolveEquipSkin(_catalog, skinId, section, out var resolvedOutfitId))
                return false;

            if (string.Equals(section.EquippedSkinId, skinId, StringComparison.Ordinal)
                && string.Equals(section.EquippedOutfitId, resolvedOutfitId, StringComparison.Ordinal))
            {
                return false;
            }

            var committed = _host.ChangeTogether(
                () => _host.ChangeSection<WardrobeSection>(s => s.SetEquipped(skinId, resolvedOutfitId)),
                writeAutosave: true);

            if (!committed)
                return false;

            RefreshIfOpen();
            WardrobeStateChanged?.Invoke();
            AppearanceChanged?.Invoke(skinId, resolvedOutfitId);
            return true;
        }

        /// <summary>
        /// Надевает открытый аутфит или базовый вид (<paramref name="outfitId"/> пусто) открытого скина,
        /// запоминает выбор в <see cref="WardrobeSection.SetLastOutfitForSkin"/> и сохраняет одной операцией (Inv-6).
        /// </summary>
        public bool TryEquipOutfit(string skinId, string outfitId)
        {
            var normalizedOutfit = outfitId ?? string.Empty;
            var section = ReadWardrobe();

            if (!WardrobeRules.CanEquipOutfit(_catalog, skinId, normalizedOutfit, section))
                return false;

            if (string.Equals(section.EquippedSkinId, skinId, StringComparison.Ordinal)
                && string.Equals(section.EquippedOutfitId, normalizedOutfit, StringComparison.Ordinal)
                && string.Equals(section.GetLastOutfitForSkin(skinId), normalizedOutfit, StringComparison.Ordinal))
            {
                return false;
            }

            var committed = _host.ChangeTogether(
                () => _host.ChangeSection<WardrobeSection>(s =>
                {
                    s.SetEquipped(skinId, normalizedOutfit);
                    s.SetLastOutfitForSkin(skinId, normalizedOutfit);
                }),
                writeAutosave: true);

            if (!committed)
                return false;

            RefreshIfOpen();
            WardrobeStateChanged?.Invoke();
            AppearanceChanged?.Invoke(skinId, normalizedOutfit);
            return true;
        }

        /// <summary>
        /// Программное API: открывает скин Хорни для покупки в гардеробе (идемпотентно).
        /// </summary>
        public bool UnlockSkinForPurchase(string skinId, bool writeAutosave = true)
        {
            if (_catalog == null || !_catalog.TryGetSkin(skinId, out var skin))
                return false;

            var unlocked = false;
            var committed = _host.ChangeTogether(
                () => unlocked = _host.ChangeSection<WardrobeSection, bool>(s => s.UnlockSkinForStory(skin.Id)),
                writeAutosave);

            if (!committed || !unlocked)
                return false;

            RefreshIfOpen();
            WardrobeStateChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Программное API: открывает аутфит Хорни для покупки в гардеробе (идемпотентно).
        /// </summary>
        public bool UnlockOutfitForPurchase(string outfitId, bool writeAutosave = true)
        {
            if (_catalog == null || !_catalog.TryGetOutfit(outfitId, out _, out var outfit))
                return false;

            var unlocked = false;
            var committed = _host.ChangeTogether(
                () => unlocked = _host.ChangeSection<WardrobeSection, bool>(s => s.UnlockOutfitForStory(outfit.Id)),
                writeAutosave);

            if (!committed || !unlocked)
                return false;

            RefreshIfOpen();
            WardrobeStateChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Программное API: выдаёт скин Хорни напрямую без списания валют и без смены текущей одежды (идемпотентно).
        /// </summary>
        public bool GrantSkin(string skinId, bool writeAutosave = true)
        {
            if (_catalog == null || !_catalog.TryGetSkin(skinId, out var skin))
                return false;

            var added = false;
            var committed = _host.ChangeTogether(
                () => added = _host.ChangeSection<WardrobeSection, bool>(s => s.AddOwnedSkin(skin.Id)),
                writeAutosave);

            if (!committed || !added)
                return false;

            RefreshIfOpen();
            WardrobeStateChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Программное API: выдаёт аутфит Хорни напрямую (гарантируя открытость родительского скина для Inv-1)
        /// без списания валют и без смены текущей одежды (идемпотентно).
        /// </summary>
        public bool GrantOutfit(string outfitId, bool writeAutosave = true)
        {
            if (_catalog == null || !_catalog.TryGetOutfit(outfitId, out var parentSkin, out var outfit))
                return false;

            var changed = false;
            var committed = _host.ChangeTogether(
                () => changed = _host.ChangeSection<WardrobeSection, bool>(s =>
                {
                    var skinAdded = s.AddOwnedSkin(parentSkin.Id);
                    var outfitAdded = s.AddOwnedOutfit(outfit.Id);
                    return skinAdded || outfitAdded;
                }),
                writeAutosave);

            if (!committed || !changed)
                return false;

            RefreshIfOpen();
            WardrobeStateChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Собирает полный снимок данных для отрисовки панели гардероба.
        /// </summary>
        public WardrobeViewData BuildViewData()
        {
            if (_catalog == null || _catalog.Skins == null || _catalog.Skins.Count == 0)
            {
                return new WardrobeViewData(
                    string.Empty,
                    Array.Empty<WardrobeItemViewData>(),
                    hasSelectedSkin: false,
                    default,
                    Array.Empty<WardrobeItemViewData>());
            }

            var section = ReadWardrobe();
            _selectedSkinId = ResolveSelectedSkinId(_selectedSkinId);
            var skins = _catalog.Skins;
            var skinCards = new List<WardrobeItemViewData>(skins.Count);
            HorneySkinDefinition selectedSkin = null;

            for (var index = 0; index < skins.Count; index++)
            {
                var skin = skins[index];

                if (skin == null)
                    continue;

                var isSelected = string.Equals(skin.Id, _selectedSkinId, StringComparison.Ordinal);

                if (isSelected)
                    selectedSkin = skin;

                var status = WardrobeRules.EvaluateSkin(
                    skin,
                    section,
                    _currentBiomeIndex,
                    _currentDayIndex,
                    _host.Coins,
                    _host.Lust);
                skinCards.Add(CreateItemViewData(skin.Id, skin.Id, isBaseLook: false, isSelected, status));
            }

            if (selectedSkin == null)
            {
                return new WardrobeViewData(
                    string.Empty,
                    skinCards,
                    hasSelectedSkin: false,
                    default,
                    Array.Empty<WardrobeItemViewData>());
            }

            var baseLookState = WardrobeRules.EvaluateBaseLook(selectedSkin, section);
            var baseLookData = CreateBaseLookViewData(selectedSkin.Id, baseLookState);
            var outfits = selectedSkin.Outfits;
            var outfitCards = new List<WardrobeItemViewData>(outfits != null ? outfits.Count : 0);

            if (outfits != null)
            {
                for (var index = 0; index < outfits.Count; index++)
                {
                    var outfit = outfits[index];

                    if (outfit == null)
                        continue;

                    var status = WardrobeRules.EvaluateOutfit(
                        selectedSkin,
                        outfit,
                        section,
                        _currentBiomeIndex,
                        _currentDayIndex,
                        _host.Coins,
                        _host.Lust);
                    outfitCards.Add(CreateItemViewData(selectedSkin.Id, outfit.Id, isBaseLook: false, isSelected: false, status));
                }
            }

            return new WardrobeViewData(selectedSkin.Id, skinCards, hasSelectedSkin: true, baseLookData, outfitCards);
        }

        /// <summary>
        /// Преобразует вычисленный статус скина или аутфита в данные карточки вида.
        /// </summary>
        private static WardrobeItemViewData CreateItemViewData(
            string skinId,
            string itemId,
            bool isBaseLook,
            bool isSelected,
            WardrobeItemStatus status)
        {
            var visualState = MapVisualState(status.State);
            WardrobeActionButtonState actionState;
            bool canPerform;
            var displayCoins = 0;
            var displayLust = 0;

            switch (status.State)
            {
                case WardrobeItemState.Available:
                    actionState = status.IsFree
                        ? WardrobeActionButtonState.Claim
                        : WardrobeActionButtonState.Buy;
                    canPerform = status.CanAfford;
                    displayCoins = status.CoinsCost;
                    displayLust = status.LustCost;
                    break;

                case WardrobeItemState.Owned:
                    actionState = WardrobeActionButtonState.Equip;
                    canPerform = true;
                    break;

                case WardrobeItemState.Equipped:
                    actionState = WardrobeActionButtonState.Equipped;
                    canPerform = false;
                    break;

                default:
                    actionState = WardrobeActionButtonState.Locked;
                    canPerform = false;
                    displayCoins = status.CoinsCost;
                    displayLust = status.LustCost;
                    break;
            }

            return new WardrobeItemViewData(
                skinId,
                itemId,
                isBaseLook,
                isSelected,
                visualState,
                actionState,
                canPerform,
                displayCoins,
                displayLust);
        }

        /// <summary>
        /// Формирует данные карточки «Базовый вид» выбранного скина.
        /// </summary>
        private static WardrobeItemViewData CreateBaseLookViewData(string skinId, WardrobeItemState state)
        {
            var visualState = MapVisualState(state);
            WardrobeActionButtonState actionState;
            bool canPerform;

            if (state == WardrobeItemState.Equipped)
            {
                actionState = WardrobeActionButtonState.Equipped;
                canPerform = false;
            }
            else if (state == WardrobeItemState.Owned)
            {
                actionState = WardrobeActionButtonState.Equip;
                canPerform = true;
            }
            else
            {
                actionState = WardrobeActionButtonState.Locked;
                canPerform = false;
            }

            return new WardrobeItemViewData(
                skinId,
                string.Empty,
                isBaseLook: true,
                isSelected: false,
                visualState,
                actionState,
                canPerform,
                coinsCost: 0,
                lustCost: 0);
        }

        /// <summary>
        /// Переводит логическое состояние позиции правил в визуальное состояние вида.
        /// </summary>
        private static WardrobeItemVisualState MapVisualState(WardrobeItemState state)
        {
            switch (state)
            {
                case WardrobeItemState.Available:
                    return WardrobeItemVisualState.Available;

                case WardrobeItemState.Owned:
                    return WardrobeItemVisualState.Owned;

                case WardrobeItemState.Equipped:
                    return WardrobeItemVisualState.Equipped;

                default:
                    return WardrobeItemVisualState.Locked;
            }
        }

        /// <summary>
        /// Подбирает валидный выбранный скин для просмотра: предпочтительный, текущий надетый или первый в каталоге.
        /// </summary>
        private string ResolveSelectedSkinId(string preferredSkinId)
        {
            if (_catalog == null || _catalog.Skins == null || _catalog.Skins.Count == 0)
                return string.Empty;

            if (!string.IsNullOrEmpty(preferredSkinId) && _catalog.TryGetSkin(preferredSkinId, out _))
                return preferredSkinId;

            var equipped = EquippedSkinId;

            if (!string.IsNullOrEmpty(equipped) && _catalog.TryGetSkin(equipped, out _))
                return equipped;

            for (var index = 0; index < _catalog.Skins.Count; index++)
            {
                var skin = _catalog.Skins[index];

                if (skin != null && !string.IsNullOrEmpty(skin.Id))
                    return skin.Id;
            }

            return string.Empty;
        }

        /// <summary>
        /// Читает подключённую секцию гардероба из хозяина игры.
        /// </summary>
        private WardrobeSection ReadWardrobe()
        {
            return _host.ReadSection<WardrobeSection, WardrobeSection>(section => section);
        }

        /// <summary>
        /// Перерисовывает панель гардероба, если она открыта сейчас.
        /// </summary>
        private void RefreshIfOpen()
        {
            if (_isOpen && _view != null)
                _view.Bind(BuildViewData());
        }

        /// <summary>
        /// Обновляет открытую панель при изменении валют игрока.
        /// </summary>
        private void OnHostCurrenciesChanged(int coins, int lust)
        {
            RefreshIfOpen();
        }

        /// <summary>
        /// Переключает выбранный для просмотра скин в открытой панели.
        /// </summary>
        private void OnSkinSelected(string skinId)
        {
            if (_catalog == null || !_catalog.TryGetSkin(skinId, out _))
                return;

            _selectedSkinId = skinId;
            RefreshIfOpen();
        }

        /// <summary>
        /// Обрабатывает нажатие покупки или получения скина из вида.
        /// </summary>
        private void OnSkinPurchaseClicked(string skinId)
        {
            TryPurchaseSkin(skinId);
        }

        /// <summary>
        /// Обрабатывает нажатие надевания скина из вида.
        /// </summary>
        private void OnSkinEquipClicked(string skinId)
        {
            TryEquipSkin(skinId);
        }

        /// <summary>
        /// Обрабатывает нажатие покупки или получения аутфита из вида.
        /// </summary>
        private void OnOutfitPurchaseClicked(string skinId, string outfitId)
        {
            TryPurchaseOutfit(skinId, outfitId);
        }

        /// <summary>
        /// Обрабатывает нажатие надевания аутфита или базового вида из вида.
        /// </summary>
        private void OnOutfitEquipClicked(string skinId, string outfitId)
        {
            TryEquipOutfit(skinId, outfitId);
        }
    }
}
