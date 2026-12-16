using System.Collections.Generic;

namespace Game.Modifiers
{
    /// <summary>
    /// Шов подключения поставщиков модификаторов параметров визита: конфигов заказа/слота,
    /// внешности Хорни, особых скинов NPC, статусов клиентов и сюжетных условий.
    /// </summary>
    public interface IVisitModifierSource
    {
        /// <summary>
        /// Добавляет активные для указанного контекста визита модификаторы в целевой список.
        /// </summary>
        void CollectModifiers(in VisitModifierContext context, List<ModifierEntry> target);
    }
}
