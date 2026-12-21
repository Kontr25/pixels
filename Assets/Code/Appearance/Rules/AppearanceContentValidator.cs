using System;
using System.Collections.Generic;
using Game.Ids;
using Game.Modifiers;

namespace Game.Appearance
{
    /// <summary>
    /// Валидатор каталога внешности Хорни: проверяет стартовый скин и аутфит, уникальность и наличие ключей
    /// в справочнике, ацикличность графа <see cref="HorneySkinDefinition.RequiredSkinId"/>, цены, границы
    /// открытия и корректность всех модификаторов визита до старта игры.
    /// </summary>
    public static class AppearanceContentValidator
    {
        /// <summary>
        /// Собирает все ошибки конфигурации каталога внешности Хорни.
        /// </summary>
        public static void CollectProblems(
            HorneyAppearanceCatalog catalog,
            IdCheck idCheck,
            List<string> problems)
        {
            if (problems == null)
                throw new ArgumentNullException(nameof(problems));

            if (catalog == null)
            {
                problems.Add("Не задан каталог внешности Хорни (HorneyAppearanceCatalog).");
                return;
            }

            var skins = catalog.Skins;

            if (skins == null || skins.Count == 0)
            {
                problems.Add($"HorneyAppearanceCatalog '{catalog.name}': список скинов Хорни пуст.");
                return;
            }

            var skinsById = new Dictionary<string, HorneySkinDefinition>(StringComparer.Ordinal);
            var seenOutfitIds = new HashSet<string>(StringComparer.Ordinal);

            for (var index = 0; index < skins.Count; index++)
            {
                ValidateSkinEntry(catalog.name, skins[index], index, skinsById, seenOutfitIds, idCheck, problems);
            }

            ValidateRequiredSkinGraph(catalog.name, skins, skinsById, idCheck, problems);
            ValidateStartingAppearance(catalog, skinsById, idCheck, problems);
        }

        /// <summary>
        /// Проверяет описание одного скина Хорни и всех привязанных к нему аутфитов.
        /// </summary>
        private static void ValidateSkinEntry(
            string catalogName,
            HorneySkinDefinition skin,
            int index,
            Dictionary<string, HorneySkinDefinition> skinsById,
            HashSet<string> seenOutfitIds,
            IdCheck idCheck,
            List<string> problems)
        {
            var context = $"HorneyAppearanceCatalog '{catalogName}'.Skins[{index}]";

            if (skin == null)
            {
                problems.Add($"{context}: запись скина не задана.");
                return;
            }

            if (string.IsNullOrWhiteSpace(skin.Id))
            {
                problems.Add($"{context}: пустой идентификатор скина Хорни.");
            }
            else
            {
                if (!skinsById.TryAdd(skin.Id, skin))
                    problems.Add($"{context}: дубликат идентификатора скина Хорни '{skin.Id}'.");

                idCheck?.Check(IdFieldKind.HorneySkin, skin.Id, $"{context}._id");
            }

            ValidateCommonItemFields(
                $"{context} ('{skin.Id}')",
                skin.CoinsCost,
                skin.LustCost,
                skin.AvailabilityMode,
                skin.UnlockBiomeNumber,
                skin.UnlockDayNumber,
                skin.VisitModifiers,
                problems);

            var outfits = skin.Outfits;

            if (outfits == null)
                return;

            for (var outfitIndex = 0; outfitIndex < outfits.Count; outfitIndex++)
            {
                ValidateOutfitEntry(
                    $"{context} ('{skin.Id}').Outfits[{outfitIndex}]",
                    outfits[outfitIndex],
                    seenOutfitIds,
                    idCheck,
                    problems);
            }
        }

        /// <summary>
        /// Проверяет описание одного аутфита Хорни и глобальную уникальность его ключа среди всех скинов.
        /// </summary>
        private static void ValidateOutfitEntry(
            string context,
            HorneyOutfitDefinition outfit,
            HashSet<string> seenOutfitIds,
            IdCheck idCheck,
            List<string> problems)
        {
            if (outfit == null)
            {
                problems.Add($"{context}: запись аутфита не задана.");
                return;
            }

            if (string.IsNullOrWhiteSpace(outfit.Id))
            {
                problems.Add($"{context}: пустой идентификатор аутфита Хорни.");
            }
            else
            {
                if (!seenOutfitIds.Add(outfit.Id))
                    problems.Add($"{context}: дубликат идентификатора аутфита Хорни '{outfit.Id}'.");

                idCheck?.Check(IdFieldKind.HorneyOutfit, outfit.Id, $"{context}._id");
            }

            ValidateCommonItemFields(
                $"{context} ('{outfit.Id}')",
                outfit.CoinsCost,
                outfit.LustCost,
                outfit.AvailabilityMode,
                outfit.UnlockBiomeNumber,
                outfit.UnlockDayNumber,
                outfit.VisitModifiers,
                problems);
        }

        /// <summary>
        /// Проверяет общие поля скина или аутфита: цены, режим доступности, границы биома/дня и модификаторы.
        /// </summary>
        private static void ValidateCommonItemFields(
            string context,
            int coinsCost,
            int lustCost,
            AppearanceAvailabilityMode availabilityMode,
            int unlockBiomeNumber,
            int unlockDayNumber,
            IReadOnlyList<ModifierEntry> modifiers,
            List<string> problems)
        {
            if (coinsCost < 0)
                problems.Add($"{context}: цена в монетах не может быть отрицательной ({coinsCost}).");

            if (lustCost < 0)
                problems.Add($"{context}: цена в похоти не может быть отрицательной ({lustCost}).");

            if (!Enum.IsDefined(typeof(AppearanceAvailabilityMode), availabilityMode))
                problems.Add($"{context}: недопустимый режим доступности ({availabilityMode}).");

            if (availabilityMode == AppearanceAvailabilityMode.FromBiomeDay)
            {
                if (unlockBiomeNumber < 1)
                    problems.Add($"{context}: UnlockBiomeNumber должен быть не меньше 1.");

                if (unlockDayNumber < 1)
                    problems.Add($"{context}: UnlockDayNumber должен быть не меньше 1.");
            }

            ValidateModifiers(modifiers, $"{context}.VisitModifiers", problems);
        }

        /// <summary>
        /// Проверяет ссылки <see cref="HorneySkinDefinition.RequiredSkinId"/> на существование и отсутствие циклов.
        /// </summary>
        private static void ValidateRequiredSkinGraph(
            string catalogName,
            IReadOnlyList<HorneySkinDefinition> skins,
            Dictionary<string, HorneySkinDefinition> skinsById,
            IdCheck idCheck,
            List<string> problems)
        {
            for (var index = 0; index < skins.Count; index++)
            {
                var skin = skins[index];

                if (skin == null || string.IsNullOrWhiteSpace(skin.RequiredSkinId))
                    continue;

                var context = $"HorneyAppearanceCatalog '{catalogName}'.Skins[{index}] ('{skin.Id}')";
                idCheck?.Check(IdFieldKind.HorneySkin, skin.RequiredSkinId, $"{context}._requiredSkinId");

                if (!skinsById.ContainsKey(skin.RequiredSkinId))
                    problems.Add($"{context}: требуемый предыдущий скин '{skin.RequiredSkinId}' не найден в каталоге.");
            }

            var visitState = new Dictionary<string, int>(StringComparer.Ordinal);

            foreach (var pair in skinsById)
            {
                if (visitState.TryGetValue(pair.Key, out var state) && state != 0)
                    continue;

                DetectCycleFrom(catalogName, pair.Key, skinsById, visitState, problems);
            }
        }

        /// <summary>
        /// Обходит цепочку зависимостей <see cref="HorneySkinDefinition.RequiredSkinId"/> для выявления циклов.
        /// </summary>
        private static void DetectCycleFrom(
            string catalogName,
            string startId,
            Dictionary<string, HorneySkinDefinition> skinsById,
            Dictionary<string, int> visitState,
            List<string> problems)
        {
            var chain = new List<string>();
            var currentId = startId;

            while (!string.IsNullOrEmpty(currentId) && skinsById.TryGetValue(currentId, out var currentSkin))
            {
                if (visitState.TryGetValue(currentId, out var state))
                {
                    if (state == 1)
                    {
                        problems.Add(
                            $"HorneyAppearanceCatalog '{catalogName}': обнаружен цикл в цепочке RequiredSkinId через скин '{currentId}'.");
                    }

                    break;
                }

                visitState[currentId] = 1;
                chain.Add(currentId);
                currentId = currentSkin.RequiredSkinId;
            }

            for (var index = 0; index < chain.Count; index++)
                visitState[chain[index]] = 2;
        }

        /// <summary>
        /// Проверяет корректность стартового скина и опционального стартового аутфита каталога.
        /// </summary>
        private static void ValidateStartingAppearance(
            HorneyAppearanceCatalog catalog,
            Dictionary<string, HorneySkinDefinition> skinsById,
            IdCheck idCheck,
            List<string> problems)
        {
            if (string.IsNullOrWhiteSpace(catalog.StartingSkinId))
            {
                problems.Add($"HorneyAppearanceCatalog '{catalog.name}': не задан стартовый скин (StartingSkinId).");
                return;
            }

            idCheck?.Check(
                IdFieldKind.HorneySkin,
                catalog.StartingSkinId,
                $"HorneyAppearanceCatalog '{catalog.name}'._startingSkinId");

            if (!skinsById.TryGetValue(catalog.StartingSkinId, out var startingSkin))
            {
                problems.Add(
                    $"HorneyAppearanceCatalog '{catalog.name}': стартовый скин '{catalog.StartingSkinId}' не найден в списке Skins.");
                return;
            }

            if (startingSkin.AvailabilityMode != AppearanceAvailabilityMode.Always)
                problems.Add(
                    $"HorneyAppearanceCatalog '{catalog.name}': стартовый скин '{startingSkin.Id}' должен иметь режим доступности Always.");

            if (!startingSkin.IsFree)
                problems.Add(
                    $"HorneyAppearanceCatalog '{catalog.name}': стартовый скин '{startingSkin.Id}' должен быть бесплатным (цена 0/0).");

            if (!string.IsNullOrWhiteSpace(startingSkin.RequiredSkinId))
                problems.Add(
                    $"HorneyAppearanceCatalog '{catalog.name}': у стартового скина '{startingSkin.Id}' поле RequiredSkinId должно быть пустым.");

            if (string.IsNullOrWhiteSpace(catalog.StartingOutfitId))
                return;

            idCheck?.Check(
                IdFieldKind.HorneyOutfit,
                catalog.StartingOutfitId,
                $"HorneyAppearanceCatalog '{catalog.name}'._startingOutfitId");

            if (!startingSkin.TryGetOutfit(catalog.StartingOutfitId, out var startingOutfit))
            {
                problems.Add(
                    $"HorneyAppearanceCatalog '{catalog.name}': стартовый аутфит '{catalog.StartingOutfitId}' не принадлежит стартовому скину '{startingSkin.Id}'.");
                return;
            }

            if (startingOutfit.AvailabilityMode != AppearanceAvailabilityMode.Always)
                problems.Add(
                    $"HorneyAppearanceCatalog '{catalog.name}': стартовый аутфит '{startingOutfit.Id}' должен иметь режим доступности Always.");

            if (!startingOutfit.IsFree)
                problems.Add(
                    $"HorneyAppearanceCatalog '{catalog.name}': стартовый аутфит '{startingOutfit.Id}' должен быть бесплатным (цена 0/0).");
        }

        /// <summary>
        /// Проверяет список модификаторов на пустые записи, валидные перечисления, конечные значения
        /// и запрет операции Percent для цели FreeIngredientChance.
        /// </summary>
        private static void ValidateModifiers(
            IReadOnlyList<ModifierEntry> modifiers,
            string context,
            List<string> problems)
        {
            if (modifiers == null || modifiers.Count == 0)
                return;

            for (var index = 0; index < modifiers.Count; index++)
            {
                var entry = modifiers[index];
                var entryContext = $"{context}[{index}]";

                if (entry == null)
                {
                    problems.Add($"{entryContext}: запись модификатора не задана.");
                    continue;
                }

                if (!Enum.IsDefined(typeof(ModifierTarget), entry.Target))
                    problems.Add($"{entryContext}: недопустимая цель модификатора ({entry.Target}).");

                if (!Enum.IsDefined(typeof(ModifierOperation), entry.Operation))
                    problems.Add($"{entryContext}: недопустимая операция модификатора ({entry.Operation}).");

                if (float.IsNaN(entry.Value) || float.IsInfinity(entry.Value))
                    problems.Add($"{entryContext}: значение модификатора должно быть конечным числом.");

                if (entry.Target == ModifierTarget.FreeIngredientChance && entry.Operation == ModifierOperation.Percent)
                    problems.Add(
                        $"{entryContext}: для цели FreeIngredientChance запрещена операция Percent (задавайте шанс экономии плоскими процентными пунктами Flat).");
            }
        }
    }
}
