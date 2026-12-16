using System;
using System.Collections.Generic;
using Game.Modifiers;

namespace Game.Shop
{
    /// <summary>
    /// Чистая машина состояний обслуживания одного гостя: диалог, выбор гипотезы, выбор товара,
    /// крафт, расчёт награды с учётом приоритетных веток, снижение настроения и выбор реплики/сцены ухода.
    /// </summary>
    public sealed class ServiceSession
    {
        /// <summary>
        /// Корневой конфиг кампании (множитель идеальной награды и запасные сцены/реплики ухода).
        /// </summary>
        private readonly CampaignConfig _campaignConfig;

        /// <summary>
        /// Зафиксированный снимок эффективных параметров текущего визита (настроение, штраф, награды, расход).
        /// </summary>
        private readonly VisitParameters _visitParameters;

        /// <summary>
        /// Генератор случайных чисел для выбора сцены или реплики ухода.
        /// </summary>
        private readonly Random _random;

        /// <summary>
        /// Индексы гипотез, отброшенных после неверного подтверждения.
        /// </summary>
        private readonly HashSet<int> _rejectedHypothesisIndices = new HashSet<int>();

        /// <summary>
        /// Индексы товаров, отброшенных после неверного выбора.
        /// </summary>
        private readonly HashSet<int> _rejectedProductIndices = new HashSet<int>();

        /// <summary>
        /// Создаёт сессию обслуживания с базовыми параметрами кампании без модификаторов.
        /// </summary>
        public ServiceSession(OrderAsset order, GuestAsset guest, CampaignConfig campaignConfig, Random random = null)
            : this(order, guest, campaignConfig, null, random)
        {
        }

        /// <summary>
        /// Создаёт сессию обслуживания для указанного заказа, гостя, конфига кампании и снимка параметров визита.
        /// </summary>
        public ServiceSession(
            OrderAsset order,
            GuestAsset guest,
            CampaignConfig campaignConfig,
            VisitParameters visitParameters,
            Random random = null)
        {
            Order = order != null ? order : throw new ArgumentNullException(nameof(order));
            Guest = guest != null ? guest : throw new ArgumentNullException(nameof(guest));
            _campaignConfig = campaignConfig != null ? campaignConfig : throw new ArgumentNullException(nameof(campaignConfig));
            _visitParameters = visitParameters ?? VisitParameters.CreateDefault(_campaignConfig);
            _random = random ?? new Random();
            MoodMax = _visitParameters.MoodMax;
            Mood = _visitParameters.StartMood;
            Phase = ServicePhase.Dialog;
            SelectedHypothesisIndex = -1;
            ActiveProducts = Array.Empty<OrderProductOption>();
        }

        /// <summary>
        /// Изменились фаза, настроение, выделение или отброшенные варианты сессии.
        /// </summary>
        public event Action StateChanged;

        /// <summary>
        /// Обслуживаемый заказ.
        /// </summary>
        public OrderAsset Order { get; }

        /// <summary>
        /// Тип обслуживаемого гостя.
        /// </summary>
        public GuestAsset Guest { get; }

        /// <summary>
        /// Зафиксированные эффективные параметры этого визита.
        /// </summary>
        public VisitParameters Parameters => _visitParameters;

        /// <summary>
        /// Текущая фаза обслуживания.
        /// </summary>
        public ServicePhase Phase { get; private set; }

        /// <summary>
        /// Текущее настроение гостя (от нуля до <see cref="MoodMax"/>).
        /// </summary>
        public int Mood { get; private set; }

        /// <summary>
        /// Максимальное настроение гостя для этого дня.
        /// </summary>
        public int MoodMax { get; }

        /// <summary>
        /// Индекс временно выделенной гипотезы или −1, если ничего не выделено.
        /// </summary>
        public int SelectedHypothesisIndex { get; private set; }

        /// <summary>
        /// Индексы отброшенных неверных гипотез.
        /// </summary>
        public IReadOnlyCollection<int> RejectedHypothesisIndices => _rejectedHypothesisIndices;

        /// <summary>
        /// Индексы отброшенных неверных товаров.
        /// </summary>
        public IReadOnlyCollection<int> RejectedProductIndices => _rejectedProductIndices;

        /// <summary>
        /// Подтверждённая гипотеза (заполнена начиная с этапа выбора товара).
        /// </summary>
        public OrderHypothesis ChosenHypothesis { get; private set; }

        /// <summary>
        /// Активный список товаров для выбранной гипотезы.
        /// </summary>
        public IReadOnlyList<OrderProductOption> ActiveProducts { get; private set; }

        /// <summary>
        /// Выбранная опция товара (заполнена начиная с этапа крафта).
        /// </summary>
        public OrderProductOption ChosenProductOption { get; private set; }

        /// <summary>
        /// Итог обслуживания (формируется перед показом реакции/ухода или при отказе).
        /// </summary>
        public ServiceOutcome Outcome { get; private set; }

        /// <summary>
        /// Достигла ли сессия терминального состояния.
        /// </summary>
        public bool IsTerminal =>
            Phase == ServicePhase.Completed
            || Phase == ServicePhase.Failed
            || Phase == ServicePhase.Refused;

        /// <summary>
        /// Завершает фазу диалога: переводит сессию в отказ или на выбор гипотезы.
        /// </summary>
        public void CompleteDialog(bool refused)
        {
            if (Phase != ServicePhase.Dialog)
                return;

            if (refused && Order.CanRefuse)
            {
                Outcome = new ServiceOutcome(
                    ServiceResultKind.Refused,
                    string.Empty,
                    -Order.RefuseCoinsPenalty,
                    -Order.RefuseLustPenalty,
                    string.Empty,
                    string.Empty,
                    string.Empty,
                    string.Empty);
                Phase = ServicePhase.Refused;
                StateChanged?.Invoke();
                return;
            }

            if (refused && !Order.CanRefuse)
                UnityEngine.Debug.LogWarning(
                    $"Заказ '{Order.Id}': сценарий передал отказ, но в конфиге заказа запрещён отказ (CanRefuse = false). Отказ проигнорирован.");

            SelectedHypothesisIndex = -1;
            Phase = ServicePhase.HypothesisSelection;
            StateChanged?.Invoke();
        }

        /// <summary>
        /// Свободно переключает выделение доступной гипотезы до нажатия «Продолжить».
        /// </summary>
        public void SelectHypothesis(int index)
        {
            if (Phase != ServicePhase.HypothesisSelection)
                return;

            if (index < 0 || index >= Order.Hypotheses.Count || _rejectedHypothesisIndices.Contains(index))
                return;

            if (SelectedHypothesisIndex == index)
                return;

            SelectedHypothesisIndex = index;
            StateChanged?.Invoke();
        }

        /// <summary>
        /// Проверяет выделенную гипотезу: ошибочная снимает настроение и блокируется, верная открывает выбор товара.
        /// </summary>
        public void ConfirmHypothesis()
        {
            if (Phase != ServicePhase.HypothesisSelection)
                return;

            var index = SelectedHypothesisIndex;

            if (index < 0 || index >= Order.Hypotheses.Count || _rejectedHypothesisIndices.Contains(index))
                return;

            var hypothesis = Order.Hypotheses[index];

            if (hypothesis.Role == DeductionOptionRole.Wrong)
            {
                _rejectedHypothesisIndices.Add(index);
                SelectedHypothesisIndex = -1;
                ApplyWrongChoicePenalty();
                StateChanged?.Invoke();
                return;
            }

            ChosenHypothesis = hypothesis;
            ActiveProducts = Order.GetProductsFor(hypothesis);
            _rejectedProductIndices.Clear();
            Phase = ServicePhase.ProductSelection;
            StateChanged?.Invoke();
        }

        /// <summary>
        /// Проверяет нажатый товар: ошибочный снимает настроение и блокируется, верный переводит к крафту.
        /// </summary>
        public void SelectProduct(int index)
        {
            if (Phase != ServicePhase.ProductSelection)
                return;

            if (index < 0 || index >= ActiveProducts.Count || _rejectedProductIndices.Contains(index))
                return;

            var option = ActiveProducts[index];

            if (option.Role == DeductionOptionRole.Wrong)
            {
                _rejectedProductIndices.Add(index);
                ApplyWrongChoicePenalty();
                StateChanged?.Invoke();
                return;
            }

            ChosenProductOption = option;
            Phase = ServicePhase.Crafting;
            StateChanged?.Invoke();
        }

        /// <summary>
        /// Принимает исход режима крафта: вычисляет награду при успехе или переводит в уход при провале.
        /// Отмена крафта не формирует итог и оставляет решение контроллеру дня.
        /// </summary>
        public void CompleteCraft(CraftOutcomeKind craftOutcome)
        {
            CompleteCraft(new CraftResult(craftOutcome));
        }

        /// <summary>
        /// Принимает результат режима крафта вместе со списком фактически потраченных ингредиентов:
        /// вычисляет награду при успехе или переводит в уход при провале.
        /// Отмена крафта не формирует итог и оставляет решение контроллеру дня.
        /// </summary>
        public void CompleteCraft(CraftResult craftResult)
        {
            if (Phase != ServicePhase.Crafting || craftResult.Outcome == CraftOutcomeKind.Cancelled)
                return;

            if (craftResult.Outcome == CraftOutcomeKind.Failed)
            {
                EnterFailureReaction(ServiceResultKind.FailedCraft, craftResult.ConsumedIngredients);
                StateChanged?.Invoke();
                return;
            }

            var isIdeal = ChosenHypothesis.Role == DeductionOptionRole.Priority
                || ChosenProductOption.Role == DeductionOptionRole.Priority;
            var multiplier = isIdeal ? (double)_campaignConfig.PriorityRewardMultiplier : 1d;
            var baseCoins = ChosenProductOption.CoinsReward * multiplier;
            var baseLust = ChosenProductOption.LustReward * multiplier;
            var coins = ModifierEvaluator.EvaluateRoundedInt(
                baseCoins,
                _visitParameters.CoinsPercentSum,
                _visitParameters.CoinsFlatSum,
                0,
                int.MaxValue);
            var lust = ModifierEvaluator.EvaluateRoundedInt(
                baseLust,
                _visitParameters.LustPercentSum,
                _visitParameters.LustFlatSum,
                0,
                int.MaxValue);

            Outcome = new ServiceOutcome(
                isIdeal ? ServiceResultKind.SuccessIdeal : ServiceResultKind.SuccessRegular,
                ChosenProductOption.Product.Id,
                coins,
                lust,
                ChosenProductOption.ReactionScene,
                ChosenProductOption.ExtraDialogScene,
                string.Empty,
                string.Empty,
                ChosenProductOption.VariantId,
                craftResult.ConsumedIngredients);
            Phase = ServicePhase.Reaction;
            StateChanged?.Invoke();
        }

        /// <summary>
        /// Завершает этап выбора товара контролируемым провалом при ресурсном тупике:
        /// применяет штраф провала и выбирает сцену или реплику недовольного ухода без списания ингредиентов.
        /// </summary>
        public void FailByNoResources()
        {
            if (Phase != ServicePhase.ProductSelection)
                return;

            EnterFailureReaction(ServiceResultKind.FailedNoResources, Array.Empty<RecipeIngredient>());
            StateChanged?.Invoke();
        }

        /// <summary>
        /// Завершает активную фазу обслуживания (диалог, выбор гипотезы, выбор товара или крафт) провалом по таймауту:
        /// применяет штраф провала заказа и выбирает сцену или реплику ухода с пустым списком расхода ингредиентов (Inv-3, Inv-6).
        /// На фазе реакции или в терминальной фазе игнорируется и возвращает ложь.
        /// </summary>
        public bool FailByTimeout()
        {
            var canTimeout = Phase == ServicePhase.Dialog
                || Phase == ServicePhase.HypothesisSelection
                || Phase == ServicePhase.ProductSelection
                || Phase == ServicePhase.Crafting;

            if (!canTimeout)
                return false;

            EnterFailureReaction(ServiceResultKind.FailedTimeout, Array.Empty<RecipeIngredient>());
            StateChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Завершает фазу реакции или ухода и переводит сессию в терминальное состояние.
        /// </summary>
        public void CompleteReaction()
        {
            if (Phase != ServicePhase.Reaction || Outcome == null)
                return;

            Phase = Outcome.ResultKind == ServiceResultKind.SuccessRegular
                || Outcome.ResultKind == ServiceResultKind.SuccessIdeal
                ? ServicePhase.Completed
                : ServicePhase.Failed;
            StateChanged?.Invoke();
        }

        /// <summary>
        /// Снижает настроение за ошибку на итоговый штраф визита и при падении до нуля немедленно переводит обслуживание в уход.
        /// </summary>
        private void ApplyWrongChoicePenalty()
        {
            Mood = Math.Max(0, Mood - _visitParameters.WrongChoiceMoodPenalty);

            if (Mood == 0)
                EnterFailureReaction(ServiceResultKind.FailedMood, Array.Empty<RecipeIngredient>());
        }

        /// <summary>
        /// Формирует итог провала со случайной сценой или репликой ухода и переходит к фазе реакции.
        /// </summary>
        private void EnterFailureReaction(
            ServiceResultKind failureKind,
            IReadOnlyList<RecipeIngredient> consumedIngredients)
        {
            var leaveScene = PickRandomNonEmpty(
                Order.LeaveScenes,
                Guest.DefaultLeaveScenes,
                _campaignConfig.FallbackLeaveScenes);
            var leaveTextKey = string.IsNullOrEmpty(leaveScene)
                ? PickRandomNonEmpty(Guest.DefaultLeaveTextKeys, _campaignConfig.FallbackLeaveTextKeys)
                : string.Empty;

            Outcome = new ServiceOutcome(
                failureKind,
                ChosenProductOption != null && ChosenProductOption.Product != null
                    ? ChosenProductOption.Product.Id
                    : string.Empty,
                -Order.FailCoinsPenalty,
                -Order.FailLustPenalty,
                string.Empty,
                string.Empty,
                leaveScene,
                leaveTextKey,
                ChosenProductOption != null ? ChosenProductOption.VariantId : string.Empty,
                consumedIngredients);
            Phase = ServicePhase.Reaction;
        }

        /// <summary>
        /// Выбирает случайную непустую строку из первого непустого источника по порядку приоритета.
        /// </summary>
        private string PickRandomNonEmpty(params IReadOnlyList<string>[] sources)
        {
            var candidates = new List<string>();

            for (var sourceIndex = 0; sourceIndex < sources.Length; sourceIndex++)
            {
                var source = sources[sourceIndex];

                if (source == null)
                    continue;

                candidates.Clear();

                for (var index = 0; index < source.Count; index++)
                    if (!string.IsNullOrWhiteSpace(source[index]))
                        candidates.Add(source[index]);

                if (candidates.Count > 0)
                    return candidates[_random.Next(candidates.Count)];
            }

            return string.Empty;
        }
    }
}
