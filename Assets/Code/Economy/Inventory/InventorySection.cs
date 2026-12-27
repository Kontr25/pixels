using System;
using System.Collections.Generic;
using Game.Player;
using UnityEngine;

namespace Game.Economy
{
    /// <summary>
    /// Сохраняемый раздел состояния игрока со складом ингредиентов, списком сюжетно открытых для покупки позиций
    /// и флагом открытости обмена валют. Не знает каталога контента и правил: неизвестные ключи сохраняются без потерь,
    /// а безопасное списание никогда не бросает исключение.
    /// </summary>
    public sealed class InventorySection : IPlayerStateSection
    {
        /// <summary>
        /// Постоянный ключ раздела склада в сохранении игрока.
        /// </summary>
        public const string SectionKey = "economy_inventory";

        /// <summary>
        /// Ключи ингредиентов на складе в порядке появления (без повторов).
        /// </summary>
        private readonly List<string> _keys = new List<string>();

        /// <summary>
        /// Остатки ингредиентов, соответствующие списку ключей (всегда не меньше нуля).
        /// </summary>
        private readonly List<int> _counts = new List<int>();

        /// <summary>
        /// Уникальные идентификаторы ингредиентов, открытых сюжетом для покупки в магазине.
        /// </summary>
        private readonly List<string> _shopUnlockedIds = new List<string>();

        /// <summary>
        /// Стартовый снимок секции для новой игры и восстановления при отсутствии блока в старом сохранении.
        /// </summary>
        private readonly InventorySnapshot _startingSnapshot;

        /// <summary>
        /// Создаёт раздел склада со стартовым снимком (пустой снимок допустим).
        /// </summary>
        public InventorySection(InventorySnapshot startingSnapshot = null)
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
        public System.Type PayloadType => typeof(InventorySnapshot);

        /// <summary>
        /// Стартовое состояние раздела в виде плоской строки JSON.
        /// </summary>
        public string StartingPayload { get; }

        /// <summary>
        /// Открыт ли игроку обмен валют.
        /// </summary>
        public bool IsCurrencyExchangeUnlocked { get; private set; }

        /// <summary>
        /// Идентификаторы ингредиентов, открытых сюжетом для покупки (только чтение).
        /// </summary>
        public IReadOnlyList<string> ShopUnlockedIngredientIds => _shopUnlockedIds;

        /// <summary>
        /// Возвращает текущий остаток указанного ингредиента на складе. Для неизвестного или пустого ключа — ноль.
        /// </summary>
        public int CountOf(string ingredientId)
        {
            var index = IndexOfItem(ingredientId);
            return index < 0 ? 0 : _counts[index];
        }

        /// <summary>
        /// Снимает независимую копию текущих остатков на складе.
        /// </summary>
        public IngredientAmount[] ReadCopy()
        {
            var copy = new IngredientAmount[_keys.Count];

            for (var index = 0; index < _keys.Count; index++)
                copy[index] = new IngredientAmount(_keys[index], _counts[index]);

            return copy;
        }

        /// <summary>
        /// Открыт ли указанный ингредиент сюжетом для покупки в магазине.
        /// </summary>
        public bool IsUnlockedForShop(string ingredientId)
        {
            return IndexOfUnlocked(ingredientId) >= 0;
        }

        /// <summary>
        /// Пытается добавить указанное количество ингредиента без переполнения <see cref="int.MaxValue"/>.
        /// При пустом ключе, отрицательном количестве или переполнении возвращает ложь и не меняет склад.
        /// </summary>
        public bool TryAdd(string ingredientId, int amount)
        {
            if (string.IsNullOrWhiteSpace(ingredientId))
            {
                Debug.LogWarning($"Раздел '{SectionKey}': отклонена попытка добавить ингредиент с пустым ключом.");
                return false;
            }

            if (amount < 0)
            {
                Debug.LogWarning(
                    $"Раздел '{SectionKey}': отклонена попытка добавить отрицательное количество ({amount}) для '{ingredientId}'.");
                return false;
            }

            if (amount == 0)
                return true;

            var index = IndexOfItem(ingredientId);

            if (index < 0)
            {
                _keys.Add(ingredientId);
                _counts.Add(amount);
                return true;
            }

            var sum = (long)_counts[index] + amount;

            if (sum > int.MaxValue)
            {
                Debug.LogWarning(
                    $"Раздел '{SectionKey}': отклонено добавление {amount} шт. '{ingredientId}' — переполнение int.MaxValue.");
                return false;
            }

            _counts[index] = (int)sum;
            return true;
        }

        /// <summary>
        /// Добавляет указанное количество ингредиента, безопасно зажимая остаток сверху к <see cref="int.MaxValue"/>.
        /// Используется для программной выдачи ресурсов; не открывает ингредиент в магазине.
        /// </summary>
        public int AddClamped(string ingredientId, int amount)
        {
            if (string.IsNullOrWhiteSpace(ingredientId))
            {
                Debug.LogWarning($"Раздел '{SectionKey}': отклонена выдача ингредиента с пустым ключом.");
                return 0;
            }

            if (amount <= 0)
            {
                Debug.LogWarning(
                    $"Раздел '{SectionKey}': отклонена выдача неположительного количества ({amount}) для '{ingredientId}'.");
                return 0;
            }

            var index = IndexOfItem(ingredientId);

            if (index < 0)
            {
                _keys.Add(ingredientId);
                _counts.Add(amount);
                return amount;
            }

            var current = _counts[index];
            var sum = (long)current + amount;

            if (sum > int.MaxValue)
            {
                var added = int.MaxValue - current;
                _counts[index] = int.MaxValue;
                Debug.LogWarning(
                    $"Раздел '{SectionKey}': остаток '{ingredientId}' зажат к int.MaxValue при добавлении {amount}.");
                return added;
            }

            _counts[index] = (int)sum;
            return amount;
        }

        /// <summary>
        /// Забирает указанное количество ингредиента по принципу «всё или ничего».
        /// </summary>
        public bool TryTake(string ingredientId, int amount)
        {
            if (string.IsNullOrWhiteSpace(ingredientId))
            {
                Debug.LogWarning($"Раздел '{SectionKey}': отклонена попытка списать ингредиент с пустым ключом.");
                return false;
            }

            if (amount < 0)
            {
                Debug.LogWarning(
                    $"Раздел '{SectionKey}': отклонена попытка списать отрицательное количество ({amount}) для '{ingredientId}'.");
                return false;
            }

            if (amount == 0)
                return true;

            var index = IndexOfItem(ingredientId);

            if (index < 0 || _counts[index] < amount)
                return false;

            _counts[index] -= amount;
            return true;
        }

        /// <summary>
        /// Безопасно списывает до указанного количества ингредиента: никогда не бросает исключение,
        /// при нехватке списывает весь доступный остаток до нуля и пишет предупреждение в консоль.
        /// </summary>
        public int TakeUpTo(string ingredientId, int amount)
        {
            if (string.IsNullOrWhiteSpace(ingredientId))
            {
                Debug.LogWarning($"Раздел '{SectionKey}': пропущено списание ингредиента с пустым ключом.");
                return 0;
            }

            if (amount < 0)
            {
                Debug.LogWarning(
                    $"Раздел '{SectionKey}': пропущено списание отрицательного количества ({amount}) для '{ingredientId}'.");
                return 0;
            }

            if (amount == 0)
                return 0;

            var index = IndexOfItem(ingredientId);
            var available = index < 0 ? 0 : _counts[index];

            if (available < amount)
            {
                Debug.LogWarning(
                    $"Раздел '{SectionKey}': при списании '{ingredientId}' запрошено {amount}, на складе было {available}; остаток списан до 0.");
            }

            if (index < 0 || available == 0)
                return 0;

            var taken = Math.Min(amount, available);
            _counts[index] = available - taken;
            return taken;
        }

        /// <summary>
        /// Открывает указанный ингредиент для покупки в магазине. Не добавляет штуки на склад.
        /// </summary>
        public bool UnlockIngredientForShop(string ingredientId)
        {
            if (string.IsNullOrWhiteSpace(ingredientId))
            {
                Debug.LogWarning($"Раздел '{SectionKey}': отклонена попытка открыть в магазине ингредиент с пустым ключом.");
                return false;
            }

            if (IndexOfUnlocked(ingredientId) >= 0)
                return false;

            _shopUnlockedIds.Add(ingredientId);
            return true;
        }

        /// <summary>
        /// Закрывает указанный ингредиент в списке сюжетных открытий магазина. Не трогает остатки на складе.
        /// </summary>
        public bool LockIngredientForShop(string ingredientId)
        {
            var index = IndexOfUnlocked(ingredientId);

            if (index < 0)
                return false;

            _shopUnlockedIds.RemoveAt(index);
            return true;
        }

        /// <summary>
        /// Переключает флаг доступности обмена валют.
        /// </summary>
        public void SetCurrencyExchangeUnlocked(bool unlocked)
        {
            IsCurrencyExchangeUnlocked = unlocked;
        }

        /// <summary>
        /// Сериализует текущее состояние склада и флагов экономики в плоскую строку JSON.
        /// </summary>
        public string WritePayload()
        {
            var snapshot = new InventorySnapshot
            {
                IsCurrencyExchangeUnlocked = IsCurrencyExchangeUnlocked
            };

            for (var index = 0; index < _keys.Count; index++)
            {
                snapshot.Items.Add(new InventoryItemSnapshot
                {
                    IngredientId = _keys[index],
                    Count = _counts[index]
                });
            }

            for (var index = 0; index < _shopUnlockedIds.Count; index++)
                snapshot.ShopUnlockedIngredientIds.Add(_shopUnlockedIds[index]);

            return JsonUtility.ToJson(snapshot);
        }

        /// <summary>
        /// Восстанавливает склад и экономические флаги из JSON, безопасно выправляя пустые, повторные и отрицательные строки.
        /// </summary>
        public void ReadPayload(string payload)
        {
            if (string.IsNullOrWhiteSpace(payload))
            {
                RestoreSnapshot(_startingSnapshot);
                return;
            }

            InventorySnapshot snapshot;

            try
            {
                snapshot = JsonUtility.FromJson<InventorySnapshot>(payload);
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"Раздел '{SectionKey}': не удалось прочитать снимок склада ({exception.Message}); применены стартовые данные.");
                RestoreSnapshot(_startingSnapshot);
                return;
            }

            if (snapshot == null)
            {
                Debug.LogWarning($"Раздел '{SectionKey}': пустой снимок склада; применены стартовые данные.");
                RestoreSnapshot(_startingSnapshot);
                return;
            }

            RestoreSnapshot(snapshot);
        }

        /// <summary>
        /// Применяет снимок склада с выправлением недоверенных строк.
        /// </summary>
        private void RestoreSnapshot(InventorySnapshot snapshot)
        {
            _keys.Clear();
            _counts.Clear();
            _shopUnlockedIds.Clear();
            IsCurrencyExchangeUnlocked = snapshot != null && snapshot.IsCurrencyExchangeUnlocked;

            if (snapshot == null)
                return;

            if (snapshot.Items != null)
            {
                for (var index = 0; index < snapshot.Items.Count; index++)
                    RestoreItem(snapshot.Items[index], index);
            }

            if (snapshot.ShopUnlockedIngredientIds != null)
            {
                for (var index = 0; index < snapshot.ShopUnlockedIngredientIds.Count; index++)
                    RestoreUnlockedId(snapshot.ShopUnlockedIngredientIds[index], index);
            }
        }

        /// <summary>
        /// Восстанавливает одну строку остатка склада с проверкой ключа, дубликата и неотрицательности.
        /// </summary>
        private void RestoreItem(InventoryItemSnapshot item, int index)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.IngredientId))
            {
                Debug.LogWarning($"Раздел '{SectionKey}': строка остатка [{index}] отброшена — пустой ключ ингредиента.");
                return;
            }

            if (IndexOfItem(item.IngredientId) >= 0)
            {
                Debug.LogWarning(
                    $"Раздел '{SectionKey}': строка остатка [{index}] отброшена — дубликат ингредиента '{item.IngredientId}'.");
                return;
            }

            var count = item.Count;

            if (count < 0)
            {
                Debug.LogWarning(
                    $"Раздел '{SectionKey}': у ингредиента '{item.IngredientId}' отрицательное количество {count} поднято до 0.");
                count = 0;
            }

            _keys.Add(item.IngredientId);
            _counts.Add(count);
        }

        /// <summary>
        /// Восстанавливает один ключ сюжетного открытия в магазине с отбрасыванием пустых и повторных записей.
        /// </summary>
        private void RestoreUnlockedId(string ingredientId, int index)
        {
            if (string.IsNullOrWhiteSpace(ingredientId))
            {
                Debug.LogWarning($"Раздел '{SectionKey}': пустой ключ сюжетного открытия [{index}] отброшен.");
                return;
            }

            if (IndexOfUnlocked(ingredientId) >= 0)
            {
                Debug.LogWarning(
                    $"Раздел '{SectionKey}': повторный ключ сюжетного открытия '{ingredientId}' [{index}] отброшен.");
                return;
            }

            _shopUnlockedIds.Add(ingredientId);
        }

        /// <summary>
        /// Ищет индекс ингредиента в списке остатков.
        /// </summary>
        private int IndexOfItem(string ingredientId)
        {
            if (string.IsNullOrEmpty(ingredientId))
                return -1;

            for (var index = 0; index < _keys.Count; index++)
                if (string.Equals(_keys[index], ingredientId, StringComparison.Ordinal))
                    return index;

            return -1;
        }

        /// <summary>
        /// Ищет индекс ингредиента в списке сюжетных открытий магазина.
        /// </summary>
        private int IndexOfUnlocked(string ingredientId)
        {
            if (string.IsNullOrEmpty(ingredientId))
                return -1;

            for (var index = 0; index < _shopUnlockedIds.Count; index++)
                if (string.Equals(_shopUnlockedIds[index], ingredientId, StringComparison.Ordinal))
                    return index;

            return -1;
        }

        /// <summary>
        /// Создаёт независимую копию стартового снимка.
        /// </summary>
        private static InventorySnapshot CloneSnapshot(InventorySnapshot source)
        {
            var copy = new InventorySnapshot();

            if (source == null)
                return copy;

            copy.IsCurrencyExchangeUnlocked = source.IsCurrencyExchangeUnlocked;

            if (source.Items != null)
            {
                for (var index = 0; index < source.Items.Count; index++)
                {
                    var item = source.Items[index];

                    if (item == null)
                        continue;

                    copy.Items.Add(new InventoryItemSnapshot
                    {
                        IngredientId = item.IngredientId,
                        Count = item.Count
                    });
                }
            }

            if (source.ShopUnlockedIngredientIds != null)
            {
                for (var index = 0; index < source.ShopUnlockedIngredientIds.Count; index++)
                    copy.ShopUnlockedIngredientIds.Add(source.ShopUnlockedIngredientIds[index]);
            }

            return copy;
        }
    }
}
