using System.Collections.Generic;
using UnityEngine;

namespace Game.Host
{
    /// <summary>
    /// Проигрыватель сцен глазами хозяина: «сыграй сцену и дождись конца». Движок новеллы скрыт за этой границей
    /// целиком: ни один его тип наружу не выходит.
    /// </summary>
    public interface IScenePlayer
    {
        /// <summary>
        /// Играет сцену и ждёт её конца. «Да» — сцена кончилась, «нет» — её оборвали через <see cref="Stop"/>.
        /// Видимый выбор — тоже «сцена идёт».
        /// </summary>
        Awaitable<bool> Play(string scene);

        /// <summary>
        /// Обрывает идущую сцену: её ожидание отвечает «нет». Сцены нет — ничего.
        /// </summary>
        void Stop();

        /// <summary>
        /// Придерживает сцену или отпускает её: придержанная не слушает ни щелчков, ни клавиш, автопоказ и пропуск
        /// выключены. Придержание не снимается само, даже если сцена кончилась и началась следующая.
        /// </summary>
        void Hold(bool hold);

        /// <summary>
        /// Убирает с экрана всё, что осталось от сцен, выключает их звук и стирает переменные сценария.
        /// Зовётся, когда сцена не идёт.
        /// </summary>
        Awaitable Reset();

        /// <summary>
        /// Снимает все переменные сценария. Дальнейшие изменения переменных этот список не трогают.
        /// </summary>
        IReadOnlyList<SceneVariable> TakeVariables();

        /// <summary>
        /// Возвращает переменные сценария из сохранения.
        /// </summary>
        void RestoreVariables(IReadOnlyList<SceneVariable> variables);
    }
}
