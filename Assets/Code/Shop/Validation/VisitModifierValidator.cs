using System;
using System.Collections.Generic;
using Game.Ids;
using Game.Modifiers;

namespace Game.Shop
{
    /// <summary>Проверяет модификаторы визита и предпочтения.</summary>
    internal static class VisitModifierValidator
    {
        /// <summary>
        /// Проверяет правила модификаторов особых скинов гостя: принадлежность скина гостю, отсутствие дублей и валидность записей.
        /// </summary>
        internal static void ValidateGuestSkinModifiers(GuestAsset guest, ValidationState state)
        {
            var rules = guest.SkinModifiers;

            if (rules == null || rules.Count == 0)
                return;

            var validSkins = new HashSet<string>(StringComparer.Ordinal);

            for (var index = 0; index < guest.SkinIds.Count; index++)
            {
                if (!string.IsNullOrWhiteSpace(guest.SkinIds[index]))
                    validSkins.Add(guest.SkinIds[index]);
            }

            var seenRuleSkins = new HashSet<string>(StringComparer.Ordinal);

            for (var index = 0; index < rules.Count; index++)
            {
                var rule = rules[index];
                var context = $"GuestAsset '{guest.name}'.SkinModifiers[{index}]";

                if (rule == null)
                {
                    state.Problems.Add($"{context}: правило не задано.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(rule.SkinId))
                {
                    state.Problems.Add($"{context}: пустой SkinId.");
                }
                else
                {
                    state.IdCheck?.Check(IdFieldKind.GuestSkin, rule.SkinId, $"{context}._skinId");

                    if (!validSkins.Contains(rule.SkinId))
                        state.Problems.Add($"{context}: скин '{rule.SkinId}' отсутствует в SkinIds гостя '{guest.name}'.");

                    if (!seenRuleSkins.Add(rule.SkinId))
                        state.Problems.Add($"{context}: дубликат правила модификаторов для скина '{rule.SkinId}'.");
                }

                ValidateModifiers(rule.Modifiers, $"{context}.Modifiers", state);
            }
        }

        /// <summary>
        /// Проверяет список предпочтений внешности Хорни (грин- и ред-флагов): ровно одна заполненная цель,
        /// валидность вида, ключей и индивидуальных модификаторов.
        /// </summary>
        internal static void ValidateAppearancePreferences(
            IReadOnlyList<GuestAppearancePreference> preferences,
            string context,
            ValidationState state)
        {
            if (preferences == null || preferences.Count == 0)
                return;

            for (var index = 0; index < preferences.Count; index++)
            {
                var rule = preferences[index];
                var ruleContext = $"{context}[{index}]";

                if (rule == null)
                {
                    state.Problems.Add($"{ruleContext}: правило предпочтения не задано.");
                    continue;
                }

                if (!Enum.IsDefined(typeof(AppearancePreferenceKind), rule.Kind))
                    state.Problems.Add($"{ruleContext}: недопустимый вид предпочтения ({rule.Kind}).");

                var hasSkin = !string.IsNullOrWhiteSpace(rule.HorneySkinId);
                var hasOutfit = !string.IsNullOrWhiteSpace(rule.HorneyOutfitId);

                if (!hasSkin && !hasOutfit)
                {
                    state.Problems.Add($"{ruleContext}: не заданы ни HorneySkinId, ни HorneyOutfitId (должно быть заполнено ровно одно поле).");
                }
                else if (hasSkin && hasOutfit)
                {
                    state.Problems.Add($"{ruleContext}: заполнены одновременно HorneySkinId ('{rule.HorneySkinId}') и HorneyOutfitId ('{rule.HorneyOutfitId}') — допустимо ровно одно поле.");
                }

                if (hasSkin)
                {
                    state.IdCheck?.Check(IdFieldKind.HorneySkin, rule.HorneySkinId, $"{ruleContext}._horneySkinId");
                    state.HorneySkinIds.Add(rule.HorneySkinId);
                }

                if (hasOutfit)
                {
                    state.IdCheck?.Check(IdFieldKind.HorneyOutfit, rule.HorneyOutfitId, $"{ruleContext}._horneyOutfitId");
                    state.HorneyOutfitIds.Add(rule.HorneyOutfitId);
                }

                ValidateModifiers(rule.CustomModifiers, $"{ruleContext}.CustomModifiers", state);
            }
        }

        /// <summary>
        /// Проверяет список модификаторов конфига на пустые записи, корректные перечисления, конечные числа
        /// и запрет операции Percent для цели FreeIngredientChance.
        /// </summary>
        internal static void ValidateModifiers(
            IReadOnlyList<ModifierEntry> modifiers,
            string context,
            ValidationState state)
        {
            if (modifiers == null || modifiers.Count == 0)
                return;

            for (var index = 0; index < modifiers.Count; index++)
            {
                var entry = modifiers[index];
                var entryContext = $"{context}[{index}]";

                if (entry == null)
                {
                    state.Problems.Add($"{entryContext}: запись модификатора не задана.");
                    continue;
                }

                if (!Enum.IsDefined(typeof(ModifierTarget), entry.Target))
                    state.Problems.Add($"{entryContext}: недопустимая цель модификатора ({entry.Target}).");

                if (!Enum.IsDefined(typeof(ModifierOperation), entry.Operation))
                    state.Problems.Add($"{entryContext}: недопустимая операция модификатора ({entry.Operation}).");

                if (float.IsNaN(entry.Value) || float.IsInfinity(entry.Value))
                    state.Problems.Add($"{entryContext}: значение модификатора должно быть конечным числом.");

                if (entry.Target == ModifierTarget.FreeIngredientChance && entry.Operation == ModifierOperation.Percent)
                    state.Problems.Add(
                        $"{entryContext}: для цели FreeIngredientChance запрещена операция Percent (задавайте шанс экономии плоскими процентными пунктами Flat).");
            }
        }
    }
}
