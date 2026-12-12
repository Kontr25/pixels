using System;
using System.Collections.Generic;
using System.Threading;
using StarterKit.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace StarterKit.Tooltips
{
    /// <summary>
    /// Хост системы подсказок на канвасе интерфейса: проверяет конфиг при включении, создаёт по одному
    /// скрытому экземпляру окна на каждый каталог, ведёт задержку показа, позиционирование и обновление
    /// при смене языка. Регистрируется в <see cref="TooltipController"/> сам в <see cref="OnEnable"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TooltipHost : MonoBehaviour
    {
        /// <summary>
        /// Общий конфиг системы подсказок.
        /// </summary>
        [SerializeField, Tooltip("Общий конфиг подсказок: каталоги, задержка и отступы.")]
        private TooltipConfig _config;

        /// <summary>
        /// Контейнер, внутри которого создаются и позиционируются окна подсказок. Если не задан — сам объект хоста.
        /// </summary>
        [SerializeField, Tooltip("Контейнер для окон подсказок. Пусто — используется RectTransform этого объекта.")]
        private RectTransform _windowsRoot;

        /// <summary>
        /// Кэшированные экземпляры окон по каталогу.
        /// </summary>
        private readonly Dictionary<TooltipCatalog, TooltipView> _views =
            new Dictionary<TooltipCatalog, TooltipView>();

        /// <summary>
        /// Идентификаторы, по которым уже выведена ошибка отсутствия в реестре.
        /// </summary>
        private readonly HashSet<string> _reportedMissingIds = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Буфер углов прямоугольника якоря для перевода координат без выделения памяти.
        /// </summary>
        private readonly Vector3[] _cornersBuffer = new Vector3[4];

        /// <summary>
        /// Состояние текущей подсказки и её владельца.
        /// </summary>
        private readonly TooltipSession _session = new TooltipSession();

        /// <summary>
        /// Реестр всех записей из конфига.
        /// </summary>
        private TooltipRegistry _registry;

        /// <summary>
        /// Открытое сейчас окно подсказки или пусто.
        /// </summary>
        private TooltipView _activeView;

        /// <summary>
        /// Токен отмены текущего ожидания задержки показа.
        /// </summary>
        private CancellationTokenSource _delayCancellation;

        /// <summary>
        /// Зарегистрирован ли хост в контроллере.
        /// </summary>
        private bool _isRegistered;

        /// <summary>
        /// Корневой прямоугольник, в котором позиционируются окна подсказок.
        /// </summary>
        private RectTransform WindowsRoot => _windowsRoot != null ? _windowsRoot : (RectTransform)transform;

        /// <summary>
        /// Проверяет конфиг, готовит окна и регистрируется в контроллере.
        /// </summary>
        private void OnEnable()
        {
            if (!TooltipRegistry.TryBuild(_config, out _registry, out var error))
            {
                Debug.LogError($"[Tooltips] {error}", this);
                return;
            }

            if (!TooltipController.Register(this))
                return;

            _isRegistered = true;
            _reportedMissingIds.Clear();
            PrepareViews();
            TextDictionary.LanguageChanged += OnLanguageChanged;
        }

        /// <summary>
        /// Отменяет показ, отписывается от словаря и снимает регистрацию в контроллере.
        /// </summary>
        private void OnDisable()
        {
            CancelDelay();
            HideActiveView();
            _session.CancelAll();

            if (!_isRegistered)
                return;

            TextDictionary.LanguageChanged -= OnLanguageChanged;
            TooltipController.Unregister(this);
            _isRegistered = false;
        }

        /// <summary>
        /// Принимает запрос на показ подсказки: при нулевой задержке показывает сразу, иначе ждёт асинхронно.
        /// </summary>
        internal void Show(TooltipRequest request)
        {
            if (!ResolveTarget(request, out var catalog, out var entry))
                return;

            CancelDelay();
            HideActiveView();

            var version = _session.Begin(request);

            if (_config.ShowDelay <= 0f)
            {
                PresentNow(request, catalog, entry, version);
                return;
            }

            WaitAndPresent(request, catalog, entry, version);
        }

        /// <summary>
        /// Скрывает подсказку, если её открыл указанный владелец.
        /// </summary>
        internal void Hide(object owner)
        {
            if (!_session.TryCancel(owner))
                return;

            CancelDelay();
            HideActiveView();
        }

        /// <summary>
        /// Безусловно скрывает активную подсказку и отменяет ожидание.
        /// </summary>
        internal void HideAll()
        {
            _session.CancelAll();
            CancelDelay();
            HideActiveView();
        }

        /// <summary>
        /// Создаёт скрытый экземпляр префаба окна для каждого каталога из конфига.
        /// </summary>
        private void PrepareViews()
        {
            var catalogs = _config.Catalogs;
            var root = WindowsRoot;

            for (var index = 0; index < catalogs.Length; index++)
            {
                var catalog = catalogs[index];

                if (_views.TryGetValue(catalog, out var existing) && existing != null)
                {
                    existing.Hide();
                    continue;
                }

                var instance = Instantiate(catalog.WindowPrefab, root);
                instance.name = catalog.WindowPrefab.name;
                instance.InitializeNonInteractive();
                instance.Hide();
                _views[catalog] = instance;
            }
        }

        /// <summary>
        /// Находит каталог и запись (для каталожного режима) или проверяет зарегистрированный каталог (для прямого).
        /// </summary>
        private bool ResolveTarget(TooltipRequest request, out TooltipCatalog catalog, out TooltipEntry entry)
        {
            if (request.IsDirect)
            {
                catalog = request.DirectCatalog;
                entry = null;

                if (_views.ContainsKey(catalog))
                    return true;

                Debug.LogError(
                    $"[Tooltips] Каталог '{catalog.name}' не подключён в конфиг '{_config.name}'.",
                    catalog);
                return false;
            }

            if (_registry.TryGet(request.TooltipId, out var lookup))
            {
                catalog = lookup.Catalog;
                entry = lookup.Entry;
                return true;
            }

            if (_reportedMissingIds.Add(request.TooltipId))
                Debug.LogError($"[Tooltips] Подсказка с идентификатором '{request.TooltipId}' не найдена в каталогах.", this);

            catalog = null;
            entry = null;
            return false;
        }

        /// <summary>
        /// Ждёт задержку из конфига без опроса в Update и показывает подсказку, если запрос ещё актуален.
        /// </summary>
        private async void WaitAndPresent(
            TooltipRequest request,
            TooltipCatalog catalog,
            TooltipEntry entry,
            int version)
        {
            var cancellation = new CancellationTokenSource();
            _delayCancellation = cancellation;

            try
            {
                await Awaitable.WaitForSecondsAsync(_config.ShowDelay, cancellation.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (_delayCancellation == cancellation)
                _delayCancellation = null;

            cancellation.Dispose();
            PresentNow(request, catalog, entry, version);
        }

        /// <summary>
        /// Заполняет окно данными, показывает его и выставляет в вычисленную позицию.
        /// </summary>
        private void PresentNow(TooltipRequest request, TooltipCatalog catalog, TooltipEntry entry, int version)
        {
            if (request.Anchor == null || !request.Anchor.gameObject.activeInHierarchy)
            {
                _session.TryCancel(request.Owner);
                return;
            }

            if (!_session.MarkVisible(version))
                return;

            if (!_views.TryGetValue(catalog, out var view) || view == null)
                return;

            BindView(catalog, view, request, entry);
            view.Show();
            _activeView = view;
            PositionView(view, request.Anchor, request.Placement);
        }

        /// <summary>
        /// Передаёт данные в окно подсказки через его каталог.
        /// </summary>
        private static void BindView(TooltipCatalog catalog, TooltipView view, TooltipRequest request, TooltipEntry entry)
        {
            if (request.IsDirect)
                catalog.ApplyData(view, request.DirectData);
            else
                catalog.Apply(view, entry, request.FormatArgs);
        }

        /// <summary>
        /// Пересчитывает размеры окна и ставит его рядом с якорем внутри границ канваса.
        /// </summary>
        private void PositionView(TooltipView view, RectTransform anchor, TooltipPlacement placement)
        {
            var viewRect = view.RectTransform;
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(viewRect);

            var root = WindowsRoot;
            var anchorRect = TooltipPositioner.GetLocalRect(anchor, root, _cornersBuffer);
            var tooltipSize = viewRect.rect.size;
            var center = TooltipPositioner.CalculateCenterPosition(
                root.rect,
                anchorRect,
                tooltipSize,
                placement,
                _config.AnchorOffset,
                _config.ScreenPadding);

            var pivotOffset = new Vector2(
                (viewRect.pivot.x - 0.5f) * tooltipSize.x,
                (viewRect.pivot.y - 0.5f) * tooltipSize.y);

            viewRect.localPosition = new Vector3(center.x + pivotOffset.x, center.y + pivotOffset.y, 0f);
        }

        /// <summary>
        /// Обновляет текст и позицию открытой подсказки при смене языка словаря.
        /// </summary>
        private void OnLanguageChanged()
        {
            var request = _session.ActiveRequest;

            if (!_session.IsVisible || request == null || request.IsDirect || _activeView == null)
                return;

            if (request.Anchor == null || !request.Anchor.gameObject.activeInHierarchy)
            {
                HideAll();
                return;
            }

            if (!_registry.TryGet(request.TooltipId, out var lookup))
                return;

            lookup.Catalog.Apply(_activeView, lookup.Entry, request.FormatArgs);
            PositionView(_activeView, request.Anchor, request.Placement);
        }

        /// <summary>
        /// Скрывает открытое окно подсказки, если оно есть.
        /// </summary>
        private void HideActiveView()
        {
            if (_activeView == null)
                return;

            _activeView.Hide();
            _activeView = null;
        }

        /// <summary>
        /// Отменяет активное ожидание задержки показа.
        /// </summary>
        private void CancelDelay()
        {
            if (_delayCancellation == null)
                return;

            var cancellation = _delayCancellation;
            _delayCancellation = null;
            cancellation.Cancel();
            cancellation.Dispose();
        }
    }
}
