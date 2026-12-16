using System.Collections.Generic;
using UnityEngine;

namespace Game.Host
{
    /// <summary>
    /// Проигрыватель сцен глазами хозяина: запуск, остановка, пауза и доступ к переменным сценария.
    /// Движок новеллы скрыт за этой границей целиком: ни один его тип наружу не выходит.
    /// </summary>
    public interface IScenePlayer
    {
        /// <summary>
        /// Играет сцену и ждёт её конца. «Да» — сцена завершилась естественно, «нет» — прервана через <see cref="Stop"/>.
        /// </summary>
        Awaitable<bool> Play(string scene);

        /// <summary>
        /// Обрывает идущую сцену: её ожидание отвечает «нет». Если сцены нет, ничего не делает.
        /// </summary>
        void Stop();

        /// <summary>
        /// Немедленно прерывает идущую сцену, отключает ввод и прячет актёров с интерфейсом диалога,
        /// не сбрасывая переменные сценария. Если сцены нет, мгновенно завершается.
        /// </summary>
        Awaitable StopAndHideAsync();

        /// <summary>
        /// Придерживает сцену или отпускает её: придержанная сцена не принимает ввод, автопоказ и пропуск выключены.
        /// </summary>
        void Hold(bool hold);

        /// <summary>
        /// Убирает с экрана всё оставшееся от сцен, выключает их звук и очищает переменные сценария.
        /// </summary>
        Awaitable Reset();

        /// <summary>
        /// Читает переменную сценария по имени. Ложь означает, что такой переменной нет.
        /// </summary>
        bool TryReadVariable(string name, out SceneVariable variable);

        /// <summary>
        /// Записывает переменную сценария. Неизвестное имя создаёт переменную.
        /// </summary>
        void WriteVariable(SceneVariable variable);

        /// <summary>
        /// Снимает все локальные переменные сценария. Дальнейшие изменения переменных этот список не трогают.
        /// </summary>
        IReadOnlyList<SceneVariable> TakeVariables();

        /// <summary>
        /// Восстанавливает переменные сценария после сброса.
        /// </summary>
        void RestoreVariables(IReadOnlyList<SceneVariable> variables);
    }
}
