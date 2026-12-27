using System;
using System.Collections.Generic;
using Game.Player;
using UnityEngine;

namespace Game.Appearance
{
    /// <summary>
    /// Сохраняемый раздел состояния игрока с гардеробом Хорни: открытые скины и аутфиты,
    /// сюжетно разблокированные позиции, последний выбранный аутфит для каждого скина и текущий надетый облик.
    /// Не знает каталога контента и правил: неизвестные ключи из старых сохранений переносятся без потерь.
    /// </summary>
    public sealed class WardrobeSection : IPlayerStateSection
    {
        /// <summary>
        /// Постоянный ключ раздела гардероба в сохранении игрока.
        /// </summary>
        public const string SectionKey = "appearance_wardrobe";

        /// <summary>
        /// Уникальные идентификаторы открытых (купленных или выданных) скинов Хорни.
        /// </summary>
        private readonly List<string> _ownedSkinIds = new List<string>();

        /// <summary>
        /// Уникальные идентификаторы открытых (купленных или выданных) аутфитов Хорни.
        /// </summary>
        private readonly List<string> _ownedOutfitIds = new List<string>();

        /// <summary>
        /// Уникальные идентификаторы скинов, открытых к покупке через программное API.
        /// </summary>
        private readonly List<string> _storyUnlockedSkinIds = new List<string>();

        /// <summary>
        /// Уникальные идентификаторы аутфитов, открытых к покупке через программное API.
        /// </summary>
        private readonly List<string> _storyUnlockedOutfitIds = new List<string>();

        /// <summary>
        /// Уникальные пары «скин → последний выбранный аутфит этого скина».
        /// </summary>
        private readonly List<SkinLastOutfitSnapshot> _lastOutfitPerSkin = new List<SkinLastOutfitSnapshot>();

        /// <summary>
        /// Стартовый снимок для новой игры и старых сохранений без раздела гардероба.
        /// </summary>
        private readonly WardrobeSnapshot _startingSnapshot;

        /// <summary>
        /// Создаёт раздел гардероба со стартовым снимком (пустой снимок допустим).
        /// </summary>
        public WardrobeSection(WardrobeSnapshot startingSnapshot = null)
        {
            _startingSnapshot = CloneSnapshot(startingSnapshot);
            StartingPayload = JsonUtility.ToJson(_startingSnapshot);
            RestoreSnapshot(_startingSnapshot);
        }

        /// <summary>
        /// Постоянный ключ раздела в сохранении.
        /// </summary>
        public string Key => SectionKey;

        /// <summary>Тип снимка для проверки полей до восстановления раздела.</summary>
        public System.Type PayloadType => typeof(WardrobeSnapshot);

        /// <summary>
        /// Стартовое состояние раздела в виде плоской строки JSON.
        /// </summary>
        public string StartingPayload { get; }

        /// <summary>
        /// Идентификатор текущего надетого скина Хорни (всегда не null).
        /// </summary>
        public string EquippedSkinId { get; private set; } = string.Empty;

        /// <summary>
        /// Идентификатор текущего надетого аутфита Хорни или пустая строка для базового вида (всегда не null).
        /// </summary>
        public string EquippedOutfitId { get; private set; } = string.Empty;

        /// <summary>
        /// Список открытых скинов Хорни (только чтение).
        /// </summary>
        public IReadOnlyList<string> OwnedSkinIds => _ownedSkinIds;

        /// <summary>
        /// Список открытых аутфитов Хорни (только чтение).
        /// </summary>
        public IReadOnlyList<string> OwnedOutfitIds => _ownedOutfitIds;

        /// <summary>
        /// Список сюжетно открытых к покупке скинов Хорни (только чтение).
        /// </summary>
        public IReadOnlyList<string> StoryUnlockedSkinIds => _storyUnlockedSkinIds;

        /// <summary>
        /// Список сюжетно открытых к покупке аутфитов Хорни (только чтение).
        /// </summary>
        public IReadOnlyList<string> StoryUnlockedOutfitIds => _storyUnlockedOutfitIds;

        /// <summary>
        /// Открыт ли указанный скин Хорни (куплен или выдан).
        /// </summary>
        public bool HasOwnedSkin(string skinId)
        {
            return ContainsOrdinal(_ownedSkinIds, skinId);
        }

        /// <summary>
        /// Открыт ли указанный аутфит Хорни (куплен или выдан).
        /// </summary>
        public bool HasOwnedOutfit(string outfitId)
        {
            return ContainsOrdinal(_ownedOutfitIds, outfitId);
        }

        /// <summary>
        /// Разблокирован ли указанный скин к покупке сюжетно.
        /// </summary>
        public bool IsSkinStoryUnlocked(string skinId)
        {
            return ContainsOrdinal(_storyUnlockedSkinIds, skinId);
        }

        /// <summary>
        /// Разблокирован ли указанный аутфит к покупке сюжетно.
        /// </summary>
        public bool IsOutfitStoryUnlocked(string outfitId)
        {
            return ContainsOrdinal(_storyUnlockedOutfitIds, outfitId);
        }

        /// <summary>
        /// Возвращает последний выбранный аутфит для указанного скина или пустую строку (базовый вид).
        /// </summary>
        public string GetLastOutfitForSkin(string skinId)
        {
            var index = IndexOfLastOutfit(skinId);
            return index < 0 ? string.Empty : _lastOutfitPerSkin[index].OutfitId ?? string.Empty;
        }

        /// <summary>
        /// Добавляет скин в список открытых. Возвращает ложь, если ключ пуст или уже открыт.
        /// </summary>
        public bool AddOwnedSkin(string skinId)
        {
            if (string.IsNullOrWhiteSpace(skinId) || ContainsOrdinal(_ownedSkinIds, skinId))
                return false;

            _ownedSkinIds.Add(skinId);
            return true;
        }

        /// <summary>
        /// Добавляет аутфит в список открытых. Возвращает ложь, если ключ пуст или уже открыт.
        /// </summary>
        public bool AddOwnedOutfit(string outfitId)
        {
            if (string.IsNullOrWhiteSpace(outfitId) || ContainsOrdinal(_ownedOutfitIds, outfitId))
                return false;

            _ownedOutfitIds.Add(outfitId);
            return true;
        }

        /// <summary>
        /// Помечает скин открытым к покупке сюжетно. Возвращает ложь, если ключ пуст или уже разблокирован.
        /// </summary>
        public bool UnlockSkinForStory(string skinId)
        {
            if (string.IsNullOrWhiteSpace(skinId) || ContainsOrdinal(_storyUnlockedSkinIds, skinId))
                return false;

            _storyUnlockedSkinIds.Add(skinId);
            return true;
        }

        /// <summary>
        /// Помечает аутфит открытым к покупке сюжетно. Возвращает ложь, если ключ пуст или уже разблокирован.
        /// </summary>
        public bool UnlockOutfitForStory(string outfitId)
        {
            if (string.IsNullOrWhiteSpace(outfitId) || ContainsOrdinal(_storyUnlockedOutfitIds, outfitId))
                return false;

            _storyUnlockedOutfitIds.Add(outfitId);
            return true;
        }

        /// <summary>
        /// Устанавливает текущий надетый скин и аутфит Хорни (пустой аутфит означает базовый вид).
        /// </summary>
        public void SetEquipped(string skinId, string outfitId)
        {
            EquippedSkinId = string.IsNullOrWhiteSpace(skinId) ? string.Empty : skinId;
            EquippedOutfitId = string.IsNullOrWhiteSpace(outfitId) ? string.Empty : outfitId;
        }

        /// <summary>
        /// Запоминает последний выбранный аутфит (или пустую строку для базового вида) за указанным скином.
        /// </summary>
        public void SetLastOutfitForSkin(string skinId, string outfitId)
        {
            if (string.IsNullOrWhiteSpace(skinId))
                return;

            var normalizedOutfit = string.IsNullOrWhiteSpace(outfitId) ? string.Empty : outfitId;
            var index = IndexOfLastOutfit(skinId);

            if (index >= 0)
            {
                _lastOutfitPerSkin[index].OutfitId = normalizedOutfit;
                return;
            }

            _lastOutfitPerSkin.Add(new SkinLastOutfitSnapshot
            {
                SkinId = skinId,
                OutfitId = normalizedOutfit
            });
        }

        /// <summary>
        /// Сериализует текущее состояние гардероба в плоскую строку JSON.
        /// </summary>
        public string WritePayload()
        {
            var snapshot = new WardrobeSnapshot
            {
                EquippedSkinId = EquippedSkinId,
                EquippedOutfitId = EquippedOutfitId
            };

            CopyStrings(_ownedSkinIds, snapshot.OwnedSkinIds);
            CopyStrings(_ownedOutfitIds, snapshot.OwnedOutfitIds);
            CopyStrings(_storyUnlockedSkinIds, snapshot.StoryUnlockedSkinIds);
            CopyStrings(_storyUnlockedOutfitIds, snapshot.StoryUnlockedOutfitIds);

            for (var index = 0; index < _lastOutfitPerSkin.Count; index++)
            {
                var pair = _lastOutfitPerSkin[index];
                snapshot.LastOutfitPerSkin.Add(new SkinLastOutfitSnapshot
                {
                    SkinId = pair.SkinId,
                    OutfitId = pair.OutfitId
                });
            }

            return JsonUtility.ToJson(snapshot);
        }

        /// <summary>
        /// Восстанавливает состояние гардероба из JSON, безопасно очищая пустые и дублирующиеся строки
        /// без потери неизвестных идентификаторов и без выброса исключений.
        /// </summary>
        public void ReadPayload(string payload)
        {
            if (string.IsNullOrWhiteSpace(payload))
            {
                RestoreSnapshot(_startingSnapshot);
                return;
            }

            WardrobeSnapshot snapshot;

            try
            {
                snapshot = JsonUtility.FromJson<WardrobeSnapshot>(payload);
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"Раздел '{SectionKey}': не удалось прочитать снимок гардероба ({exception.Message}); применены стартовые данные.");
                RestoreSnapshot(_startingSnapshot);
                return;
            }

            if (snapshot == null)
            {
                Debug.LogWarning($"Раздел '{SectionKey}': пустой снимок гардероба; применены стартовые данные.");
                RestoreSnapshot(_startingSnapshot);
                return;
            }

            RestoreSnapshot(snapshot);
        }

        /// <summary>
        /// Применяет снимок гардероба с очисткой пустых и дублирующихся записей.
        /// </summary>
        private void RestoreSnapshot(WardrobeSnapshot snapshot)
        {
            _ownedSkinIds.Clear();
            _ownedOutfitIds.Clear();
            _storyUnlockedSkinIds.Clear();
            _storyUnlockedOutfitIds.Clear();
            _lastOutfitPerSkin.Clear();
            EquippedSkinId = string.Empty;
            EquippedOutfitId = string.Empty;

            if (snapshot == null)
                return;

            EquippedSkinId = string.IsNullOrWhiteSpace(snapshot.EquippedSkinId)
                ? string.Empty
                : snapshot.EquippedSkinId;
            EquippedOutfitId = string.IsNullOrWhiteSpace(snapshot.EquippedOutfitId)
                ? string.Empty
                : snapshot.EquippedOutfitId;

            RestoreUniqueStrings(snapshot.OwnedSkinIds, _ownedSkinIds, "OwnedSkinIds");
            RestoreUniqueStrings(snapshot.OwnedOutfitIds, _ownedOutfitIds, "OwnedOutfitIds");
            RestoreUniqueStrings(snapshot.StoryUnlockedSkinIds, _storyUnlockedSkinIds, "StoryUnlockedSkinIds");
            RestoreUniqueStrings(snapshot.StoryUnlockedOutfitIds, _storyUnlockedOutfitIds, "StoryUnlockedOutfitIds");
            RestoreLastOutfitPairs(snapshot.LastOutfitPerSkin);
        }

        /// <summary>
        /// Восстанавливает список уникальных непустых строковых ключей с предупреждением при отбросе брака.
        /// </summary>
        private static void RestoreUniqueStrings(List<string> source, List<string> target, string fieldName)
        {
            if (source == null)
                return;

            for (var index = 0; index < source.Count; index++)
            {
                var value = source[index];

                if (string.IsNullOrWhiteSpace(value))
                {
                    Debug.LogWarning($"Раздел '{SectionKey}': пустой ключ в {fieldName}[{index}] отброшен.");
                    continue;
                }

                if (ContainsOrdinal(target, value))
                {
                    Debug.LogWarning(
                        $"Раздел '{SectionKey}': дубликат ключа '{value}' в {fieldName}[{index}] отброшен.");
                    continue;
                }

                target.Add(value);
            }
        }

        /// <summary>
        /// Восстанавливает список пар последнего аутфита по скинам с очисткой пустых и дублирующихся скинов.
        /// </summary>
        private void RestoreLastOutfitPairs(List<SkinLastOutfitSnapshot> source)
        {
            if (source == null)
                return;

            for (var index = 0; index < source.Count; index++)
            {
                var pair = source[index];

                if (pair == null || string.IsNullOrWhiteSpace(pair.SkinId))
                {
                    Debug.LogWarning($"Раздел '{SectionKey}': запись LastOutfitPerSkin[{index}] с пустым SkinId отброшена.");
                    continue;
                }

                if (IndexOfLastOutfit(pair.SkinId) >= 0)
                {
                    Debug.LogWarning(
                        $"Раздел '{SectionKey}': дубликат SkinId '{pair.SkinId}' в LastOutfitPerSkin[{index}] отброшен.");
                    continue;
                }

                _lastOutfitPerSkin.Add(new SkinLastOutfitSnapshot
                {
                    SkinId = pair.SkinId,
                    OutfitId = string.IsNullOrWhiteSpace(pair.OutfitId) ? string.Empty : pair.OutfitId
                });
            }
        }

        /// <summary>
        /// Ищет индекс записи последнего аутфита для указанного скина.
        /// </summary>
        private int IndexOfLastOutfit(string skinId)
        {
            if (string.IsNullOrEmpty(skinId))
                return -1;

            for (var index = 0; index < _lastOutfitPerSkin.Count; index++)
            {
                if (string.Equals(_lastOutfitPerSkin[index].SkinId, skinId, StringComparison.Ordinal))
                    return index;
            }

            return -1;
        }

        /// <summary>
        /// Проверяет наличие строки в списке точным посимвольным сравнением.
        /// </summary>
        private static bool ContainsOrdinal(List<string> list, string value)
        {
            if (string.IsNullOrEmpty(value))
                return false;

            for (var index = 0; index < list.Count; index++)
            {
                if (string.Equals(list[index], value, StringComparison.Ordinal))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Копирует элементы списка строк в целевой список.
        /// </summary>
        private static void CopyStrings(List<string> source, List<string> target)
        {
            if (source == null)
                return;

            for (var index = 0; index < source.Count; index++)
                target.Add(source[index]);
        }

        /// <summary>
        /// Создаёт независимую копию стартового снимка гардероба.
        /// </summary>
        private static WardrobeSnapshot CloneSnapshot(WardrobeSnapshot source)
        {
            var copy = new WardrobeSnapshot();

            if (source == null)
                return copy;

            copy.EquippedSkinId = source.EquippedSkinId ?? string.Empty;
            copy.EquippedOutfitId = source.EquippedOutfitId ?? string.Empty;
            CopyStrings(source.OwnedSkinIds, copy.OwnedSkinIds);
            CopyStrings(source.OwnedOutfitIds, copy.OwnedOutfitIds);
            CopyStrings(source.StoryUnlockedSkinIds, copy.StoryUnlockedSkinIds);
            CopyStrings(source.StoryUnlockedOutfitIds, copy.StoryUnlockedOutfitIds);

            if (source.LastOutfitPerSkin != null)
            {
                for (var index = 0; index < source.LastOutfitPerSkin.Count; index++)
                {
                    var pair = source.LastOutfitPerSkin[index];

                    if (pair == null)
                        continue;

                    copy.LastOutfitPerSkin.Add(new SkinLastOutfitSnapshot
                    {
                        SkinId = pair.SkinId ?? string.Empty,
                        OutfitId = pair.OutfitId ?? string.Empty
                    });
                }
            }

            return copy;
        }
    }
}
