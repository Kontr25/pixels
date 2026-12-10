using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace Vortex.Tools.UI.StateSwitcher.Internal
{
    /// <summary>
    /// Мост к «расширяемым перечислениям» без жёсткой зависимости на них.
    ///
    /// В Vortex Framework ось состояний описывается наследником <c>ExtensibleEnum</c>:
    /// у каждого значения есть <c>int Order</c> (номер слота свитчера) и <c>string Key</c>
    /// (человекочитаемое имя). Тащить сам <c>ExtensibleEnum</c> в автономный пакет нельзя —
    /// он завязан на сериализатор фреймворка. Поэтому связь та же по смыслу, но duck-typed:
    /// читаем свойства по именам через рефлексию.
    ///
    /// Итог: в проекте с Vortex Framework всё работает как раньше, в проекте без него —
    /// с любым своим типом, у которого есть <c>Order</c>/<c>Key</c> и статический
    /// <c>GetAll(Type)</c>.
    /// </summary>
    internal static class OrderResolver
    {
        private const string OrderProperty = "Order";
        private const string KeyProperty = "Key";
        private const string GetAllMethod = "GetAll";

        private static readonly Dictionary<Type, PropertyInfo> OrderCache = new();
        private static readonly Dictionary<Type, PropertyInfo> KeyCache = new();

        /// <summary>
        /// Значение <c>Order</c> инстанса, либо -1 если свойства нет.
        /// </summary>
        public static int GetOrder(object value)
        {
            if (value == null) return -1;
            var prop = GetIntProperty(value.GetType(), OrderProperty, OrderCache);
            if (prop == null) return -1;
            try
            {
                return (int)prop.GetValue(value);
            }
            catch (Exception)
            {
                return -1;
            }
        }

        /// <summary>
        /// Значение <c>Key</c> инстанса, либо <c>ToString()</c> если свойства нет.
        /// </summary>
        public static string GetKey(object value)
        {
            if (value == null) return string.Empty;
            var prop = GetStringProperty(value.GetType(), KeyProperty, KeyCache);
            if (prop == null) return value.ToString();
            try
            {
                return prop.GetValue(value) as string ?? value.ToString();
            }
            catch (Exception)
            {
                return value.ToString();
            }
        }

        /// <summary>
        /// Все значения «расширяемого перечисления» указанного типа.
        /// Ищет по иерархии статический метод <c>GetAll(Type)</c> (сигнатура <c>ExtensibleEnum</c>);
        /// возвращает <c>null</c>, если тип не похож на расширяемое перечисление.
        /// </summary>
        public static IList GetAll(Type type)
        {
            if (type == null || type.IsAbstract) return null;

            var baseType = type;
            while (baseType != null && baseType != typeof(object))
            {
                var method = baseType.GetMethod(GetAllMethod,
                    BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly,
                    null, new[] { typeof(Type) }, null);

                if (method != null)
                {
                    try
                    {
                        return method.Invoke(null, new object[] { type }) as IList;
                    }
                    catch (Exception)
                    {
                        return null;
                    }
                }

                baseType = baseType.BaseType;
            }

            return null;
        }

        private static PropertyInfo GetIntProperty(Type type, string name, Dictionary<Type, PropertyInfo> cache)
        {
            if (cache.TryGetValue(type, out var cached)) return cached;
            var prop = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            if (prop != null && prop.PropertyType != typeof(int)) prop = null;
            cache[type] = prop;
            return prop;
        }

        private static PropertyInfo GetStringProperty(Type type, string name, Dictionary<Type, PropertyInfo> cache)
        {
            if (cache.TryGetValue(type, out var cached)) return cached;
            var prop = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            if (prop != null && prop.PropertyType != typeof(string)) prop = null;
            cache[type] = prop;
            return prop;
        }
    }
}
