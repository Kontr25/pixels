using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Носитель снимков состояния игрока: активное автосохранение, служебная точка начала финального дня
    /// и защищённые именованные контрольные точки. Про правила игры не знает — работает с непрозрачным снимком.
    /// Все операции асинхронны, чтобы не тормозить игровой кадр.
    /// </summary>
    public interface IPlayerStateStorage
    {
        /// <summary>
        /// Проверяет наличие на носителе читаемого и целостного активного автосохранения.
        /// </summary>
        Awaitable<bool> HasAutosaveAsync();

        /// <summary>
        /// Атомарно записывает активное автосохранение. Возвращает истину при успешной записи.
        /// </summary>
        Awaitable<bool> WriteAutosaveAsync(PlayerStateSnapshot snapshot);

        /// <summary>
        /// Читает и проверяет активное автосохранение без изменения файла на носителе.
        /// </summary>
        Awaitable<PlayerStateRead> ReadAutosaveAsync();

        /// <summary>
        /// Атомарно записывает служебную точку начала финального дня кампании.
        /// </summary>
        Awaitable<bool> WriteFinalDayStartAsync(PlayerStateSnapshot snapshot);

        /// <summary>
        /// Читает и проверяет служебную точку начала финального дня кампании.
        /// </summary>
        Awaitable<PlayerStateRead> ReadFinalDayStartAsync();

        /// <summary>
        /// Атомарно записывает именованную контрольную точку после проверки её идентификатора.
        /// </summary>
        Awaitable<bool> WriteCheckpointAsync(string checkpointId, PlayerStateSnapshot snapshot);

        /// <summary>
        /// Читает и проверяет именованную контрольную точку без изменения файла на носителе.
        /// </summary>
        Awaitable<PlayerStateRead> ReadCheckpointAsync(string checkpointId);

        /// <summary>
        /// Удаляет именованную контрольную точку. Отсутствие файла ошибкой не считается.
        /// </summary>
        Awaitable<bool> DeleteCheckpointAsync(string checkpointId);

        /// <summary>
        /// Удаляет активное автосохранение, служебную точку финала и все контрольные точки.
        /// </summary>
        Awaitable<bool> ClearAllAsync();
    }
}
