using System;
using System.Collections.Generic;
using Game.Host;
using Game.Shop;
using UnityEngine;

namespace Game.Entry
{
    /// <summary>
    /// Вспомогательная подготовка и восстановление сессии рабочего дня кампании:
    /// сборка новой очереди со спокойной точкой 1 и служебной точкой финала, а также
    /// восстановление сохранённого дня с зажатием индексов (Inv-1) и резервной пересборкой хвоста (Inv-5).
    /// </summary>
    internal sealed class ShopCampaignDayPreparer
    {
        /// <summary>
        /// Хозяин игры.
        /// </summary>
        private readonly GameHost _host;

        /// <summary>
        /// Корневой конфиг кампании.
        /// </summary>
        private readonly CampaignConfig _campaignConfig;

        /// <summary>
        /// Реестр гостей магазина.
        /// </summary>
        private readonly GuestCatalog _guestCatalog;

        /// <summary>
        /// Генератор случайных чисел.
        /// </summary>
        private readonly System.Random _random;

        /// <summary>
        /// Создаёт помощника подготовки и восстановления дня.
        /// </summary>
        public ShopCampaignDayPreparer(
            GameHost host,
            CampaignConfig campaignConfig,
            GuestCatalog guestCatalog,
            System.Random random)
        {
            _host = host;
            _campaignConfig = campaignConfig;
            _guestCatalog = guestCatalog;
            _random = random;
        }

        /// <summary>
        /// Стартует свежий день с заданными индексами: чистит переносы при смене биома, собирает очередь,
        /// записывает спокойную точку 1 через <see cref="GameHost.ChangeTogether"/> и фиксирует служебную
        /// точку начала финального дня (1Б), если это последний день кампании.
        /// </summary>
        public async Awaitable<PreparedDayContext> StartFreshDayAsync(
            int biomeIndex,
            int dayIndex,
            bool clearRetriesOnStart)
        {
            var biome = _campaignConfig.Biomes[biomeIndex];
            var dayConfig = biome.Days[dayIndex];
            List<PlannedVisit> visits = null;

            _host.ChangeTogether(() =>
            {
                _host.ChangeSection<ProgressionSection>(progression =>
                {
                    if (clearRetriesOnStart)
                        progression.ClearPendingRetries();

                    progression.PruneInvalidRetries(biome.BiomeId, dayIndex, biome.Days.Count);
                    var dueRetries = progression.GetDueRetries(biome.BiomeId, dayIndex);
                    visits = _host.ChangeSection<ShopNoRepeatSection, List<PlannedVisit>>(
                        noRepeat => DayQueueBuilder.Build(
                            biome,
                            dayConfig,
                            dayIndex,
                            _guestCatalog,
                            noRepeat,
                            dueRetries,
                            _random));

                    var consumedIds = CollectRetryIds(dueRetries);
                    progression.BeginDay(biomeIndex, dayIndex, visits, consumedIds);
                });
            });

            var isFinalDay = IsFinalCampaignDay(biomeIndex, dayIndex);

            if (isFinalDay)
                await _host.SaveFinalDayStartAsync();

            var session = new ShopDaySession(dayConfig, visits);
            return new PreparedDayContext(biomeIndex, dayIndex, biome, dayConfig, isFinalDay, session);
        }

        /// <summary>
        /// Восстанавливает сохранённый день из <see cref="ProgressionSection"/> с зажатием индексов (Inv-1)
        /// и пересборкой остатка очереди при удалённых ссылках конфига (Inv-5).
        /// </summary>
        public async Awaitable<PreparedDayContext> RestoreDayAsync()
        {
            var biomeCount = _campaignConfig.Biomes.Count;
            var savedBiome = _host.ReadSection<ProgressionSection, int>(section => section.BiomeIndex);
            var clampedBiome = Math.Min(Math.Max(0, savedBiome), biomeCount - 1);
            var clampedBiomeDaysCount = _campaignConfig.Biomes[clampedBiome].Days.Count;

            var wasClamped = _host.ChangeSection<ProgressionSection, bool>(
                section => section.ClampProgression(biomeCount, clampedBiomeDaysCount));

            if (wasClamped)
                Debug.LogWarning(
                    $"Сохранённые индексы кампании вышли за пределы актуальной кампании и были зажаты к биому {clampedBiome + 1}.");

            var state = _host.ReadSection<ProgressionSection, RestoredProgressionData>(ReadProgressionData);

            if (state.Stage == DayProgressStage.NotStarted)
                return await StartFreshDayAsync(state.BiomeIndex, state.DayIndex, clearRetriesOnStart: false);

            var biome = _campaignConfig.Biomes[state.BiomeIndex];
            var dayConfig = biome.Days[state.DayIndex];
            var isFinalDay = IsFinalCampaignDay(state.BiomeIndex, state.DayIndex);

            if (state.Stage == DayProgressStage.DayCompleted || state.NextVisitIndex >= state.ActiveVisits.Count)
            {
                var completedSession = new ShopDaySession(
                    dayConfig,
                    Array.Empty<PlannedVisit>(),
                    ShopDayPhase.DayEnd,
                    state.ActiveVisits.Count,
                    state.ServedCount,
                    state.RefusedCount,
                    state.FailedCount,
                    state.TotalCoinsDelta,
                    state.TotalLustDelta);
                return new PreparedDayContext(state.BiomeIndex, state.DayIndex, biome, dayConfig, isFinalDay, completedSession);
            }

            if (!DayQueueBuilder.TryRestoreVisits(
                    state.ActiveVisits,
                    state.NextVisitIndex,
                    _campaignConfig,
                    _guestCatalog,
                    out var remainingVisits))
            {
                var remainingCount = state.ActiveVisits.Count - state.NextVisitIndex;
                Debug.LogWarning(
                    $"Часть сохранённой очереди дня '{dayConfig.DayId}' ссылается на удалённые конфиги: пересобрано {remainingCount} оставшихся визитов.");

                _host.ChangeTogether(() =>
                {
                    remainingVisits = _host.ChangeSection<ShopNoRepeatSection, List<PlannedVisit>>(
                        noRepeat => DayQueueBuilder.BuildFallbackVisits(
                            biome,
                            dayConfig,
                            remainingCount,
                            _guestCatalog,
                            noRepeat,
                            _random));
                    _host.ChangeSection<ProgressionSection>(
                        progression => progression.ReplaceRemainingVisits(remainingVisits));
                });
            }

            var initialPhase = state.Stage == DayProgressStage.MorningPending
                ? ShopDayPhase.MorningBriefing
                : ShopDayPhase.FreeTime;

            var session = new ShopDaySession(
                dayConfig,
                remainingVisits,
                initialPhase,
                state.NextVisitIndex,
                state.ServedCount,
                state.RefusedCount,
                state.FailedCount,
                state.TotalCoinsDelta,
                state.TotalLustDelta);

            return new PreparedDayContext(state.BiomeIndex, state.DayIndex, biome, dayConfig, isFinalDay, session);
        }

        /// <summary>
        /// Является ли указанная пара индексов последним днём последнего биома кампании.
        /// </summary>
        private bool IsFinalCampaignDay(int biomeIndex, int dayIndex)
        {
            var lastBiome = _campaignConfig.Biomes.Count - 1;
            return biomeIndex == lastBiome && dayIndex == _campaignConfig.Biomes[lastBiome].Days.Count - 1;
        }

        /// <summary>
        /// Собирает идентификаторы переносов, вошедших в очередь дня, для удаления из списка ожидания.
        /// </summary>
        private static List<string> CollectRetryIds(List<PendingScriptedRetry> retries)
        {
            var ids = new List<string>(retries.Count);

            for (var index = 0; index < retries.Count; index++)
                ids.Add(retries[index].ScriptedVisitId);

            return ids;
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
                section.ServedCount,
                section.RefusedCount,
                section.FailedCount,
                section.TotalCoinsDelta,
                section.TotalLustDelta,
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
                ShopDaySession session)
            {
                BiomeIndex = biomeIndex;
                DayIndex = dayIndex;
                Biome = biome;
                DayConfig = dayConfig;
                IsFinalCampaignDay = isFinalCampaignDay;
                Session = session;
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
            /// Подготовленная или восстановленная сессия дня.
            /// </summary>
            public ShopDaySession Session { get; }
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
                int servedCount,
                int refusedCount,
                int failedCount,
                int totalCoinsDelta,
                int totalLustDelta,
                List<PlannedVisitSnapshot> activeVisits)
            {
                BiomeIndex = biomeIndex;
                DayIndex = dayIndex;
                Stage = stage;
                NextVisitIndex = nextVisitIndex;
                ServedCount = servedCount;
                RefusedCount = refusedCount;
                FailedCount = failedCount;
                TotalCoinsDelta = totalCoinsDelta;
                TotalLustDelta = totalLustDelta;
                ActiveVisits = activeVisits;
            }

            /// <summary>
            /// 0-based индекс биома.
            /// </summary>
            public int BiomeIndex { get; }

            /// <summary>
            /// 0-based индекс дня.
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
            /// Число обслуженных гостей.
            /// </summary>
            public int ServedCount { get; }

            /// <summary>
            /// Число отказов.
            /// </summary>
            public int RefusedCount { get; }

            /// <summary>
            /// Число провалов.
            /// </summary>
            public int FailedCount { get; }

            /// <summary>
            /// Суммарная дельта монет дня.
            /// </summary>
            public int TotalCoinsDelta { get; }

            /// <summary>
            /// Суммарная дельта похоти дня.
            /// </summary>
            public int TotalLustDelta { get; }

            /// <summary>
            /// Сохранённая очередь дня.
            /// </summary>
            public List<PlannedVisitSnapshot> ActiveVisits { get; }
        }
    }
}
