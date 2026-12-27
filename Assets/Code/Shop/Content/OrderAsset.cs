using System.Collections.Generic;
using Game.Modifiers;
using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Конфиг одного заказа: сцена диалога, правила отказа и штрафов, 1–4 гипотезы и 1–6 вариантов товаров.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Shop/Order", fileName = "Order")]
    public sealed class OrderAsset : ScriptableObject
    {
        /// <summary>
        /// Уникальный идентификатор заказа из каталога ключей.
        /// </summary>
        [SerializeField, Tooltip("Уникальный идентификатор заказа из каталога ключей.")]
        private string _id;

        /// <summary>
        /// Имя сцены диалога с гостем. Пусто — показывается панель-заглушка диалога.
        /// </summary>
        [SerializeField, Tooltip("Имя .nani-сцены диалога. Пусто — панель-заглушка диалога.")]
        private string _dialogScene;

        /// <summary>
        /// Разрешено ли игроку отказать гостю в обслуживании.
        /// </summary>
        [SerializeField, Tooltip("Можно ли отказать гостю в этом заказе.")]
        private bool _canRefuse;

        /// <summary>
        /// Штраф в монетах при отказе от обслуживания.
        /// </summary>
        [SerializeField, Min(0), Tooltip("Штраф в монетах при отказе.")]
        private int _refuseCoinsPenalty;

        /// <summary>
        /// Штраф в похоти при отказе от обслуживания.
        /// </summary>
        [SerializeField, Min(0), Tooltip("Штраф в похоти при отказе.")]
        private int _refuseLustPenalty;

        /// <summary>
        /// Штраф в монетах при уходе гостя (нулевое настроение или провал крафта).
        /// </summary>
        [SerializeField, Min(0), Tooltip("Штраф в монетах при провале обслуживания.")]
        private int _failCoinsPenalty;

        /// <summary>
        /// Штраф в похоти при уходе гостя (нулевое настроение или провал крафта).
        /// </summary>
        [SerializeField, Min(0), Tooltip("Штраф в похоти при провале обслуживания.")]
        private int _failLustPenalty;

        /// <summary>
        /// Необязательные сцены недовольного ухода конкретно для этого заказа.
        /// </summary>
        [SerializeField, Tooltip("Сцены ухода при провале. Если пусто — берутся у гостя или из конфига дня.")]
        private List<string> _leaveScenes = new List<string>();

        /// <summary>
        /// Варианты гипотез (от 1 до 4).
        /// </summary>
        [SerializeField, Tooltip("Варианты гипотез (от 1 до 4). Минимум одна допустимая или приоритетная.")]
        private List<OrderHypothesis> _hypotheses = new List<OrderHypothesis>();

        /// <summary>
        /// Общий список вариантов товаров заказа (до 6) для допустимых гипотез без своего списка.
        /// </summary>
        [SerializeField, Tooltip("Общий список товаров заказа (до 6) для гипотез без собственного списка.")]
        private List<OrderProductOption> _defaultProducts = new List<OrderProductOption>();

        /// <summary>
        /// Необязательные модификаторы параметров визита, заданные на уровне этого заказа.
        /// </summary>
        [SerializeField, Tooltip("Необязательные модификаторы параметров визита для этого заказа.")]
        private List<ModifierEntry> _visitModifiers = new List<ModifierEntry>();

        /// <summary>
        /// Опциональные предпочтения внешности Хорни (грин-флаги и ред-флаги) для этого конкретного заказа.
        /// </summary>
        [SerializeField, Tooltip("Опциональные предпочтения внешности Хорни (грин-флаги и ред-флаги) на уровне заказа.")]
        private List<GuestAppearancePreference> _appearancePreferences = new List<GuestAppearancePreference>();

        /// <summary>
        /// Уникальный идентификатор заказа.
        /// </summary>
        public string Id => _id;

        /// <summary>
        /// Имя сцены диалога с гостем.
        /// </summary>
        public string DialogScene => _dialogScene;

        /// <summary>
        /// Разрешён ли отказ от обслуживания.
        /// </summary>
        public bool CanRefuse => _canRefuse;

        /// <summary>
        /// Штраф в монетах при отказе.
        /// </summary>
        public int RefuseCoinsPenalty => _refuseCoinsPenalty;

        /// <summary>
        /// Штраф в похоти при отказе.
        /// </summary>
        public int RefuseLustPenalty => _refuseLustPenalty;

        /// <summary>
        /// Штраф в монетах при провале обслуживания.
        /// </summary>
        public int FailCoinsPenalty => _failCoinsPenalty;

        /// <summary>
        /// Штраф в похоти при провале обслуживания.
        /// </summary>
        public int FailLustPenalty => _failLustPenalty;

        /// <summary>Доступ к коллекции LeaveScenes без команд изменения.</summary>
        private ReadOnlyListCache<string> _leaveScenesView;

        /// <summary>Доступ к коллекции Hypotheses без команд изменения.</summary>
        private ReadOnlyListCache<OrderHypothesis> _hypothesesView;

        /// <summary>Доступ к коллекции DefaultProducts без команд изменения.</summary>
        private ReadOnlyListCache<OrderProductOption> _defaultProductsView;

        /// <summary>Доступ к коллекции VisitModifiers без команд изменения.</summary>
        private ReadOnlyListCache<ModifierEntry> _visitModifiersView;

        /// <summary>
        /// Сцены ухода при провале для этого заказа.
        /// </summary>
        public IReadOnlyList<string> LeaveScenes => _leaveScenesView.Read(_leaveScenes);

        /// <summary>Доступ к коллекции AppearancePreferences без команд изменения.</summary>
        private ReadOnlyListCache<GuestAppearancePreference> _appearancePreferencesView;

        /// <summary>
        /// Варианты гипотез заказа.
        /// </summary>
        public IReadOnlyList<OrderHypothesis> Hypotheses => _hypothesesView.Read(_hypotheses);

        /// <summary>
        /// Общий список товаров заказа.
        /// </summary>
        public IReadOnlyList<OrderProductOption> DefaultProducts => _defaultProductsView.Read(_defaultProducts);

        /// <summary>
        /// Необязательные модификаторы параметров визита, заданные на уровне этого заказа.
        /// </summary>
        public IReadOnlyList<ModifierEntry> VisitModifiers => _visitModifiersView.Read(_visitModifiers);

        /// <summary>
        /// Опциональные предпочтения внешности Хорни (грин-флаги и ред-флаги) на уровне этого заказа.
        /// </summary>
        public IReadOnlyList<GuestAppearancePreference> AppearancePreferences => _appearancePreferencesView.Read(_appearancePreferences);

        /// <summary>
        /// Возвращает действующий список товаров для указанной гипотезы: свой список гипотезы, если он не пуст,
        /// иначе общий список товаров заказа.
        /// </summary>
        public IReadOnlyList<OrderProductOption> GetProductsFor(OrderHypothesis hypothesis)
        {
            if (hypothesis != null && hypothesis.Products != null && hypothesis.Products.Count > 0)
                return hypothesis.Products;

            return DefaultProducts;
        }

        /// <summary>
        /// Заполняет поля заказа программно (используется при создании ассетов и в проверках).
        /// </summary>
        internal void Configure(
            string id,
            string dialogScene,
            bool canRefuse,
            int refuseCoinsPenalty,
            int refuseLustPenalty,
            int failCoinsPenalty,
            int failLustPenalty,
            IEnumerable<string> leaveScenes,
            IEnumerable<OrderHypothesis> hypotheses,
            IEnumerable<OrderProductOption> defaultProducts,
            IEnumerable<ModifierEntry> visitModifiers = null,
            IEnumerable<GuestAppearancePreference> appearancePreferences = null)
        {
            _id = id;
            _dialogScene = dialogScene ?? string.Empty;
            _canRefuse = canRefuse;
            _refuseCoinsPenalty = refuseCoinsPenalty < 0 ? 0 : refuseCoinsPenalty;
            _refuseLustPenalty = refuseLustPenalty < 0 ? 0 : refuseLustPenalty;
            _failCoinsPenalty = failCoinsPenalty < 0 ? 0 : failCoinsPenalty;
            _failLustPenalty = failLustPenalty < 0 ? 0 : failLustPenalty;
            _leaveScenes = leaveScenes != null ? new List<string>(leaveScenes) : new List<string>();
            _hypotheses = hypotheses != null ? new List<OrderHypothesis>(hypotheses) : new List<OrderHypothesis>();
            _defaultProducts = defaultProducts != null
                ? new List<OrderProductOption>(defaultProducts)
                : new List<OrderProductOption>();
            _visitModifiers = visitModifiers != null
                ? new List<ModifierEntry>(visitModifiers)
                : new List<ModifierEntry>();
            _appearancePreferences = appearancePreferences != null
                ? new List<GuestAppearancePreference>(appearancePreferences)
                : new List<GuestAppearancePreference>();
        }
    }
}
