using System;
using UnityEngine;
using Vortex.Tools.UI.StateSwitcher.Internal;

namespace Vortex.Tools.UI.Attributes
{
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = true)]
    public class StateSwitcherAttribute : PropertyAttribute
    {
        /// <summary>
        /// Все определённые хинты
        /// </summary>
        public readonly StateDesc[] States;

        /// <summary>
        /// Добавляет все значения Enum-а или «расширяемого перечисления» как хинты.
        /// Для Enum: описание значения можно заменить добавлением атрибута Tooltip/LabelText на значения enum-а.
        /// Для расширяемого перечисления (тип со статическим <c>GetAll(Type)</c> и свойствами
        /// <c>Order</c>/<c>Key</c> у значений — например, <c>ExtensibleEnum</c> из Vortex Framework):
        /// описание = <c>Key</c>. Связь duck-typed, жёсткой зависимости на фреймворк нет.
        /// </summary>
        public StateSwitcherAttribute(Type type)
        {
            if (type == null)
                throw new ArgumentNullException(nameof(type));

            if (type.IsEnum)
            {
                Array values = Enum.GetValues(type);
                States = new StateDesc[values.Length];
                for (int i = 0; i < States.Length; i++)
                    States[i] = new StateDesc(values.GetValue(i));
                return;
            }

            // Реестр расширяемого перечисления наполняется его собственной eager-инициализацией
            // (в Vortex Framework — через [InitializeOnLoadMethod] / [RuntimeInitializeOnLoadMethod]),
            // здесь достаточно прочитать GetAll.
            var extEnumValues = OrderResolver.GetAll(type);
            if (extEnumValues != null)
            {
                States = new StateDesc[extEnumValues.Count];
                for (int i = 0; i < States.Length; i++)
                    States[i] = new StateDesc(OrderResolver.GetOrder(extEnumValues[i]),
                        OrderResolver.GetKey(extEnumValues[i]));
                return;
            }

            throw new ArgumentException(
                $"[StateSwitcher] {type.Name} must be an Enum or a non-abstract extensible-enum type " +
                "(static GetAll(Type) + Order/Key on values).");
        }

        [Serializable]
        public class StateDesc
        {
            public readonly int State;
            public readonly string Description;

            public StateDesc(int state, string description)
            {
                State = state;
                Description = description;
            }

            public StateDesc(object enumVal)
            {
                try
                {
                    State = Convert.ToInt32(enumVal);
                }
                catch
                {
                    State = -1;
                }

                Description = ResolveDescription(enumVal);
            }

            private static string ResolveDescription(object value)
            {
                string defVal = value.ToString();

                try
                {
                    var enumType = value.GetType();
                    var memberInfos = enumType.GetMember(defVal);
                    var enumMember = Array.Find(memberInfos, m => m.DeclaringType == enumType);

                    if (enumMember == null)
                        return defVal;

                    foreach (var attribute in enumMember.GetCustomAttributes(false))
                    {
                        switch (attribute)
                        {
                            case TooltipAttribute tip:
                                return tip.tooltip;
                        }

                        // Sirenix/Odin атрибуты — проверяем по имени типа,
                        // чтобы не создавать жёсткую зависимость
                        var attrType = attribute.GetType();

                        if (attrType.Name == "LabelTextAttribute")
                        {
                            var textProp = attrType.GetProperty("Text")
                                           ?? attrType.GetProperty("text");
                            if (textProp != null)
                                return textProp.GetValue(attribute) as string ?? defVal;
                        }

                        if (attrType.Name == "PropertyTooltipAttribute")
                        {
                            var tooltipProp = attrType.GetProperty("Tooltip")
                                              ?? attrType.GetProperty("tooltip");
                            if (tooltipProp != null)
                                return tooltipProp.GetValue(attribute) as string ?? defVal;
                        }
                    }

                    return defVal;
                }
                catch
                {
                    return defVal;
                }
            }
        }
    }
}