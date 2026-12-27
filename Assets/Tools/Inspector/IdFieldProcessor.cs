using System;
using System.Collections.Generic;
using System.Reflection;
using Sirenix.OdinInspector.Editor;

namespace Game.Tools.Inspector.Editor
{
    /// <summary>
    /// Добавляет атрибут выпадающего списка <see cref="IdDropdownAttribute"/> на поля из <see cref="IdFieldTable"/>.
    /// Учитывает как собственные поля типа, так и унаследованные поля родительского свойства.
    /// </summary>
    public sealed class IdFieldProcessor : OdinAttributeProcessor
    {
        /// <summary>
        /// Самому типу атрибуты не добавляются.
        /// </summary>
        public override bool CanProcessSelfAttributes(InspectorProperty property)
        {
            return false;
        }

        /// <summary>
        /// Проверяет, зарегистрирован ли тип владельца или тип объявления поля в таблице полей.
        /// </summary>
        public override bool CanProcessChildMemberAttributes(InspectorProperty parentProperty, MemberInfo member)
        {
            var ownerType = parentProperty?.ValueEntry?.TypeOfValue;
            return IdFieldTable.Knows(ownerType) || IdFieldTable.Knows(member.DeclaringType);
        }

        /// <summary>
        /// Добавляет полю атрибут выпадающего списка, если оно зарегистрировано в таблице.
        /// </summary>
        public override void ProcessChildMemberAttributes(
            InspectorProperty parentProperty,
            MemberInfo member,
            List<Attribute> attributes)
        {
            var ownerType = parentProperty?.ValueEntry?.TypeOfValue;

            if (IdFieldTable.TryGetField(ownerType, member.Name, out var field)
                || IdFieldTable.TryGetField(member.DeclaringType, member.Name, out field))
                attributes.Add(new IdDropdownAttribute(field));
        }
    }
}
