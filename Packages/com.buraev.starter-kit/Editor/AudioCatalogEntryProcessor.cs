using System;
using System.Collections.Generic;
using System.Reflection;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;

namespace StarterKit.Tools
{
    /// <summary>
    /// Сворачивает строки каталогов звука в одну строчку с выбранным ключом: список строк каталога получает
    /// подпись элемента по полю ключа, и каждая строка разворачивается по клику. Каталоги названы по имени типа,
    /// потому что инструмент на сборку звука не ссылается. Каталог, которого нет в табличке, рисуется как раньше.
    /// </summary>
    public sealed class AudioCatalogEntryProcessor : OdinAttributeProcessor
    {
        /// <summary>
        /// Полное имя обобщённой основы каталогов звука.
        /// </summary>
        private const string CatalogTypeName = "StarterKit.Audio.AudioCatalog`1";

        /// <summary>
        /// Имя поля со списком строк у основы каталогов.
        /// </summary>
        private const string EntriesField = "_entries";

        /// <summary>
        /// Какое свойство строки показывать подписью: по полному имени типа строки.
        /// </summary>
        private static readonly Dictionary<string, string> Labels = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "StarterKit.Audio.SoundEntry", "Key" },
            { "StarterKit.Audio.MusicEntry", "Key" },
            { "StarterKit.Audio.AmbianceEntry", "Key" }
        };

        /// <summary>
        /// Сам тип пометок не получает: подпись ставится на поле списка.
        /// </summary>
        public override bool CanProcessSelfAttributes(InspectorProperty property)
        {
            return false;
        }

        /// <summary>
        /// Обрабатывает только список строк каталога звука.
        /// </summary>
        public override bool CanProcessChildMemberAttributes(InspectorProperty parentProperty, MemberInfo member)
        {
            return member.Name == EntriesField && IsAudioCatalog(member.DeclaringType);
        }

        /// <summary>
        /// Вешает на список подпись элемента по ключу строки, если тип строки известен.
        /// </summary>
        public override void ProcessChildMemberAttributes(
            InspectorProperty parentProperty,
            MemberInfo member,
            List<Attribute> attributes)
        {
            var entryType = member.DeclaringType.GetGenericArguments()[0];

            if (entryType.FullName != null && Labels.TryGetValue(entryType.FullName, out var label))
                attributes.Add(new ListDrawerSettingsAttribute { ListElementLabelName = label });
        }

        /// <summary>
        /// Является ли тип обобщённой основой каталогов звука.
        /// </summary>
        private static bool IsAudioCatalog(Type type)
        {
            return type != null
                   && type.IsGenericType
                   && type.GetGenericTypeDefinition().FullName == CatalogTypeName;
        }
    }
}
