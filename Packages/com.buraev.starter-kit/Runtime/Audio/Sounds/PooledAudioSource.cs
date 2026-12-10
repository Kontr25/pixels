using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Audio;

namespace StarterKit.Audio
{
    /// <summary>
    /// Элемент пула звуков: один источник, который играет клип и сам сообщает о конце по длине клипа
    /// с учётом высоты. Таймер не зависит от масштаба времени игры. Включение и выключение объекта —
    /// жизненный цикл элемента пула.
    /// </summary>
    internal sealed class PooledAudioSource
    {
        /// <summary>
        /// Источник звука.
        /// </summary>
        private readonly AudioSource _source;

        /// <summary>
        /// Таймер до конца клипа. Пусто — элемент свободен.
        /// </summary>
        private Tween _timer;

        /// <summary>
        /// Клип дозвучал: элемент освободился сам. Обрыв снаружи события не даёт.
        /// </summary>
        public event Action<PooledAudioSource> Finished;

        /// <summary>
        /// Берёт источник пула.
        /// </summary>
        public PooledAudioSource(AudioSource source)
        {
            _source = source != null ? source : throw new ArgumentNullException(nameof(source));
        }

        /// <summary>
        /// Клип, который играет. Пусто — элемент свободен.
        /// </summary>
        public AudioClip Clip => _source.clip;

        /// <summary>
        /// Играет клип с высотой и громкостью в группе микшера; по длине клипа с учётом высоты освобождается сам.
        /// Занятый элемент сначала обрывается.
        /// </summary>
        public void Play(AudioClip clip, float pitch, float volume, AudioMixerGroup group)
        {
            if (clip == null)
                throw new ArgumentNullException(nameof(clip));

            Stop();
            _source.outputAudioMixerGroup = group;
            _source.gameObject.SetActive(true);
            _source.clip = clip;
            _source.pitch = pitch;
            _source.volume = volume;
            _source.Play();
            _timer = DOVirtual.DelayedCall(clip.length / Mathf.Abs(pitch), Finish).SetUpdate(true);
        }

        /// <summary>
        /// Обрывает звук и освобождает элемент без события. Свободный элемент не трогается.
        /// </summary>
        public void Stop()
        {
            if (_timer == null)
                return;

            var timer = _timer;
            _timer = null;
            timer.Kill();
            Release();
        }

        /// <summary>
        /// Клип дозвучал: элемент освобождается и сообщает об этом.
        /// </summary>
        private void Finish()
        {
            _timer = null;
            Release();
            Finished?.Invoke(this);
        }

        /// <summary>
        /// Останавливает источник, забывает клип и выключает объект.
        /// </summary>
        private void Release()
        {
            _source.Stop();
            _source.clip = null;
            _source.gameObject.SetActive(false);
        }
    }
}
