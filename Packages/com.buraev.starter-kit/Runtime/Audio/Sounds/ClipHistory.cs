using System.Collections.Generic;
using UnityEngine;

namespace StarterKit.Audio
{
    /// <summary>
    /// История недавних клипов одной строки звука и выбор следующего не из недавних. Живёт в рантайме
    /// проигрывателя, в ассет не пишется. Размер истории всегда меньше числа клипов, поэтому выбрать есть
    /// из чего всегда; среди разрешённых клипов выбор равновероятный.
    /// </summary>
    internal sealed class ClipHistory
    {
        /// <summary>
        /// Делитель правила «половина недавних».
        /// </summary>
        private const int HalfDivisor = 2;

        /// <summary>
        /// Номера недавно выбранных клипов, от старшего к свежему.
        /// </summary>
        private readonly List<int> _recent = new List<int>();

        /// <summary>
        /// Выбирает клип строки по её правилу антиповтора. Пусто — клипов нет.
        /// Пустая ячейка в списке клипов отдаётся как есть: такой выбор звучит тишиной.
        /// </summary>
        public AudioClip Pick(SoundEntry entry)
        {
            var clips = entry.Clips;

            if (clips.Count == 0)
                return null;

            if (clips.Count == 1)
                return clips[0];

            var historySize = HistorySize(entry.AntiRepeat, clips.Count);

            if (historySize == 0)
                return clips[Random.Range(0, clips.Count)];

            Trim(historySize);
            var index = NthAllowed(Random.Range(0, clips.Count - _recent.Count));
            _recent.Add(index);
            Trim(historySize);
            return clips[index];
        }

        /// <summary>
        /// Сколько недавних клипов не выдаётся: ни одного, один или половина списка, округлённая вниз.
        /// </summary>
        private static int HistorySize(AntiRepeatMode mode, int count)
        {
            switch (mode)
            {
                case AntiRepeatMode.LastOne:
                    return 1;
                case AntiRepeatMode.HalfOfRecent:
                    return count / HalfDivisor;
                default:
                    return 0;
            }
        }

        /// <summary>
        /// Номер n-го по порядку клипа, которого нет среди недавних.
        /// </summary>
        private int NthAllowed(int n)
        {
            var index = 0;

            while (true)
            {
                if (!_recent.Contains(index))
                {
                    if (n == 0)
                        return index;

                    n--;
                }

                index++;
            }
        }

        /// <summary>
        /// Укорачивает историю до размера, выбрасывая самые старые номера.
        /// </summary>
        private void Trim(int size)
        {
            while (_recent.Count > size)
                _recent.RemoveAt(0);
        }
    }
}
