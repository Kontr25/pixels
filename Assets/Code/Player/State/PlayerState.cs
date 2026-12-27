using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Ядро данных игрока: хранит базовые валюты (всегда не ниже нуля) и реестр подключаемых разделов механик.
    /// Нераспознанные блоки снимка сохраняются без потерь и переносятся в следующий снимок как есть.
    /// </summary>
    public sealed class PlayerState
    {
        /// <summary>
        /// Стартовые значения валют для новой игры.
        /// </summary>
        private readonly PlayerStartingDataAsset _startingData;

        /// <summary>
        /// Подключённые разделы механик в порядке подключения.
        /// </summary>
        private readonly List<IPlayerStateSection> _sections = new List<IPlayerStateSection>();

        /// <summary>
        /// Блоки снимка, для которых нет подключённого раздела: переносятся в новый снимок без потерь.
        /// </summary>
        private readonly List<PlayerSectionSnapshot> _unknownBlocks = new List<PlayerSectionSnapshot>();

        /// <summary>
        /// Создаёт состояние игрока и заполняет валюты стартовыми значениями.
        /// </summary>
        public PlayerState(PlayerStartingDataAsset startingData)
        {
            _startingData = startingData != null ? startingData : throw new ArgumentNullException(nameof(startingData));
            Currencies = new PlayerCurrencies(this);
            Coins = ClampNonNegative(_startingData.StartingCoins);
            Lust = ClampNonNegative(_startingData.StartingLust);
        }

        /// <summary>
        /// Изменились монеты или похоть игрока.
        /// </summary>
        public event Action<int, int> CurrenciesChanged;

        /// <summary>Доступ к балансу без команд изменения игрока.</summary>
        public PlayerCurrencies Currencies { get; }

        /// <summary>
        /// Текущее количество монет (всегда не меньше нуля).
        /// </summary>
        public int Coins { get; private set; }

        /// <summary>
        /// Текущее количество похоти (всегда не меньше нуля).
        /// </summary>
        public int Lust { get; private set; }

        /// <summary>
        /// Подключает раздел механики с уникальным непустым ключом и переводит его в стартовое состояние.
        /// </summary>
        public void Attach(IPlayerStateSection section)
        {
            if (section == null)
                throw new ArgumentNullException(nameof(section));

            if (string.IsNullOrWhiteSpace(section.Key))
                throw new ArgumentException("Раздел состояния игрока обязан иметь непустой ключ.", nameof(section));

            if (Find(section.Key) != null)
                throw new InvalidOperationException($"Раздел состояния игрока с ключом '{section.Key}' уже подключён.");

            _sections.Add(section);
            section.ReadPayload(section.StartingPayload);
        }

        /// <summary>
        /// Возвращает подключённый раздел указанного типа или бросает исключение, если он не подключён.
        /// </summary>
        public TSection RequireSection<TSection>() where TSection : class, IPlayerStateSection
        {
            for (var index = 0; index < _sections.Count; index++)
                if (_sections[index] is TSection typed)
                    return typed;

            throw new InvalidOperationException($"Раздел состояния игрока типа '{typeof(TSection).Name}' не подключён.");
        }

        /// <summary>
        /// Сбрасывает валюты, забывает незнакомые блоки и переводит все подключённые разделы в стартовое состояние.
        /// </summary>
        public void StartNewGame()
        {
            _unknownBlocks.Clear();
            Coins = ClampNonNegative(_startingData.StartingCoins);
            Lust = ClampNonNegative(_startingData.StartingLust);

            for (var index = 0; index < _sections.Count; index++)
            {
                var section = _sections[index];
                section.ReadPayload(section.StartingPayload);
            }

            CurrenciesChanged?.Invoke(Coins, Lust);
        }

        /// <summary>
        /// Применяет изменение монет и похоти одной операцией, не позволяя балансам опуститься ниже нуля.
        /// </summary>
        public void ApplyCurrenciesDelta(int coinsDelta, int lustDelta)
        {
            var nextCoins = ClampSum(Coins, coinsDelta);
            var nextLust = ClampSum(Lust, lustDelta);

            if (nextCoins == Coins && nextLust == Lust)
                return;

            Coins = nextCoins;
            Lust = nextLust;
            CurrenciesChanged?.Invoke(Coins, Lust);
        }

        /// <summary>
        /// Снимает полный снимок состояния игрока вместе с сохранёнными незнакомыми блоками.
        /// </summary>
        public PlayerStateSnapshot TakeSnapshot()
        {
            var snapshot = new PlayerStateSnapshot
            {
                Coins = Coins,
                Lust = Lust
            };

            for (var index = 0; index < _sections.Count; index++)
            {
                var section = _sections[index];
                snapshot.Sections.Add(new PlayerSectionSnapshot
                {
                    Key = section.Key,
                    Payload = section.WritePayload()
                });
            }

            for (var index = 0; index < _unknownBlocks.Count; index++)
            {
                snapshot.Sections.Add(new PlayerSectionSnapshot
                {
                    Key = _unknownBlocks[index].Key,
                    Payload = _unknownBlocks[index].Payload
                });
            }

            return snapshot;
        }

        /// <summary>Проверяет подключённые разделы, не меняя баланс и данные механик.</summary>
        public string FindPayloadProblem(PlayerStateSnapshot snapshot)
        {
            foreach (var block in snapshot.Sections)
            {
                var section = Find(block.Key);
                if (section == null)
                    continue;

                try
                {
                    SnapshotJson.Validate(block.Payload, section.PayloadType);
                    if (JsonUtility.FromJson(block.Payload, section.PayloadType) == null)
                        return $"Пустой снимок раздела '{block.Key}'.";
                }
                catch (Exception exception)
                {
                    return $"Раздел '{block.Key}' повреждён ({exception.Message}).";
                }
            }

            return null;
        }

        /// <summary>
        /// Восстанавливает валюты и подключённые разделы из снимка, сохраняя незнакомые блоки как есть.
        /// </summary>
        public void Restore(PlayerStateSnapshot snapshot)
        {
            if (snapshot == null)
            {
                Debug.LogWarning("Снимок состояния игрока пуст: применены стартовые данные.");
                StartNewGame();
                return;
            }

            Coins = ClampNonNegative(snapshot.Coins);
            Lust = ClampNonNegative(snapshot.Lust);

            for (var index = 0; index < _sections.Count; index++)
                RestoreSection(_sections[index], snapshot);

            KeepUnknownBlocks(snapshot);
            CurrenciesChanged?.Invoke(Coins, Lust);
        }

        /// <summary>
        /// Восстанавливает один раздел из снимка или заполняет его стартовым состоянием, если блока нет.
        /// </summary>
        private void RestoreSection(IPlayerStateSection section, PlayerStateSnapshot snapshot)
        {
            var block = FindBlock(snapshot, section.Key);

            if (block == null)
            {
                section.ReadPayload(section.StartingPayload);
                return;
            }

            section.ReadPayload(block.Payload);
        }

        /// <summary>
        /// Сохраняет блоки снимка, для которых сейчас нет подключённого раздела.
        /// </summary>
        private void KeepUnknownBlocks(PlayerStateSnapshot snapshot)
        {
            _unknownBlocks.Clear();

            if (snapshot.Sections == null)
                return;

            for (var index = 0; index < snapshot.Sections.Count; index++)
            {
                var block = snapshot.Sections[index];

                if (block == null || string.IsNullOrEmpty(block.Key) || Find(block.Key) != null)
                    continue;

                if (IsKeptUnknown(block.Key))
                    continue;

                _unknownBlocks.Add(new PlayerSectionSnapshot
                {
                    Key = block.Key,
                    Payload = block.Payload
                });
            }
        }

        /// <summary>
        /// Есть ли уже среди сохранённых незнакомых блоков блок с указанным ключом.
        /// </summary>
        private bool IsKeptUnknown(string key)
        {
            for (var index = 0; index < _unknownBlocks.Count; index++)
                if (string.Equals(_unknownBlocks[index].Key, key, StringComparison.Ordinal))
                    return true;

            return false;
        }

        /// <summary>
        /// Ищет подключённый раздел по ключу.
        /// </summary>
        private IPlayerStateSection Find(string key)
        {
            if (string.IsNullOrEmpty(key))
                return null;

            for (var index = 0; index < _sections.Count; index++)
                if (string.Equals(_sections[index].Key, key, StringComparison.Ordinal))
                    return _sections[index];

            return null;
        }

        /// <summary>
        /// Ищет блок с указанным ключом внутри снимка.
        /// </summary>
        private static PlayerSectionSnapshot FindBlock(PlayerStateSnapshot snapshot, string key)
        {
            if (snapshot.Sections == null)
                return null;

            for (var index = 0; index < snapshot.Sections.Count; index++)
            {
                var block = snapshot.Sections[index];

                if (block != null && string.Equals(block.Key, key, StringComparison.Ordinal))
                    return block;
            }

            return null;
        }

        /// <summary>
        /// Ограничивает значение снизу нулём.
        /// </summary>
        private static int ClampNonNegative(int value)
        {
            return value < 0 ? 0 : value;
        }

        /// <summary>
        /// Складывает текущий баланс с дельтой в диапазоне от нуля до максимума <see cref="int"/>.
        /// </summary>
        private static int ClampSum(int current, int delta)
        {
            var sum = (long)current + delta;

            if (sum <= 0L)
                return 0;

            return sum >= int.MaxValue ? int.MaxValue : (int)sum;
        }
    }
}
