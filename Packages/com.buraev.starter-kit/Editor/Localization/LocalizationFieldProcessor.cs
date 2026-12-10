using System;
using System.Collections.Generic;
using System.Reflection;
using StarterKit.Localization;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;

namespace StarterKit.Tools
{
    /// <summary>
    /// Делает строки ассета локализации в инспекторе только для чтения: их пишет загрузка таблицы игры.
    /// Выпадающий список ключей вешать не нужно: поля ключей помечены <see cref="LocalizationKeyAttribute"/> в коде.
    /// </summary>
    public sealed class LocalizationFieldProcessor : OdinAttributeProcessor
    {
        /// <summary>
        /// Поле строк в ассете локализации.
        /// </summary>
        private const string EntriesField = "_entries";

        /// <summary>
        /// Сам тип пометок не получает: они ставятся на поля.
        /// </summary>
        public override bool CanProcessSelfAttributes(InspectorProperty property)
        {
            return false;
        }

        /// <summary>
        /// Член ассета локализации.
        /// </summary>
        public override bool CanProcessChildMemberAttributes(InspectorProperty parentProperty, MemberInfo member)
        {
            return member.DeclaringType == typeof(GameLocalizationAsset);
        }

        /// <summary>
        /// Добавляет полю строк запрет правки.
        /// </summary>
        public override void ProcessChildMemberAttributes(
            InspectorProperty parentProperty,
            MemberInfo member,
            List<Attribute> attributes)
        {
            if (member.Name == EntriesField)
                attributes.Add(new ReadOnlyAttribute());
        }
    }
}
