using System;
using System.Collections.Generic;
using Game.Modifiers;
using Game.Player;
using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Раздел состояния игрока с прогрессией кампании: текущий биом и день, спокойная точка внутри дня,
    /// снимок очереди активного дня, статистика дня и отложенные возвраты заскриптованных гостей текущего биома.
    /// </summary>
    public sealed class ProgressionSection : IPlayerStateSection
    {
        /// <summary>
        /// Постоянный ключ раздела в сохранении игрока.
        /// </summary>
        public const string SectionKey = "shop_progression";

        /// <summary>
        /// Стартовое плоское состояние раздела для новой игры.
        /// </summary>
        private static readonly string EmptyPayload = JsonUtility.ToJson(new ProgressionSnapshot());

        /// <summary>
        /// Сохранённая очередь визитов активного рабочего дня.
        /// </summary>
        private readonly List<PlannedVisitSnapshot> _activeDayVisits = new List<PlannedVisitSnapshot>();

        /// <summary>
        /// Отложенные возвраты заскриптованных гостей текущего биома.
        /// </summary>
        private readonly List<PendingScriptedRetry> _pendingRetries = new List<PendingScriptedRetry>();

        /// <summary>
        /// Постоянный ключ раздела в сохранении.
        /// </summary>
        public string Key => SectionKey;

        /// <summary>Тип снимка для проверки полей до восстановления раздела.</summary>
        public System.Type PayloadType => typeof(ProgressionSnapshot);

        /// <summary>
        /// Стартовое состояние раздела для новой игры.
        /// </summary>
        public string StartingPayload => EmptyPayload;

        /// <summary>
        /// 0-based индекс текущего биома кампании.
        /// </summary>
        public int BiomeIndex { get; private set; }

        /// <summary>
        /// 0-based индекс текущего дня внутри биома.
        /// </summary>
        public int DayIndex { get; private set; }

        /// <summary>
        /// Спокойная точка внутри рабочего дня.
        /// </summary>
        public DayProgressStage DayStage { get; private set; } = DayProgressStage.NotStarted;

        /// <summary>
        /// 0-based индекс следующего необслуженного визита в <see cref="ActiveDayVisits"/>.
        /// </summary>
        public int NextVisitIndex { get; private set; }

        /// <summary>
        /// Число успешно обслуженных гостей в текущем дне.
        /// </summary>
        public int ServedCount { get; private set; }

        /// <summary>
        /// Число отказов в текущем дне.
        /// </summary>
        public int RefusedCount { get; private set; }

        /// <summary>
        /// Число провалов обслуживания в текущем дне.
        /// </summary>
        public int FailedCount { get; private set; }

        /// <summary>
        /// Суммарное изменение монет в текущем дне.
        /// </summary>
        public int TotalCoinsDelta { get; private set; }

        /// <summary>
        /// Суммарное изменение похоти в текущем дне.
        /// </summary>
        public int TotalLustDelta { get; private set; }

        /// <summary>
        /// Сохранённая очередь визитов текущего дня (только чтение).
        /// </summary>
        public IReadOnlyList<PlannedVisitSnapshot> ActiveDayVisits => _activeDayVisits;

        /// <summary>
        /// Отложенные возвраты заскриптованных гостей текущего биома (только чтение).
        /// </summary>
        public IReadOnlyList<PendingScriptedRetry> PendingRetries => _pendingRetries;

        /// <summary>Собирает очередь для выбранного дня до изменения прогрессии и колод.</summary>
        public List<PlannedVisit> StartDay(
            int biomeIndex,
            int dayIndex,
            BiomeConfig biome,
            GuestCatalog guestCatalog,
            ShopNoRepeatSection noRepeatSection,
            System.Random random)
        {
            if (biome == null)
                throw new ArgumentNullException(nameof(biome));
            if (noRepeatSection == null)
                throw new ArgumentNullException(nameof(noRepeatSection));

            var day = biome.Days[dayIndex];
            var due = biomeIndex == BiomeIndex ? GetDueRetries(biome.BiomeId, dayIndex) : new List<PendingScriptedRetry>();
            List<PlannedVisit> visits = null;
            noRepeatSection.WithDraft(draft =>
            {
                visits = DayQueueBuilder.Build(biome, day, dayIndex, guestCatalog, draft, due, random);
                BeginDay(biomeIndex, dayIndex, visits, due.ConvertAll(retry => retry.ScriptedVisitId));
                PruneInvalidRetries(biome.BiomeId, dayIndex, biome.Days.Count);
            });
            return visits;
        }

        /// <summary>Заменяет ровно остаток очереди, сохраняя уже учтённые итоги и курсор.</summary>
        public List<PlannedVisit> RebuildRemaining(
            BiomeConfig biome, GuestCatalog catalog, ShopNoRepeatSection decks, System.Random random)
        {
            List<PlannedVisit> visits = null;
            decks.WithDraft(draft =>
            {
                visits = DayQueueBuilder.BuildFallbackVisits(
                    biome, biome.Days[DayIndex], _activeDayVisits.Count - NextVisitIndex, catalog, draft, random);
                ReplaceRemainingVisits(visits);
            });
            return visits;
        }

        /// <summary>
        /// Фиксирует старт нового дня: сохраняет индексы и очередь, при смене биома очищает переносы (Inv-3),
        /// обнуляет статистику и удаляет использованные в этом дне записи переносов.
        /// </summary>
        public void BeginDay(
            int biomeIndex,
            int dayIndex,
            IReadOnlyList<PlannedVisit> visits,
            IReadOnlyList<string> consumedRetryIds = null)
        {
            if (visits == null || visits.Count == 0)
                throw new ArgumentException("Очередь нового дня не может быть пустой.", nameof(visits));

            var snapshots = new List<PlannedVisitSnapshot>(visits.Count);

            for (var index = 0; index < visits.Count; index++)
                snapshots.Add(PlannedVisitSnapshot.FromVisit(visits[index]));

            var targetBiome = Math.Max(0, biomeIndex);
            var biomeChanged = targetBiome != BiomeIndex;

            BiomeIndex = targetBiome;
            DayIndex = Math.Max(0, dayIndex);
            DayStage = DayProgressStage.MorningPending;
            NextVisitIndex = 0;
            ServedCount = 0;
            RefusedCount = 0;
            FailedCount = 0;
            TotalCoinsDelta = 0;
            TotalLustDelta = 0;

            _activeDayVisits.Clear();
            _activeDayVisits.AddRange(snapshots);

            if (biomeChanged)
                _pendingRetries.Clear();

            if (consumedRetryIds != null)
            {
                for (var index = 0; index < consumedRetryIds.Count; index++)
                    RemovePendingRetry(consumedRetryIds[index]);
            }
        }

        /// <summary>
        /// Переводит активный день из ожидания утра в фазу свободного времени перед следующим гостем.
        /// </summary>
        public void MarkMorningCompleted()
        {
            if (DayStage == DayProgressStage.MorningPending)
                DayStage = DayProgressStage.InDay;
        }

        /// <summary>
        /// Фиксирует завершённый визит: обновляет статистику, сдвигает индекс очереди,
        /// планирует перенос неуспешного заскриптованного визита в пределах биома и отмечает завершение дня.
        /// </summary>
        public void RecordVisitCompleted(
            ServiceOutcome outcome,
            PlannedVisit visit,
            string currentBiomeId,
            int currentDayIndex,
            int biomeDaysCount)
        {
            if (outcome == null)
                throw new ArgumentNullException(nameof(outcome));

            if (RecordVisitResult(outcome.ResultKind, visit, currentBiomeId, currentDayIndex, biomeDaysCount))
                RecordCurrencyChange(outcome.CoinsDelta, outcome.LustDelta);
        }

        /// <summary>
        /// Учитывает фактическое изменение баланса в общей операции покупки, обмена или визита.
        /// </summary>
        public void RecordCurrencyChange(int coinsDelta, int lustDelta)
        {
            TotalCoinsDelta += coinsDelta;
            TotalLustDelta += lustDelta;
        }

        /// <summary>
        /// Продвигает очередь и учитывает исход визита, когда изменения валют уже пришли от хозяина.
        /// Возвращает ложь, если очередь уже завершена.
        /// </summary>
        public bool RecordVisitResult(
            ServiceResultKind result,
            PlannedVisit visit,
            string currentBiomeId,
            int currentDayIndex,
            int biomeDaysCount)
        {
            if (visit == null)
                throw new ArgumentNullException(nameof(visit));

            if (DayStage == DayProgressStage.DayCompleted || NextVisitIndex >= _activeDayVisits.Count)
                return false;

            switch (result)
            {
                case ServiceResultKind.SuccessRegular:
                case ServiceResultKind.SuccessIdeal:
                    ServedCount++;
                    break;
                case ServiceResultKind.Refused:
                    RefusedCount++;
                    break;
                case ServiceResultKind.FailedMood:
                case ServiceResultKind.FailedCraft:
                case ServiceResultKind.FailedNoResources:
                case ServiceResultKind.FailedTimeout:
                default:
                    FailedCount++;
                    break;
            }

            NextVisitIndex++;

            TryScheduleScriptedRetry(result, visit, currentBiomeId, currentDayIndex, biomeDaysCount);

            if (NextVisitIndex >= _activeDayVisits.Count)
                DayStage = DayProgressStage.DayCompleted;

            return true;
        }

        /// <summary>
        /// Заменяет оставшуюся необслуженную часть очереди дня пересобранными визитами (резервный сценарий Inv-5).
        /// </summary>
        public void ReplaceRemainingVisits(IReadOnlyList<PlannedVisit> rebuiltRemaining)
        {
            if (rebuiltRemaining == null)
                throw new ArgumentNullException(nameof(rebuiltRemaining));

            var snapshots = new List<PlannedVisitSnapshot>(rebuiltRemaining.Count);

            for (var index = 0; index < rebuiltRemaining.Count; index++)
                snapshots.Add(PlannedVisitSnapshot.FromVisit(rebuiltRemaining[index]));

            var prefixCount = Math.Min(NextVisitIndex, _activeDayVisits.Count);

            if (_activeDayVisits.Count > prefixCount)
                _activeDayVisits.RemoveRange(prefixCount, _activeDayVisits.Count - prefixCount);

            _activeDayVisits.AddRange(snapshots);

            NextVisitIndex = prefixCount;
            DayStage = snapshots.Count == 0
                ? DayProgressStage.DayCompleted
                : DayStage == DayProgressStage.NotStarted
                    ? DayProgressStage.InDay
                    : DayStage;
        }

        /// <summary>Находит ближайший доступный день, не сбрасывая текущую очередь до сборки новой.</summary>
        public static (int Biome, int Day) ResolveDay(IReadOnlyList<BiomeConfig> biomes, int biomeIndex, int dayIndex)
        {
            var biome = Math.Clamp(biomeIndex, 0, biomes.Count - 1);
            var lastDay = biomes[biome].Days.Count - 1;
            return (biome, biome == biomeIndex ? Math.Clamp(dayIndex, 0, lastDay) : lastDay);
        }

        /// <summary>
        /// Очищает все отложенные переносы заскриптованных гостей при переходе к следующему биому (Inv-3).
        /// </summary>
        public void ClearPendingRetries()
        {
            _pendingRetries.Clear();
        }

        /// <summary>
        /// Удаляет переносы, относящиеся к другому биому или утратившие актуальность по сроку и попыткам.
        /// </summary>
        private void PruneInvalidRetries(string currentBiomeId, int currentDayIndex, int biomeDaysCount)
        {
            for (var index = _pendingRetries.Count - 1; index >= 0; index--)
            {
                var retry = _pendingRetries[index];
                var valid = retry != null
                    && !string.IsNullOrWhiteSpace(retry.ScriptedVisitId)
                    && string.Equals(retry.OriginBiomeId, currentBiomeId, StringComparison.Ordinal)
                    && retry.RetriesRemaining > 0
                    && retry.ScheduledDayIndex <= retry.LastValidDayIndex
                    && retry.LastValidDayIndex >= currentDayIndex
                    && retry.ScheduledDayIndex < biomeDaysCount;

                if (!valid)
                    _pendingRetries.RemoveAt(index);
            }
        }

        /// <summary>
        /// Возвращает список отложенных заскриптованных переносов, запланированных на указанный день текущего биома.
        /// </summary>
        public List<PendingScriptedRetry> GetDueRetries(string currentBiomeId, int currentDayIndex)
        {
            var due = new List<PendingScriptedRetry>();

            for (var index = 0; index < _pendingRetries.Count; index++)
            {
                var retry = _pendingRetries[index];

                if (retry != null
                    && string.Equals(retry.OriginBiomeId, currentBiomeId, StringComparison.Ordinal)
                    && retry.RetriesRemaining > 0
                    && retry.ScheduledDayIndex <= currentDayIndex
                    && currentDayIndex <= retry.LastValidDayIndex)
                {
                    due.Add(retry);
                }
            }

            return due;
        }

        /// <summary>
        /// Сериализует прогрессию в плоскую строку JSON.
        /// </summary>
        public string WritePayload()
        {
            var snapshot = new ProgressionSnapshot
            {
                BiomeIndex = BiomeIndex,
                DayIndex = DayIndex,
                DayStage = (int)DayStage,
                NextVisitIndex = NextVisitIndex,
                ServedCount = ServedCount,
                RefusedCount = RefusedCount,
                FailedCount = FailedCount,
                TotalCoinsDelta = TotalCoinsDelta,
                TotalLustDelta = TotalLustDelta,
                ActiveDayVisits = new List<PlannedVisitSnapshot>(_activeDayVisits),
                PendingRetries = new List<PendingScriptedRetry>(_pendingRetries)
            };

            return JsonUtility.ToJson(snapshot);
        }

        /// <summary>
        /// Восстанавливает прогрессию из плоской строки JSON, выправляя недоверенные или повреждённые значения.
        /// </summary>
        public void ReadPayload(string payload)
        {
            ResetToStart();

            if (string.IsNullOrWhiteSpace(payload))
                return;

            ProgressionSnapshot snapshot;

            try
            {
                snapshot = JsonUtility.FromJson<ProgressionSnapshot>(payload);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Раздел '{SectionKey}': не удалось прочитать прогрессию ({exception.Message}).");
                return;
            }

            if (snapshot == null)
                return;

            BiomeIndex = Math.Max(0, snapshot.BiomeIndex);
            DayIndex = Math.Max(0, snapshot.DayIndex);
            DayStage = ParseDayStage(snapshot.DayStage);
            NextVisitIndex = Math.Max(0, snapshot.NextVisitIndex);
            ServedCount = Math.Max(0, snapshot.ServedCount);
            RefusedCount = Math.Max(0, snapshot.RefusedCount);
            FailedCount = Math.Max(0, snapshot.FailedCount);
            TotalCoinsDelta = snapshot.TotalCoinsDelta;
            TotalLustDelta = snapshot.TotalLustDelta;

            var droppedBeforeNext = RestoreActiveVisits(snapshot.ActiveDayVisits, NextVisitIndex);
            RestorePendingRetries(snapshot.PendingRetries);

            NextVisitIndex = Math.Max(0, NextVisitIndex - droppedBeforeNext);

            if (NextVisitIndex > _activeDayVisits.Count)
                NextVisitIndex = _activeDayVisits.Count;

            if (_activeDayVisits.Count == 0 && DayStage != DayProgressStage.DayCompleted)
            {
                DayStage = DayProgressStage.NotStarted;
                NextVisitIndex = 0;
            }
            else if (_activeDayVisits.Count > 0 && NextVisitIndex >= _activeDayVisits.Count)
            {
                DayStage = DayProgressStage.DayCompleted;
            }
        }

        /// <summary>
        /// Планирует перенос неуспешного заскриптованного визита на следующий день в пределах лимита попыток и биома.
        /// </summary>
        private void TryScheduleScriptedRetry(
            ServiceResultKind result,
            PlannedVisit visit,
            string currentBiomeId,
            int currentDayIndex,
            int biomeDaysCount)
        {
            if (string.IsNullOrEmpty(visit.ScriptedVisitId))
                return;

            var failed = result == ServiceResultKind.Refused
                || result == ServiceResultKind.FailedMood
                || result == ServiceResultKind.FailedCraft
                || result == ServiceResultKind.FailedNoResources
                || result == ServiceResultKind.FailedTimeout;

            if (!failed)
                return;

            var nextDayIndex = currentDayIndex + 1;

            if (visit.RetriesRemainingOnFail <= 0
                || nextDayIndex > visit.LastValidDayIndex
                || nextDayIndex >= biomeDaysCount)
                return;

            RemovePendingRetry(visit.ScriptedVisitId);
            _pendingRetries.Add(new PendingScriptedRetry
            {
                ScriptedVisitId = visit.ScriptedVisitId,
                OriginBiomeId = currentBiomeId ?? string.Empty,
                GuestId = visit.Guest.Id,
                SkinId = visit.SkinId,
                OrderId = visit.Order.Id,
                PostServiceInteractiveId = visit.PostServiceInteractiveId,
                Placement = visit.RetryPlacement,
                PlacementIndex = visit.RetryPlacementIndex,
                RetriesRemaining = visit.RetriesRemainingOnFail,
                ScheduledDayIndex = nextDayIndex,
                LastValidDayIndex = Math.Min(visit.LastValidDayIndex, biomeDaysCount - 1),
                DisableTimer = visit.DisableTimer,
                VisitModifiers = CloneModifiers(visit.VisitModifiers)
            });
        }

        /// <summary>
        /// Удаляет запись отложенного переноса с указанным ключом заскриптованного визита.
        /// </summary>
        private void RemovePendingRetry(string scriptedVisitId)
        {
            if (string.IsNullOrEmpty(scriptedVisitId))
                return;

            for (var index = _pendingRetries.Count - 1; index >= 0; index--)
                if (string.Equals(_pendingRetries[index].ScriptedVisitId, scriptedVisitId, StringComparison.Ordinal))
                    _pendingRetries.RemoveAt(index);
        }

        /// <summary>
        /// Сбрасывает все поля прогрессии к стартовому состоянию новой игры.
        /// </summary>
        private void ResetToStart()
        {
            BiomeIndex = 0;
            DayIndex = 0;
            DayStage = DayProgressStage.NotStarted;
            NextVisitIndex = 0;
            ServedCount = 0;
            RefusedCount = 0;
            FailedCount = 0;
            TotalCoinsDelta = 0;
            TotalLustDelta = 0;
            _activeDayVisits.Clear();
            _pendingRetries.Clear();
        }

        /// <summary>
        /// Переносит валидные записи активной очереди дня из снимка, отбрасывая пустые с предупреждением.
        /// Возвращает число отброшенных записей, стоявших строго до <paramref name="originalNextVisitIndex"/>.
        /// </summary>
        private int RestoreActiveVisits(List<PlannedVisitSnapshot> rawVisits, int originalNextVisitIndex)
        {
            if (rawVisits == null)
                return 0;

            var droppedBeforeNext = 0;

            for (var index = 0; index < rawVisits.Count; index++)
            {
                var item = rawVisits[index];

                if (item == null || string.IsNullOrWhiteSpace(item.GuestId) || string.IsNullOrWhiteSpace(item.OrderId))
                {
                    if (index < originalNextVisitIndex)
                        droppedBeforeNext++;
                    else
                        _activeDayVisits.Add(new PlannedVisitSnapshot());

                    Debug.LogWarning($"Раздел '{SectionKey}': неполный визит [{index}] в очереди дня.");
                    continue;
                }

                _activeDayVisits.Add(new PlannedVisitSnapshot
                {
                    GuestId = item.GuestId,
                    SkinId = item.SkinId ?? string.Empty,
                    OrderId = item.OrderId,
                    ScriptedVisitId = item.ScriptedVisitId ?? string.Empty,
                    PostServiceInteractiveId = item.PostServiceInteractiveId ?? string.Empty,
                    IsRetry = item.IsRetry,
                    RetriesRemainingOnFail = Math.Max(0, item.RetriesRemainingOnFail),
                    LastValidDayIndex = item.LastValidDayIndex,
                    RetryPlacement = (int)ParsePlacement(item.RetryPlacement),
                    RetryPlacementIndex = item.RetryPlacementIndex < 1 ? 1 : item.RetryPlacementIndex,
                    DisableTimer = item.DisableTimer,
                    VisitModifiers = CloneModifiers(item.VisitModifiers)
                });
            }

            return droppedBeforeNext;
        }

        /// <summary>
        /// Переносит валидные записи переносов из снимка, отбрасывая повреждённые с предупреждением.
        /// </summary>
        private void RestorePendingRetries(List<PendingScriptedRetry> rawRetries)
        {
            if (rawRetries == null)
                return;

            for (var index = 0; index < rawRetries.Count; index++)
            {
                var retry = rawRetries[index];

                if (retry == null
                    || string.IsNullOrWhiteSpace(retry.ScriptedVisitId)
                    || string.IsNullOrWhiteSpace(retry.OriginBiomeId)
                    || string.IsNullOrWhiteSpace(retry.GuestId)
                    || string.IsNullOrWhiteSpace(retry.OrderId)
                    || retry.RetriesRemaining <= 0)
                {
                    Debug.LogWarning($"Раздел '{SectionKey}': некорректный перенос [{index}] отброшен.");
                    continue;
                }

                RemovePendingRetry(retry.ScriptedVisitId);
                _pendingRetries.Add(new PendingScriptedRetry
                {
                    ScriptedVisitId = retry.ScriptedVisitId,
                    OriginBiomeId = retry.OriginBiomeId,
                    GuestId = retry.GuestId,
                    SkinId = retry.SkinId ?? string.Empty,
                    OrderId = retry.OrderId,
                    PostServiceInteractiveId = retry.PostServiceInteractiveId ?? string.Empty,
                    Placement = ParsePlacement((int)retry.Placement),
                    PlacementIndex = retry.PlacementIndex < 1 ? 1 : retry.PlacementIndex,
                    RetriesRemaining = retry.RetriesRemaining,
                    ScheduledDayIndex = Math.Max(0, retry.ScheduledDayIndex),
                    LastValidDayIndex = Math.Max(0, retry.LastValidDayIndex),
                    DisableTimer = retry.DisableTimer,
                    VisitModifiers = CloneModifiers(retry.VisitModifiers)
                });
            }
        }

        /// <summary>
        /// Проверяет код спокойной точки дня; неизвестный код приводится к <see cref="DayProgressStage.NotStarted"/>.
        /// </summary>
        private static DayProgressStage ParseDayStage(int rawStage)
        {
            if (Enum.IsDefined(typeof(DayProgressStage), rawStage))
                return (DayProgressStage)rawStage;

            Debug.LogWarning($"Раздел '{SectionKey}': неизвестная стадия дня {rawStage}, сброшена в NotStarted.");
            return DayProgressStage.NotStarted;
        }

        /// <summary>
        /// Проверяет код правила позиции в очереди; неизвестный код приводится к <see cref="VisitQueuePlacement.Random"/>.
        /// </summary>
        private static VisitQueuePlacement ParsePlacement(int rawPlacement)
        {
            if (Enum.IsDefined(typeof(VisitQueuePlacement), rawPlacement))
                return (VisitQueuePlacement)rawPlacement;

            Debug.LogWarning($"Раздел '{SectionKey}': неизвестная позиция очереди {rawPlacement}, взята Random.");
            return VisitQueuePlacement.Random;
        }

        /// <summary>
        /// Копирует непустые записи модификаторов в новый список; при отсутствии записей возвращает пустой список.
        /// </summary>
        private static List<ModifierEntry> CloneModifiers(IReadOnlyList<ModifierEntry> source)
        {
            var result = new List<ModifierEntry>();

            if (source == null)
                return result;

            for (var index = 0; index < source.Count; index++)
                if (source[index] != null)
                    result.Add(source[index].Clone());

            return result;
        }
    }
}
