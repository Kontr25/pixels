using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace StarterKit.Audio
{
    /// <summary>
    /// Пул источников звука: создаётся при подъёме в размере из настроек дочерними объектами проигрывателя.
    /// Группу микшера элемент получает на каждый звук — по шине строки. Взял — сыграл — элемент вернулся сам
    /// по длине клипа. Свободных нет — обрывается самый давно занятый, с предупреждением.
    /// </summary>
    internal sealed class SoundPool
    {
        /// <summary>
        /// Имя объекта элемента пула; номер дописывается.
        /// </summary>
        private const string ItemName = "Sound";

        /// <summary>
        /// Свободные элементы.
        /// </summary>
        private readonly List<PooledAudioSource> _free = new List<PooledAudioSource>();

        /// <summary>
        /// Занятые элементы в порядке занятия: первый — самый давний.
        /// </summary>
        private readonly List<PooledAudioSource> _busy = new List<PooledAudioSource>();

        /// <summary>
        /// Создаёт элементы под родителем, выключенными.
        /// </summary>
        public SoundPool(Transform parent, int size)
        {
            if (parent == null)
                throw new ArgumentNullException(nameof(parent));

            for (var index = 0; index < size; index++)
                _free.Add(CreateItem(parent, index + 1));
        }

        /// <summary>
        /// Играет клип на свободном элементе в группе микшера. Свободных нет — самый давний обрывается
        /// и отдаётся новому.
        /// </summary>
        public void Play(AudioClip clip, float pitch, float volume, AudioMixerGroup group)
        {
            var item = Take();
            _busy.Add(item);
            item.Play(clip, pitch, volume, group);
        }

        /// <summary>
        /// Обрывает все звуки и возвращает элементы в пул.
        /// </summary>
        public void StopAll()
        {
            for (var index = _busy.Count - 1; index >= 0; index--)
            {
                var item = _busy[index];
                item.Stop();
                _busy.RemoveAt(index);
                _free.Add(item);
            }
        }

        /// <summary>
        /// Берёт свободный элемент или, если их нет, обрывает самый давно занятый.
        /// </summary>
        private PooledAudioSource Take()
        {
            if (_free.Count > 0)
            {
                var last = _free.Count - 1;
                var item = _free[last];
                _free.RemoveAt(last);
                return item;
            }

            var oldest = _busy[0];
            var clipName = oldest.Clip != null ? oldest.Clip.name : string.Empty;
            _busy.RemoveAt(0);
            oldest.Stop();
            AudioLog.Warning($"пул источников исчерпан: самый давний звук '{clipName}' оборван ради нового.");
            return oldest;
        }

        /// <summary>
        /// Элемент дозвучал сам: переходит из занятых в свободные.
        /// </summary>
        private void OnFinished(PooledAudioSource item)
        {
            if (_busy.Remove(item))
                _free.Add(item);
        }

        /// <summary>
        /// Создаёт объект элемента с источником: не играет сам, выключен.
        /// </summary>
        private PooledAudioSource CreateItem(Transform parent, int number)
        {
            var gameObject = new GameObject(ItemName + " " + number);
            gameObject.transform.SetParent(parent, false);
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            gameObject.SetActive(false);

            var item = new PooledAudioSource(source);
            item.Finished += OnFinished;
            return item;
        }
    }
}
