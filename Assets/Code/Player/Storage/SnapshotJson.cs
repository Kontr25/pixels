using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Game.Player
{
    /// <summary>Проверяет типы присутствующих полей снимка по правилам сериализации Unity.</summary>
    internal static class SnapshotJson
    {
        /// <summary>Читает единственный объект, сохраняя строки дат и отклоняя повторные ключи.</summary>
        public static void Validate(string json, Type type)
        {
            using var input = new StringReader(json);
            using var reader = new JsonTextReader(input) { DateParseHandling = DateParseHandling.None };
            var data = JObject.Load(reader, new JsonLoadSettings
            {
                DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
            });

            if (reader.Read())
                throw new JsonException("Лишние данные после объекта.");

            if (type != null)
                Check(data, type);
        }

        /// <summary>Проверяет элементы списков и поля вложенных объектов, пропуская неизвестные поля.</summary>
        private static void Check(JToken token, Type type)
        {
            if (type == typeof(string) || type.IsPrimitive || type.IsEnum)
            {
                if (!MatchesValue(token, type))
                    throw new JsonException($"Поле '{token.Path}' должно иметь тип {type.Name}.");
                return;
            }

            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
            {
                if (!(token is JArray items))
                    throw new JsonException($"Поле '{token.Path}' должно быть массивом.");

                var elementType = type.GetGenericArguments()[0];
                foreach (var item in items)
                    Check(item, elementType);
                return;
            }

            if (!(token is JObject data))
                throw new JsonException($"Поле '{token.Path}' должно быть объектом.");

            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (field.IsNotSerialized || (!field.IsPublic && !field.IsDefined(typeof(SerializeField))))
                    continue;

                if (data.TryGetValue(field.Name, out var value))
                    Check(value, field.FieldType);
            }
        }

        /// <summary>Запрещает неявное преобразование строк в числа и выход за диапазон поля.</summary>
        private static bool MatchesValue(JToken token, Type type)
        {
            if (type == typeof(string))
                return token.Type == JTokenType.String;
            if (type == typeof(bool))
                return token.Type == JTokenType.Boolean;
            if (type == typeof(int) || type.IsEnum)
                return token.Type == JTokenType.Integer && int.TryParse(token.ToString(), out _);
            if (type == typeof(float) && (token.Type == JTokenType.Float || token.Type == JTokenType.Integer))
            {
                var value = (float)token;
                return !float.IsNaN(value) && !float.IsInfinity(value);
            }

            return false;
        }
    }
}
