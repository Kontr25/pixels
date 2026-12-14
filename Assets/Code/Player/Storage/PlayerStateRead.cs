using System;

namespace Game.Player
{
    /// <summary>
    /// Результат чтения одного снимка состояния игрока: статус, прочитанный снимок и причина отказа при порче.
    /// </summary>
    public readonly struct PlayerStateRead
    {
        /// <summary>
        /// Создаёт результат чтения снимка.
        /// </summary>
        private PlayerStateRead(PlayerStateReadResult result, PlayerStateSnapshot snapshot, string reason)
        {
            Result = result;
            Snapshot = snapshot;
            Reason = reason ?? string.Empty;
        }

        /// <summary>
        /// Итоговый статус чтения.
        /// </summary>
        public PlayerStateReadResult Result { get; }

        /// <summary>
        /// Прочитанный и проверенный снимок (заполнен только при <see cref="PlayerStateReadResult.Ok"/>).
        /// </summary>
        public PlayerStateSnapshot Snapshot { get; }

        /// <summary>
        /// Описание причины порчи при <see cref="PlayerStateReadResult.Unreadable"/>.
        /// </summary>
        public string Reason { get; }

        /// <summary>
        /// Создаёт результат «файл отсутствует».
        /// </summary>
        public static PlayerStateRead Missing()
        {
            return new PlayerStateRead(PlayerStateReadResult.Missing, null, string.Empty);
        }

        /// <summary>
        /// Создаёт успешный результат с проверенным снимком.
        /// </summary>
        public static PlayerStateRead Ok(PlayerStateSnapshot snapshot)
        {
            if (snapshot == null)
                throw new ArgumentNullException(nameof(snapshot));

            return new PlayerStateRead(PlayerStateReadResult.Ok, snapshot, string.Empty);
        }

        /// <summary>
        /// Создаёт результат «файл не читается» с описанием причины.
        /// </summary>
        public static PlayerStateRead Unreadable(string reason)
        {
            return new PlayerStateRead(PlayerStateReadResult.Unreadable, null, reason);
        }
    }
}
