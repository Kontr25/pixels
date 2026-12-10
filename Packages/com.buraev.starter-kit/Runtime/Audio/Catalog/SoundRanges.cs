using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarterKit.Audio
{
    /// <summary>
    /// Проверка общих полей строки звука — клипов и разбросов.
    /// </summary>
    internal static class SoundRanges
    {
        /// <summary>
        /// Дописывает поломки строки под её именем: пустая ячейка клипа, перевёрнутый разброс, ноль в разбросе
        /// высоты, громкость вне 0..1.
        /// </summary>
        public static void CollectProblems(string row, SoundEntry entry, List<string> problems)
        {
            if (entry == null)
                throw new ArgumentNullException(nameof(entry));

            if (problems == null)
                throw new ArgumentNullException(nameof(problems));

            CollectClipProblems(row, entry.Clips, problems);

            var pitchRange = entry.PitchRange;
            var volumeRange = entry.VolumeRange;

            if (pitchRange.x > pitchRange.y)
                problems.Add($"{row}: в разбросе высоты «от» больше «до»");
            else if (pitchRange.x <= 0f && pitchRange.y >= 0f)
                problems.Add($"{row}: ноль в разбросе высоты — такой звук не кончится");

            if (volumeRange.x > volumeRange.y)
                problems.Add($"{row}: в разбросе громкости «от» больше «до»");

            if (volumeRange.x < 0f || volumeRange.y > 1f)
                problems.Add($"{row}: разброс громкости вне 0..1");
        }

        /// <summary>
        /// Дописывает по ошибке на каждую пустую ячейку в списке клипов: такая ячейка играла бы тишину.
        /// </summary>
        private static void CollectClipProblems(string row, IReadOnlyList<AudioClip> clips, List<string> problems)
        {
            for (var index = 0; index < clips.Count; index++)
                if (clips[index] == null)
                    problems.Add($"{row}: клип {index + 1} не задан");
        }
    }
}
