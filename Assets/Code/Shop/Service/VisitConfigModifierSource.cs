using System;
using System.Collections.Generic;
using Game.Modifiers;

namespace Game.Shop
{
    /// <summary>
    /// Встроенный источник модификаторов визита из конфигов заказа (<see cref="OrderAsset.VisitModifiers"/>)
    /// и фиксированного слота визита (<see cref="PlannedVisit.VisitModifiers"/>). Не мутирует исходные ассеты.
    /// </summary>
    public sealed class VisitConfigModifierSource : IVisitModifierSource
    {
        /// <summary>
        /// Текущий подготовленный визит, из которого читаются модификаторы конфига.
        /// </summary>
        private readonly PlannedVisit _visit;

        /// <summary>
        /// Создаёт источник модификаторов для конкретного запланированного визита.
        /// </summary>
        public VisitConfigModifierSource(PlannedVisit visit)
        {
            _visit = visit != null ? visit : throw new ArgumentNullException(nameof(visit));
        }

        /// <summary>
        /// Добавляет копии модификаторов из заказа и из слота визита с заполнением запасного ключа источника.
        /// </summary>
        public void CollectModifiers(in VisitModifierContext context, List<ModifierEntry> target)
        {
            if (target == null)
                throw new ArgumentNullException(nameof(target));

            var orderFallbackKey = !string.IsNullOrEmpty(_visit.Order.Id)
                ? "order:" + _visit.Order.Id
                : "order";
            AppendEntries(_visit.Order.VisitModifiers, orderFallbackKey, target);

            var visitFallbackKey = !string.IsNullOrEmpty(_visit.ScriptedVisitId)
                ? "slot:" + _visit.ScriptedVisitId
                : "slot:" + _visit.Guest.Id;
            AppendEntries(_visit.VisitModifiers, visitFallbackKey, target);
        }

        /// <summary>
        /// Добавляет копии записей из списка конфига с подстановкой запасного ключа источника при пустом ключе.
        /// </summary>
        private static void AppendEntries(
            IReadOnlyList<ModifierEntry> source,
            string fallbackSourceKey,
            List<ModifierEntry> target)
        {
            if (source == null || source.Count == 0)
                return;

            for (var index = 0; index < source.Count; index++)
            {
                var entry = source[index];

                if (entry == null)
                    continue;

                target.Add(entry.WithFallbackSourceKey(fallbackSourceKey));
            }
        }
    }
}
