using System;
using System.Collections.Generic;

namespace Game.Shop
{
    /// <summary>
    /// Универсальная колода случайного выбора без повторов внутри круга и без повтора
    /// последнего элемента на стыке кругов. Работает с любым актуальным списком кандидатов:
    /// добавленные посреди круга элементы сразу попадают в доступный остаток, а удалённые игнорируются.
    /// </summary>
    public static class NoRepeatPool
    {
        /// <summary>
        /// Вытягивает следующий идентификатор из списка актуальных кандидатов и обновляет состояние колоды.
        /// </summary>
        public static string Draw(
            NoRepeatPoolState state,
            IReadOnlyList<string> activeCandidates,
            Random random)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));

            if (activeCandidates == null)
                throw new ArgumentNullException(nameof(activeCandidates));

            if (random == null)
                throw new ArgumentNullException(nameof(random));

            if (state.UsedIds == null)
                state.UsedIds = new List<string>();

            var candidates = CollectUniqueCandidates(activeCandidates);

            if (candidates.Count == 0)
                throw new ArgumentException("Список кандидатов колоды без повторов пуст.", nameof(activeCandidates));

            if (candidates.Count == 1)
            {
                var single = candidates[0];
                state.UsedIds.Clear();
                state.UsedIds.Add(single);
                state.LastPickedId = single;
                return single;
            }

            var available = CollectAvailable(candidates, state.UsedIds);

            if (available.Count == 0)
            {
                state.UsedIds.Clear();
                available = CollectExcluding(candidates, state.LastPickedId);
            }

            var picked = available[random.Next(available.Count)];
            state.UsedIds.Add(picked);
            state.LastPickedId = picked;
            return picked;
        }

        /// <summary>
        /// Собирает уникальные непустые идентификаторы кандидатов с сохранением порядка.
        /// </summary>
        private static List<string> CollectUniqueCandidates(IReadOnlyList<string> rawCandidates)
        {
            var unique = new List<string>(rawCandidates.Count);

            for (var index = 0; index < rawCandidates.Count; index++)
            {
                var candidate = rawCandidates[index];

                if (!string.IsNullOrEmpty(candidate) && !ContainsId(unique, candidate))
                    unique.Add(candidate);
            }

            return unique;
        }

        /// <summary>
        /// Возвращает кандидатов, которые ещё не выпадали в текущем круге.
        /// </summary>
        private static List<string> CollectAvailable(List<string> candidates, List<string> usedIds)
        {
            var available = new List<string>(candidates.Count);

            for (var index = 0; index < candidates.Count; index++)
            {
                var candidate = candidates[index];

                if (!ContainsId(usedIds, candidate))
                    available.Add(candidate);
            }

            return available;
        }

        /// <summary>
        /// Возвращает кандидатов, исключая указанный последний выданный идентификатор.
        /// </summary>
        private static List<string> CollectExcluding(List<string> candidates, string excludedId)
        {
            var available = new List<string>(candidates.Count);

            for (var index = 0; index < candidates.Count; index++)
            {
                var candidate = candidates[index];

                if (!string.Equals(candidate, excludedId, StringComparison.Ordinal))
                    available.Add(candidate);
            }

            return available;
        }

        /// <summary>
        /// Проверяет наличие идентификатора в списке точным сравнением строк.
        /// </summary>
        private static bool ContainsId(List<string> list, string value)
        {
            for (var index = 0; index < list.Count; index++)
                if (string.Equals(list[index], value, StringComparison.Ordinal))
                    return true;

            return false;
        }
    }
}
