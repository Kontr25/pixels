using System;
using System.Collections.Generic;
using System.Threading;
using Game.Host;
using Game.Shop;
using UnityEngine;

namespace Game.Entry
{
    /// <summary>
    /// Вспомогательная подготовка и восстановление рабочего дня кампании:
    /// сборка новой очереди со спокойной точкой 1 и служебной точкой финала, а также
    /// восстановление сохранённого дня с атомарным зажатием индексов (Inv-1) и резервной пересборкой хвоста (Inv-5).
    /// </summary>
    internal sealed class ShopCampaignDayPreparer
    {
        /// <summary>
        /// Хозяин игры.
        /// </summary>
        private readonly GameHost _host;

        /// <summary>
        /// Упорядоченный список биомов кампании.
        /// </summary>
        private readonly IReadOnlyList<BiomeConfig> _biomes;

        /// <summary>
        /// Предварительно собранный индекс фиксированных заказов кампании для восстановления очереди.
        /// </summary>
        private readonly IReadOnlyDictionary<string, OrderAsset> _fixedOrders;

        /// <summary>
        /// Реестр гостей магазина.
        /// </summary>
        private readonly GuestCatalog _guestCatalog;

        /// <summary>
        /// Генератор случайных чисел.
        /// </summary>
        private readonly System.Random _random;

        /// <summary>
        /// Создаёт помощника подготовки и восстановления дня по списку биомов кампании.
        /// </summary>
        public ShopCampaignDayPreparer(
            GameHost host,
            IReadOnlyList<BiomeConfig> biomes,
            GuestCatalog guestCatalog,
            System.Random random)
        {
            _host = host;
            _biomes = biomes ?? Array.Empty<BiomeConfig>();
            _fixedOrders = DayQueueBuilder.CollectFixedOrders(_biomes);
            _guestCatalog = guestCatalog;
            _random = random;
        }

        /// <summary>
        /// Восстанавливает сохранённый день из <see cref="ProgressionSection"/> без лишних записей на диск:
        /// зажимает индексы (Inv-1) атомарно со стартом дня и пересобирает остаток при удалённых конфигах (Inv-5).
        /// </summary>
        public async Awaitable<PreparedDayContext> RestoreDayAsync(CancellationToken cancellationToken)
        {
            var state = _host.ReadSection<ProgressionSection, RestoredProgressionData>(ReadProgressionData);
            var (clampedBiome, clampedDay) = ProgressionSection.ResolveDay(_biomes, state.BiomeIndex, state.DayIndex);

            if (clampedBiome != state.BiomeIndex || clampedDay != state.DayIndex)
            {
                Debug.LogWarning(
                    $"Сохранённые индексы кампании вышли за пределы актуальной кампании и были зажаты к биому {clampedBiome + 1}.");
                return await StartFreshDayAsync(clampedBiome, clampedDay, cancellationToken);
            }

            if (state.Stage == DayProgressStage.NotStarted)
                return await StartFreshDayAsync(state.BiomeIndex, state.DayIndex, cancellationToken);

            var biome = _biomes[state.BiomeIndex];
            var dayConfig = biome.Days[state.DayIndex];
            var isFinalDay = IsFinalCampaignDay(state.BiomeIndex, state.DayIndex);

            if (state.Stage == DayProgressStage.DayCompleted || state.NextVisitIndex >= state.ActiveVisits.Count)
            {
                var completedSession = new ShopDaySession(
                    dayConfig,
                    Array.Empty<PlannedVisit>(),
                    state.ActiveVisits.Count);
                return new PreparedDayContext(state.BiomeIndex, state.DayIndex, biome, dayConfig, isFinalDay, completedSession);
            }

            var finalMorning = isFinalDay && state.Stage == DayProgressStage.MorningPending && state.NextVisitIndex == 0;
            var restored = DayQueueBuilder.TryRestoreVisits(
                state.ActiveVisits,
                state.NextVisitIndex,
                _fixedOrders,
                _guestCatalog,
                out var remainingVisits);
            if (!restored)
            {
                var remainingCount = state.ActiveVisits.Count - state.NextVisitIndex;
                Debug.LogWarning(
                    $"Часть сохранённой очереди дня '{dayConfig.DayId}' ссылается на удалённые конфиги: пересобрано {remainingCount} оставшихся визитов.");

                remainingVisits = BuildQueue(
                    (progression, decks) => progression.RebuildRemaining(biome, _guestCatalog, decks, _random),
                    writeAutosave: !finalMorning);
            }

            var needsRetry = !cancellationToken.IsCancellationRequested
                && finalMorning
                && !await (restored
                    ? _host.EnsureFinalDayStartSavedAsync()
                    : _host.SaveFinalDayStartAndAutosaveAsync());

            var session = new ShopDaySession(
                dayConfig,
                remainingVisits,
                state.NextVisitIndex);

            return new PreparedDayContext(state.BiomeIndex, state.DayIndex, biome, dayConfig, isFinalDay, session, needsRetry);
        }

        /// <summary>
        /// Внутри одной группы <see cref="GameHost.ChangeTogether"/> запускает новый день через
        /// <see cref="ProgressionSection.StartDay"/> и фиксирует спокойную точку 1; для финального дня
        /// записывает автосохранение и точку 1Б одной операцией в очереди без лишнего окна ошибки.
        /// </summary>
        public async Awaitable<PreparedDayContext> StartFreshDayAsync(
            int biomeIndex,
            int dayIndex,
            CancellationToken cancellationToken)
        {
            var biome = _biomes[biomeIndex];
            var dayConfig = biome.Days[dayIndex];
            var isFinalDay = IsFinalCampaignDay(biomeIndex, dayIndex);
            var visits = BuildQueue(
                (progression, decks) => progression.StartDay(biomeIndex, dayIndex, biome, _guestCatalog, decks, _random),
                writeAutosave: !isFinalDay);

            var needsRetry = !cancellationToken.IsCancellationRequested
                && isFinalDay
                && !await _host.SaveFinalDayStartAndAutosaveAsync();

            var session = new ShopDaySession(dayConfig, visits);
            return new PreparedDayContext(biomeIndex, dayIndex, biome, dayConfig, isFinalDay, session, needsRetry);
        }

        /// <summary>Объединяет прогрессию и колоды в одну спокойную точку для обоих вариантов сборки.</summary>
        private List<PlannedVisit> BuildQueue(
            Func<ProgressionSection, ShopNoRepeatSection, List<PlannedVisit>> build, bool writeAutosave)
        {
            List<PlannedVisit> visits = null;
            var committed = _host.ChangeTogether(
                () => visits = _host.ChangeSection<ProgressionSection, List<PlannedVisit>>(progression =>
                    _host.ChangeSection<ShopNoRepeatSection, List<PlannedVisit>>(decks => build(progression, decks))),
                writeAutosave);

            if (!committed || visits == null)
                throw new InvalidOperationException("Не удалось зафиксировать очередь рабочего дня.");

            return visits;
        }

        /// <summary>
        /// Является ли указанная пара индексов последним днём последнего биома кампании.
        /// </summary>
        private bool IsFinalCampaignDay(int biomeIndex, int dayIndex)
        {
            var lastBiome = _biomes.Count - 1;
            return biomeIndex == lastBiome && dayIndex == _biomes[lastBiome].Days.Count - 1;
        }

        /// <summary>
        /// Снимает плоские данные прогрессии из секции игрока для восстановления сессии.
        /// </summary>
        private static RestoredProgressionData ReadProgressionData(ProgressionSection section)
        {
            return new RestoredProgressionData(
                section.BiomeIndex,
                section.DayIndex,
                section.DayStage,
                section.NextVisitIndex,
                new List<PlannedVisitSnapshot>(section.ActiveDayVisits));
        }

        /// <summary>
        /// Подготовленный контекст одного рабочего дня для выполнения в цикле контроллера.
        /// </summary>
        internal readonly struct PreparedDayContext
        {
            /// <summary>
            /// Создаёт контекст подготовленного рабочего дня.
            /// </summary>
            public PreparedDayContext(
                int biomeIndex,
                int dayIndex,
                BiomeConfig biome,
                ShopDayConfig dayConfig,
                bool isFinalCampaignDay,
                ShopDaySession session,
                bool needsFinalDayRetry = false)
            {
                BiomeIndex = biomeIndex;
                DayIndex = dayIndex;
                Biome = biome;
                DayConfig = dayConfig;
                IsFinalCampaignDay = isFinalCampaignDay;
                Session = session;
                NeedsFinalDayRetry = needsFinalDayRetry;
            }

            /// <summary>
            /// 0-based индекс биома.
            /// </summary>
            public int BiomeIndex { get; }

            /// <summary>
            /// 0-based индекс дня внутри биома.
            /// </summary>
            public int DayIndex { get; }

            /// <summary>
            /// Конфиг текущего биома.
            /// </summary>
            public BiomeConfig Biome { get; }

            /// <summary>
            /// Конфиг текущего рабочего дня.
            /// </summary>
            public ShopDayConfig DayConfig { get; }

            /// <summary>
            /// Является ли день последним днём последнего биома кампании.
            /// </summary>
            public bool IsFinalCampaignDay { get; }

            /// <summary>
            /// Подготовленный неизменяемый список визитов дня.
            /// </summary>
            public ShopDaySession Session { get; }

            /// <summary>
            /// Точка начала финала не записана, перед утром нужно предложить повтор.
            /// </summary>
            public bool NeedsFinalDayRetry { get; }
        }

        /// <summary>
        /// Прочитанный снимок полей <see cref="ProgressionSection"/> для восстановления дня.
        /// </summary>
        private readonly struct RestoredProgressionData
        {
            /// <summary>
            /// Создаёт копию полей прогрессии.
            /// </summary>
            public RestoredProgressionData(
                int biomeIndex,
                int dayIndex,
                DayProgressStage stage,
                int nextVisitIndex,
                List<PlannedVisitSnapshot> activeVisits)
            {
                BiomeIndex = biomeIndex;
                DayIndex = dayIndex;
                Stage = stage;
                NextVisitIndex = nextVisitIndex;
                ActiveVisits = activeVisits;
            }

            /// <summary>
            /// 0-based индекс биома.
            /// </summary>
            public int BiomeIndex { get; }

            /// <summary>
            /// 0-based индекс дня внутри биома.
            /// </summary>
            public int DayIndex { get; }

            /// <summary>
            /// Сохранённая спокойная точка внутри дня.
            /// </summary>
            public DayProgressStage Stage { get; }

            /// <summary>
            /// 0-based индекс следующего необслуженного визита.
            /// </summary>
            public int NextVisitIndex { get; }

            /// <summary>
            /// Сохранённая очередь дня.
            /// </summary>
            public List<PlannedVisitSnapshot> ActiveVisits { get; }
        }
    }
}
