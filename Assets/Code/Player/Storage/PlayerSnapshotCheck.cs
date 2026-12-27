using System;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Проверка прочитанного снимка состояния игрока до любых изменений в памяти:
    /// в снимке есть хотя бы одна секция, и каждая секция имеет ключ и валидное плоское JSON-содержимое.
    /// Повреждённая секция делает нечитаемым весь снимок; отсутствующая секция допустима и берёт стартовое состояние.
    /// </summary>
    public static class PlayerSnapshotCheck
    {
        /// <summary>
        /// Разбирает JSON-текст в снимок игрока и проверяет целостность всех его секций.
        /// </summary>
        public static PlayerStateRead ParseAndCheck(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return PlayerStateRead.Unreadable("файл пуст");

            PlayerStateSnapshot snapshot;

            try
            {
                SnapshotJson.Validate(json, typeof(PlayerStateSnapshot));
                snapshot = JsonUtility.FromJson<PlayerStateSnapshot>(json);
            }
            catch (Exception exception)
            {
                return PlayerStateRead.Unreadable($"JSON не разбирается ({exception.Message})");
            }

            var problem = FindProblem(snapshot);
            return problem == null
                ? PlayerStateRead.Ok(snapshot)
                : PlayerStateRead.Unreadable(problem);
        }

        /// <summary>
        /// Возвращает описание первой найденной порчи снимка или пустую ссылку, если снимок цел.
        /// </summary>
        public static string FindProblem(PlayerStateSnapshot snapshot)
        {
            if (snapshot == null || snapshot.Sections == null || snapshot.Sections.Count == 0)
                return "в записи нет ни одной секции";

            var keys = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            for (var index = 0; index < snapshot.Sections.Count; index++)
            {
                var problem = FindProblem(snapshot.Sections[index], index);

                if (problem != null)
                    return problem;

                if (!keys.Add(snapshot.Sections[index].Key))
                    return $"повтор раздела '{snapshot.Sections[index].Key}'";
            }

            return null;
        }

        /// <summary>
        /// Возвращает описание порчи одной секции или пустую ссылку, если секция цела.
        /// </summary>
        private static string FindProblem(PlayerSectionSnapshot block, int index)
        {
            if (block == null)
                return $"секция {index} пуста";

            if (string.IsNullOrWhiteSpace(block.Key))
                return $"у секции {index} пустой ключ";

            if (string.IsNullOrEmpty(block.Payload))
                return $"секция '{block.Key}' пуста";

            try
            {
                SnapshotJson.Validate(block.Payload, null);
            }
            catch (Exception exception)
            {
                return $"секция '{block.Key}' не разбирается ({exception.Message})";
            }

            return null;
        }
    }
}
