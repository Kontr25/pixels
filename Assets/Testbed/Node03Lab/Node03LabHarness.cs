using System;
using System.Collections.Generic;
using System.Threading;
using Game.Economy;
using Game.Entry;
using Game.Host;
using Game.Ids;
using Game.Player;
using Game.Shop;
using Game.ShopView;
using StarterKit.Localization;
using StarterKit.Tooltips;
using StarterKit.UI;
using TMPro;
using UnityEngine;

namespace Game.Testbed.Node03Lab
{
    /// <summary>
    /// Временный тестовый стенд Узла 03 для ручной проверки в Play Mode:
    /// запускает день с тестовыми рецептами, вариантами «Ублажатора» (классический и с шипами),
    /// обычными, особыми и секретным ингредиентами, и даёт кнопки проверки программного API
    /// (выдать ингредиент, открыть в магазине, открыть/закрыть обмен валют, создать тупик).
    /// </summary>
    public sealed class Node03LabHarness : MonoBehaviour
    {
        /// <summary>
        /// Экран рабочего дня магазина на сцене стенда.
        /// </summary>
        [SerializeField] private ShopDayView _shopDayView;

        /// <summary>
        /// Справочник ключей стенда.
        /// </summary>
        [SerializeField] private IdCatalog _idCatalog;

        /// <summary>
        /// Стартовые валюты стенда.
        /// </summary>
        [SerializeField] private PlayerStartingDataAsset _startingData;

        /// <summary>
        /// Реестр гостей стенда.
        /// </summary>
        [SerializeField] private GuestCatalog _guestCatalog;

        /// <summary>
        /// Конфиг кампании стенда.
        /// </summary>
        [SerializeField] private CampaignConfig _campaignConfig;

        /// <summary>
        /// Каталог ингредиентов стенда.
        /// </summary>
        [SerializeField] private IngredientCatalog _ingredientCatalog;

        /// <summary>
        /// Конфиг экономики стенда.
        /// </summary>
        [SerializeField] private EconomyConfig _economyConfig;

        /// <summary>
        /// Каталог вида биомов стенда.
        /// </summary>
        [SerializeField] private BiomeLookCatalog _biomeLooks;

        /// <summary>
        /// Каталог вида гостей стенда.
        /// </summary>
        [SerializeField] private GuestLookCatalog _guestLooks;

        /// <summary>
        /// Каталог вида базовых товаров стенда.
        /// </summary>
        [SerializeField] private ProductLookCatalog _productLooks;

        /// <summary>
        /// Каталог вида вариантов товаров стенда.
        /// </summary>
        [SerializeField] private ProductVariantLookCatalog _variantLooks;

        /// <summary>
        /// Каталог вида ингредиентов стенда.
        /// </summary>
        [SerializeField] private IngredientLookCatalog _ingredientLooks;

        /// <summary>
        /// Идентификатор секретного ингредиента для кнопок проверки программного API.
        /// </summary>
        [SerializeField] private string _secretIngredientId = "lab_ing_secret";

        /// <summary>
        /// Кнопка программного API: выдать 1 секретный ингредиент на склад (без открытия в магазине).
        /// </summary>
        [SerializeField] private StateButton _grantSecretButton;

        /// <summary>
        /// Кнопка программного API: открыть секретный ингредиент для покупки в магазине (без выдачи на склад).
        /// </summary>
        [SerializeField] private StateButton _unlockSecretInShopButton;

        /// <summary>
        /// Кнопка программного API: переключить открытость обмена валют.
        /// </summary>
        [SerializeField] private StateButton _toggleExchangeButton;

        /// <summary>
        /// Кнопка стенда: добавить валюты (+50 монет, +5 похоти) для проверки покупок и обмена.
        /// </summary>
        [SerializeField] private StateButton _addCurrenciesButton;

        /// <summary>
        /// Кнопка стенда: обнулить склад и валюты для проверки ресурсного тупика.
        /// </summary>
        [SerializeField] private StateButton _forceDeadlockButton;

        /// <summary>
        /// Текстовое поле сводки текущего состояния склада и флагов на стенде.
        /// </summary>
        [SerializeField] private TMP_Text _statusText;

        /// <summary>
        /// Хозяин игры стенда.
        /// </summary>
        private GameHost _host;

        /// <summary>
        /// Контроллер дня магазина стенда.
        /// </summary>
        private ShopDayController _controller;

        /// <summary>
        /// Запускает тестовую сессию дня и подписывается на кнопки стенда.
        /// </summary>
        private void Start()
        {
            if (_startingData == null || _shopDayView == null)
            {
                Debug.LogError("Node03LabHarness: не назначены стартовые данные или ShopDayView.", this);
                return;
            }

            _host = new GameHost(new LabScenePlayer(), _startingData, new LabMemoryStorage());
            _host.AttachSection(new ShopNoRepeatSection());
            _host.AttachSection(new ProgressionSection());
            var startInv = _economyConfig != null
                ? _economyConfig.CreateStartingSnapshot()
                : new InventorySnapshot();
            _host.AttachSection(new InventorySection(startInv));

            _controller = new ShopDayController(
                _host,
                _idCatalog,
                _guestCatalog,
                _campaignConfig,
                _ingredientCatalog,
                _economyConfig,
                _biomeLooks,
                _guestLooks,
                _productLooks,
                _variantLooks,
                _ingredientLooks,
                LoadViewAsync,
                UnloadViewAsync,
                view => new StubCraftMode(view, _economyConfig));

            _host.CurrenciesChanged += OnCurrenciesChanged;
            _controller.ResourceShop.InventoryOrCurrenciesChanged += RefreshStatus;

            if (_grantSecretButton != null)
                _grantSecretButton.Clicked += OnGrantSecretClicked;

            if (_unlockSecretInShopButton != null)
                _unlockSecretInShopButton.Clicked += OnUnlockSecretInShopClicked;

            if (_toggleExchangeButton != null)
                _toggleExchangeButton.Clicked += OnToggleExchangeClicked;

            if (_addCurrenciesButton != null)
                _addCurrenciesButton.Clicked += OnAddCurrenciesClicked;

            if (_forceDeadlockButton != null)
                _forceDeadlockButton.Clicked += OnForceDeadlockClicked;

            StartLabAfterCheckAsync();
        }

        /// <summary>
        /// Дожидается стартовой проверки пустого хранилища и запускает тестовую кампанию стенда.
        /// </summary>
        private async void StartLabAfterCheckAsync()
        {
            while (_host != null && _host.IsCheckingAutosave)
                await Awaitable.NextFrameAsync(destroyCancellationToken);

            if (_host == null)
                return;

            _host.StartNewGame();
            RefreshStatus();
        }

        /// <summary>
        /// Снимает подписки и освобождает контроллер при уничтожении стенда.
        /// </summary>
        private void OnDestroy()
        {
            if (_grantSecretButton != null)
                _grantSecretButton.Clicked -= OnGrantSecretClicked;

            if (_unlockSecretInShopButton != null)
                _unlockSecretInShopButton.Clicked -= OnUnlockSecretInShopClicked;

            if (_toggleExchangeButton != null)
                _toggleExchangeButton.Clicked -= OnToggleExchangeClicked;

            if (_addCurrenciesButton != null)
                _addCurrenciesButton.Clicked -= OnAddCurrenciesClicked;

            if (_forceDeadlockButton != null)
                _forceDeadlockButton.Clicked -= OnForceDeadlockClicked;

            if (_controller != null)
            {
                _controller.ResourceShop.InventoryOrCurrenciesChanged -= RefreshStatus;
                _controller.Dispose();
            }

            if (_host != null)
                _host.CurrenciesChanged -= OnCurrenciesChanged;
        }

        /// <summary>
        /// Возвращает экран дня, размещённый прямо на сцене стенда.
        /// </summary>
        private Awaitable<ShopDayView> LoadViewAsync(CancellationToken cancellationToken)
        {
            var source = new AwaitableCompletionSource<ShopDayView>();
            source.SetResult(_shopDayView);
            return source.Awaitable;
        }

        /// <summary>
        /// Заглушка выгрузки экрана на сцене стенда.
        /// </summary>
        private static Awaitable UnloadViewAsync()
        {
            var source = new AwaitableCompletionSource();
            source.SetResult();
            return source.Awaitable;
        }

        /// <summary>
        /// Обновляет сводку при изменении валют.
        /// </summary>
        private void OnCurrenciesChanged(int coins, int lust) => RefreshStatus();

        /// <summary>
        /// Выдаёт 1 штуку секретного ингредиента на склад без открытия в магазине.
        /// </summary>
        private void OnGrantSecretClicked(StateButton button)
        {
            _controller.ResourceShop.GrantIngredient(_secretIngredientId, 1);
            RefreshStatus();
        }

        /// <summary>
        /// Открывает секретный ингредиент для покупки в магазине без добавления на склад.
        /// </summary>
        private void OnUnlockSecretInShopClicked(StateButton button)
        {
            _controller.ResourceShop.UnlockIngredientForShop(_secretIngredientId);
            RefreshStatus();
        }

        /// <summary>
        /// Переключает доступность обмена валют.
        /// </summary>
        private void OnToggleExchangeClicked(StateButton button)
        {
            var unlocked = _host.ReadSection<InventorySection, bool>(s => s.IsCurrencyExchangeUnlocked);
            _controller.ResourceShop.SetCurrencyExchangeUnlocked(!unlocked);
            RefreshStatus();
        }

        /// <summary>
        /// Начисляет тестовые валюты игроку.
        /// </summary>
        private void OnAddCurrenciesClicked(StateButton button)
        {
            _host.ChangeTogether(() => _host.ApplyCurrenciesDelta(50, 5), writeAutosave: false);
            RefreshStatus();
        }

        /// <summary>
        /// Обнуляет валюты и все остатки склада для ручной проверки ресурсного тупика.
        /// </summary>
        private void OnForceDeadlockClicked(StateButton button)
        {
            _host.ChangeTogether(() =>
            {
                _host.ApplyCurrenciesDelta(-_host.Coins, -_host.Lust);
                _host.ChangeSection<InventorySection>(inv =>
                {
                    var items = inv.ReadCopy();

                    for (var index = 0; index < items.Length; index++)
                        inv.TakeUpTo(items[index].IngredientId, items[index].Amount);
                });
            }, writeAutosave: false);
            RefreshStatus();
        }

        /// <summary>
        /// Обновляет текстовую сводку склада и флагов на панели стенда.
        /// </summary>
        private void RefreshStatus()
        {
            if (_statusText == null || _host == null)
                return;

            var inv = _host.ReadSection<InventorySection, InventorySection>(s => s);
            var items = inv.ReadCopy();
            var parts = new List<string>();

            for (var index = 0; index < items.Length; index++)
                parts.Add($"{items[index].IngredientId}={items[index].Amount}");

            var stockText = parts.Count > 0 ? string.Join(", ", parts) : "-";
            var secretOpen = inv.IsUnlockedForShop(_secretIngredientId);
            _statusText.text =
                $"Stock: [{stockText}] | SecretShop: {secretOpen} | Exchange: {inv.IsCurrencyExchangeUnlocked}";
        }

        /// <summary>
        /// Простой проигрыватель сцен в памяти для сцены стенда без Naninovel.
        /// </summary>
        private sealed class LabScenePlayer : IScenePlayer
        {
            /// <summary>
            /// Буфер переменных сценария стенда.
            /// </summary>
            private readonly Dictionary<string, SceneVariable> _variables = new Dictionary<string, SceneVariable>();

            /// <summary>
            /// Немедленно завершает проигрывание сцены.
            /// </summary>
            public Awaitable<bool> Play(string scene)
            {
                var source = new AwaitableCompletionSource<bool>();
                source.SetResult(true);
                return source.Awaitable;
            }

            /// <summary>
            /// Заглушка паузы сцены.
            /// </summary>
            public void Hold(bool pause)
            {
            }

            /// <summary>
            /// Заглушка остановки сцены.
            /// </summary>
            public void Stop()
            {
            }

            /// <summary>
            /// Мгновенно завершает прерывание сцены без очистки переменных.
            /// </summary>
            public Awaitable StopAndHideAsync()
            {
                var source = new AwaitableCompletionSource();
                source.SetResult();
                return source.Awaitable;
            }

            /// <summary>
            /// Очищает переменные сценария.
            /// </summary>
            public Awaitable Reset()
            {
                _variables.Clear();
                var source = new AwaitableCompletionSource();
                source.SetResult();
                return source.Awaitable;
            }

            /// <summary>
            /// Читает переменную сценария.
            /// </summary>
            public bool TryReadVariable(string name, out SceneVariable variable) =>
                _variables.TryGetValue(name, out variable);

            /// <summary>
            /// Записывает переменную сценария.
            /// </summary>
            public void WriteVariable(SceneVariable variable) => _variables[variable.Name] = variable;

            /// <summary>
            /// Возвращает все переменные сценария.
            /// </summary>
            public IReadOnlyList<SceneVariable> TakeVariables() => new List<SceneVariable>(_variables.Values);

            /// <summary>
            /// Восстанавливает переменные сценария.
            /// </summary>
            public void RestoreVariables(IReadOnlyList<SceneVariable> variables)
            {
                _variables.Clear();

                if (variables == null)
                    return;

                for (var index = 0; index < variables.Count; index++)
                    _variables[variables[index].Name] = variables[index];
            }
        }

        /// <summary>
        /// Хранилище сохранений в памяти для ручной проверки на стенде без записи на диск.
        /// </summary>
        private sealed class LabMemoryStorage : IPlayerStateStorage
        {
            /// <summary>
            /// Снимок автосохранения в памяти.
            /// </summary>
            private PlayerStateSnapshot _autosave;

            /// <summary>
            /// Снимок начала финального дня в памяти.
            /// </summary>
            private PlayerStateSnapshot _finalDay;

            /// <summary>
            /// Проверяет наличие автосохранения.
            /// </summary>
            public Awaitable<bool> HasAutosaveAsync() => Completed(_autosave != null);

            /// <summary>
            /// Читает автосохранение.
            /// </summary>
            public Awaitable<PlayerStateRead> ReadAutosaveAsync() =>
                Completed(_autosave == null
                    ? PlayerStateRead.Missing()
                    : PlayerStateRead.Ok(_autosave));

            /// <summary>
            /// Записывает автосохранение.
            /// </summary>
            public Awaitable<bool> WriteAutosaveAsync(PlayerStateSnapshot snapshot)
            {
                _autosave = snapshot;
                return Completed(true);
            }

            /// <summary>
            /// Читает точку начала финального дня.
            /// </summary>
            public Awaitable<PlayerStateRead> ReadFinalDayStartAsync() =>
                Completed(_finalDay == null
                    ? PlayerStateRead.Missing()
                    : PlayerStateRead.Ok(_finalDay));

            /// <summary>
            /// Записывает точку начала финального дня.
            /// </summary>
            public Awaitable<bool> WriteFinalDayStartAsync(PlayerStateSnapshot snapshot)
            {
                _finalDay = snapshot;
                return Completed(true);
            }

            /// <summary>
            /// Читает контрольную точку.
            /// </summary>
            public Awaitable<PlayerStateRead> ReadCheckpointAsync(string checkpointId) =>
                Completed(PlayerStateRead.Missing());

            /// <summary>
            /// Записывает контрольную точку.
            /// </summary>
            public Awaitable<bool> WriteCheckpointAsync(string checkpointId, PlayerStateSnapshot snapshot) =>
                Completed(true);

            /// <summary>
            /// Удаляет контрольную точку.
            /// </summary>
            public Awaitable<bool> DeleteCheckpointAsync(string checkpointId) => Completed(true);

            /// <summary>
            /// Очищает все сохранения стенда.
            /// </summary>
            public Awaitable<bool> ClearAllAsync()
            {
                _autosave = null;
                _finalDay = null;
                return Completed(true);
            }

            /// <summary>
            /// Возвращает завершённый <see cref="Awaitable{T}"/> с указанным результатом.
            /// </summary>
            private static Awaitable<T> Completed<T>(T value)
            {
                var source = new AwaitableCompletionSource<T>();
                source.SetResult(value);
                return source.Awaitable;
            }
        }
    }
}
