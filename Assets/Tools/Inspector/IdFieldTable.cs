using System;
using System.Collections.Generic;
using System.Reflection;
using Game.Ids;
using UnityEditor;
using UnityEngine;

namespace Game.Tools.Inspector.Editor
{
    /// <summary>
    /// Таблица соответствия «полное имя типа + имя поля → вид идентификатора» для выпадающих списков Odin.
    /// При загрузке редактора автоматически проверяет, что все зарегистрированные типы и поля существуют.
    /// </summary>
    [InitializeOnLoad]
    public static class IdFieldTable
    {
        /// <summary>
        /// Зарегистрированные поля, сгруппированные по полному имени типа.
        /// </summary>
        private static readonly Dictionary<string, Dictionary<string, IdFieldKind>> Fields = Build();

        /// <summary>
        /// Запускает самопроверку таблицы при загрузке домена редактора.
        /// </summary>
        static IdFieldTable()
        {
            Validate();
        }

        /// <summary>
        /// Возвращает вид идентификатора для указанного типа и имени поля.
        /// </summary>
        public static bool TryGetField(Type owner, string member, out IdFieldKind field)
        {
            field = default;

            if (owner == null || owner.FullName == null)
                return false;

            return Fields.TryGetValue(owner.FullName, out var members) && members.TryGetValue(member, out field);
        }

        /// <summary>
        /// Есть ли в таблице хотя бы одно поле указанного типа.
        /// </summary>
        public static bool Knows(Type owner)
        {
            return owner != null && owner.FullName != null && Fields.ContainsKey(owner.FullName);
        }

        /// <summary>
        /// Собирает список устаревших или ошибочных записей таблицы (отсутствующий тип или поле).
        /// </summary>
        public static List<string> CollectProblems()
        {
            var problems = new List<string>();

            foreach (var pair in Fields)
            {
                var owner = FindType(pair.Key);

                if (owner == null)
                {
                    problems.Add($"типа '{pair.Key}' нет в проекте");
                    continue;
                }

                foreach (var member in pair.Value)
                    if (FindField(owner, member.Key) == null)
                        problems.Add($"у типа '{pair.Key}' нет поля '{member.Key}'");
            }

            return problems;
        }

        /// <summary>
        /// Проверяет таблицу и выводит найденные расхождения в консоль Unity.
        /// </summary>
        public static bool Validate()
        {
            var problems = CollectProblems();

            for (var index = 0; index < problems.Count; index++)
                Debug.LogError($"Таблица полей идентификаторов: {problems[index]}.");

            return problems.Count == 0;
        }

        /// <summary>
        /// Собирает таблицу всех строковых полей идентификаторов проекта.
        /// </summary>
        private static Dictionary<string, Dictionary<string, IdFieldKind>> Build()
        {
            var table = new Dictionary<string, Dictionary<string, IdFieldKind>>(StringComparer.Ordinal);

            Add(table, "Game.Shop.ProductAsset", "_id", IdFieldKind.Product);
            Add(table, "Game.Shop.OrderAsset", "_id", IdFieldKind.Order);
            Add(table, "Game.Shop.GuestAsset", "_id", IdFieldKind.Guest);
            Add(table, "Game.Shop.GuestAsset", "_skinIds", IdFieldKind.GuestSkin);
            Add(table, "Game.Shop.ShopDayConfig", "_dayId", IdFieldKind.Day);
            Add(table, "Game.Shop.BiomeConfig", "_biomeId", IdFieldKind.Biome);
            Add(table, "Game.Shop.BiomeConfig", "_regularGuestIds", IdFieldKind.Guest);
            Add(table, "Game.Shop.FixedVisitSlot", "_guestId", IdFieldKind.Guest);
            Add(table, "Game.Shop.FixedVisitSlot", "_fixedSkinId", IdFieldKind.GuestSkin);
            Add(table, "Game.Shop.FixedVisitSlot", "_scriptedVisitId", IdFieldKind.ScriptedVisit);
            Add(table, "Game.ShopView.BiomeLookEntry", "_biomeId", IdFieldKind.Biome);
            Add(table, "Game.ShopView.ProductLookEntry", "_id", IdFieldKind.Product);
            Add(table, "Game.ShopView.ProductVariantLookEntry", "_id", IdFieldKind.ProductVariant);
            Add(table, "Game.ShopView.IngredientLookEntry", "_id", IdFieldKind.Ingredient);
            Add(table, "Game.ShopView.GuestLookEntry", "_guestId", IdFieldKind.Guest);
            Add(table, "Game.ShopView.GuestSkinLook", "_skinId", IdFieldKind.GuestSkin);
            Add(table, "Game.Economy.IngredientDefinition", "_id", IdFieldKind.Ingredient);
            Add(table, "Game.Economy.IngredientAmount", "_ingredientId", IdFieldKind.Ingredient);
            Add(table, "Game.Shop.RecipeIngredient", "_ingredientId", IdFieldKind.Ingredient);
            Add(table, "Game.Shop.ProductVariantDefinition", "_variantId", IdFieldKind.ProductVariant);
            Add(table, "Game.Shop.OrderProductOption", "_variantId", IdFieldKind.ProductVariant);
            Add(table, "Game.Appearance.HorneyAppearanceCatalog", "_startingSkinId", IdFieldKind.HorneySkin);
            Add(table, "Game.Appearance.HorneyAppearanceCatalog", "_startingOutfitId", IdFieldKind.HorneyOutfit);
            Add(table, "Game.Appearance.HorneySkinDefinition", "_id", IdFieldKind.HorneySkin);
            Add(table, "Game.Appearance.HorneySkinDefinition", "_requiredSkinId", IdFieldKind.HorneySkin);
            Add(table, "Game.Appearance.HorneyOutfitDefinition", "_id", IdFieldKind.HorneyOutfit);
            Add(table, "Game.Shop.GuestSkinModifierRule", "_skinId", IdFieldKind.GuestSkin);
            Add(table, "Game.Shop.GuestAppearancePreference", "_horneySkinId", IdFieldKind.HorneySkin);
            Add(table, "Game.Shop.GuestAppearancePreference", "_horneyOutfitId", IdFieldKind.HorneyOutfit);
            Add(table, "Game.ShopView.HorneySkinLookEntry", "_id", IdFieldKind.HorneySkin);
            Add(table, "Game.ShopView.HorneyOutfitLookEntry", "_id", IdFieldKind.HorneyOutfit);

            return table;
        }

        /// <summary>
        /// Добавляет одну запись поля в таблицу.
        /// </summary>
        private static void Add(
            Dictionary<string, Dictionary<string, IdFieldKind>> table,
            string owner,
            string member,
            IdFieldKind field)
        {
            if (!table.TryGetValue(owner, out var members))
            {
                members = new Dictionary<string, IdFieldKind>(StringComparer.Ordinal);
                table[owner] = members;
            }

            members[member] = field;
        }

        /// <summary>
        /// Ищет тип по полному имени среди всех загруженных сборок домена.
        /// </summary>
        internal static Type FindType(string fullName)
        {
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();

            for (var index = 0; index < assemblies.Length; index++)
            {
                var type = assemblies[index].GetType(fullName, false);

                if (type != null)
                    return type;
            }

            return null;
        }

        /// <summary>
        /// Ищет поле по имени у типа и его базовых классов.
        /// </summary>
        internal static FieldInfo FindField(Type owner, string name)
        {
            const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            for (var type = owner; type != null; type = type.BaseType)
            {
                var field = type.GetField(name, Flags | BindingFlags.DeclaredOnly);

                if (field != null)
                    return field;
            }

            return null;
        }
    }
}
