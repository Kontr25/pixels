using System;
using UnityEngine;

namespace StarterKit.Tooltips
{
    /// <summary>
    /// Единственная точка входа в систему подсказок: показ по идентификатору каталога, прямой показ
    /// динамических данных и скрытие. Пока хост не поднят, вызовы молчат (в Play Mode — одно предупреждение).
    /// </summary>
    public static class TooltipController
    {
        /// <summary>
        /// Поднятый хост подсказок на канвасе. Пусто — подсказки не показываются.
        /// </summary>
        private static TooltipHost _host;

        /// <summary>
        /// Выведено ли уже предупреждение о вызове до подъёма хоста.
        /// </summary>
        private static bool _warnedNoHost;

        /// <summary>
        /// Поднят ли сейчас хост подсказок.
        /// </summary>
        public static bool IsReady => _host != null;

        /// <summary>
        /// Показывает подсказку из каталога по её идентификатору рядом с указанным якорем.
        /// </summary>
        public static void Show(
            object owner,
            string tooltipId,
            RectTransform anchor,
            TooltipPlacement placement = TooltipPlacement.Auto,
            params object[] formatArgs)
        {
            if (owner == null)
                throw new ArgumentNullException(nameof(owner));

            if (anchor == null)
                throw new ArgumentNullException(nameof(anchor));

            if (!TryGetHost(out var host))
                return;

            if (string.IsNullOrEmpty(tooltipId))
            {
                host.Hide(owner);
                return;
            }

            host.Show(new TooltipRequest(owner, tooltipId, anchor, placement, formatArgs));
        }

        /// <summary>
        /// Показывает готовые динамические данные в окне указанного каталога без записи в его списке.
        /// </summary>
        public static void ShowData<TViewData>(
            object owner,
            TooltipCatalog catalog,
            TViewData data,
            RectTransform anchor,
            TooltipPlacement placement = TooltipPlacement.Auto)
        {
            if (owner == null)
                throw new ArgumentNullException(nameof(owner));

            if (catalog == null)
                throw new ArgumentNullException(nameof(catalog));

            if (anchor == null)
                throw new ArgumentNullException(nameof(anchor));

            if (!TryGetHost(out var host))
                return;

            host.Show(new TooltipRequest(owner, catalog, data, anchor, placement));
        }

        /// <summary>
        /// Скрывает подсказку, если её запросил указанный владелец.
        /// </summary>
        public static void Hide(object owner)
        {
            if (owner == null || _host == null)
                return;

            _host.Hide(owner);
        }

        /// <summary>
        /// Безусловно скрывает активную подсказку и отменяет ожидающий показ.
        /// </summary>
        public static void HideAll()
        {
            if (_host == null)
                return;

            _host.HideAll();
        }

        /// <summary>
        /// Регистрирует единственный активный хост подсказок. Второй хост не регистрируется.
        /// </summary>
        internal static bool Register(TooltipHost host)
        {
            if (_host != null && _host != host)
            {
                Debug.LogError(
                    $"[Tooltips] Второй хост подсказок '{host.name}' не зарегистрирован: уже активен '{_host.name}'.",
                    host);
                return false;
            }

            _host = host;
            _warnedNoHost = false;
            return true;
        }

        /// <summary>
        /// Снимает регистрацию хоста при выключении или уничтожении.
        /// </summary>
        internal static void Unregister(TooltipHost host)
        {
            if (_host == host)
                _host = null;
        }

        /// <summary>
        /// Возвращает поднятый хост или выводит одно предупреждение в Play Mode, если хоста нет.
        /// </summary>
        private static bool TryGetHost(out TooltipHost host)
        {
            host = _host;

            if (host != null)
                return true;

            if (Application.isPlaying && !_warnedNoHost)
            {
                _warnedNoHost = true;
                Debug.LogWarning("[Tooltips] Подсказка запрошена до подъёма TooltipHost.");
            }

            return false;
        }
    }
}
