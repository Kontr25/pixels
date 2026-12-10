using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace StarterKit.Audio
{
    /// <summary>
    /// Один источник зацикленного трека, музыки или окружения. Громкость = громкость строки × множитель 0..1;
    /// смены множителя линейные, без масштаба времени; новая смена обрывает прежнюю.
    /// </summary>
    internal sealed class MusicPlayer
    {
        /// <summary>
        /// Источник трека.
        /// </summary>
        private readonly AudioSource _source;

        /// <summary>
        /// Ключ трека на источнике. Пусто — источник свободен.
        /// </summary>
        private string _key;

        /// <summary>
        /// Громкость строки трека.
        /// </summary>
        private float _baseVolume;

        /// <summary>
        /// Множитель смены 0..1.
        /// </summary>
        private float _multiplier;

        /// <summary>
        /// Идущая смена. Пусто — смены нет.
        /// </summary>
        private Tween _fade;

        /// <summary>
        /// Трек, ждущий ухода прежнего в ноль; обрыв смены ставит его сразу. Пусто — не ждёт никто.
        /// </summary>
        private ILoopTrack _pending;

        /// <summary>
        /// Берёт источник и зацикливает его.
        /// </summary>
        public MusicPlayer(AudioSource source)
        {
            _source = source != null ? source : throw new ArgumentNullException(nameof(source));
            _source.playOnAwake = false;
            _source.loop = true;
        }

        /// <summary>
        /// Ключ трека на источнике. Пусто — источник свободен.
        /// </summary>
        public string Key => _key;

        /// <summary>
        /// Звучит ли этот клип на источнике, хоть и приглушённый. Пустой клип — нет.
        /// </summary>
        public bool Plays(AudioClip clip)
        {
            return clip != null && _source.clip == clip && _source.isPlaying;
        }

        /// <summary>
        /// Дописывает поломки источника под его ролью: нет источника или группы микшера.
        /// </summary>
        public static void CollectProblems(AudioSource source, string role, List<string> problems)
        {
            if (problems == null)
                throw new ArgumentNullException(nameof(problems));

            if (source == null)
                problems.Add($"источник «{role}» не задан");
            else if (source.outputAudioMixerGroup == null)
                problems.Add($"источник «{role}» ('{source.name}') не в группе микшера");
        }

        /// <summary>
        /// Сразу ставит трек с множителем, обрывая смену. Пустой клип — тишина под тем же ключом.
        /// </summary>
        public void Begin(ILoopTrack entry, string key, float multiplier)
        {
            if (entry == null)
                throw new ArgumentNullException(nameof(entry));

            KillFade();
            _key = key;
            _baseVolume = entry.Volume;
            _multiplier = Mathf.Clamp01(multiplier);
            _source.clip = entry.Clip;
            ApplyVolume();

            if (entry.Clip != null)
                _source.Play();
            else
                _source.Stop();
        }

        /// <summary>
        /// Плавно меняет трек: слышимый прежний уходит в ноль, затем новый нарастает с нуля; неслышимый
        /// меняется сразу. Та же мелодия, что звучит, не перезапускается, а выходит на полную громкость.
        /// </summary>
        public void Switch(ILoopTrack entry, string key, float duration)
        {
            if (entry == null)
                throw new ArgumentNullException(nameof(entry));

            if (Plays(entry.Clip))
            {
                Continue(entry, key, duration);
                return;
            }

            KillFade();

            if (_multiplier > 0f && _source.clip != null)
            {
                _key = key;
                _pending = entry;
                Fade(0f, duration, () =>
                {
                    _pending = null;
                    Begin(entry, key, 0f);
                    Fade(1f, duration, null);
                });
                return;
            }

            Begin(entry, key, 0f);
            Fade(1f, duration, null);
        }

        /// <summary>
        /// Оставляет звучащую мелодию под новым ключом и ведёт её к полной громкости.
        /// </summary>
        private void Continue(ILoopTrack entry, string key, float duration)
        {
            Adopt(entry, key);
            Fade(1f, duration, null);
        }

        /// <summary>
        /// Звучит мелодия строки — оставляет её под новым ключом с прежним множителем и отвечает «да».
        /// </summary>
        public bool TryKeep(ILoopTrack entry, string key)
        {
            if (entry == null)
                throw new ArgumentNullException(nameof(entry));

            if (!Plays(entry.Clip))
                return false;

            Adopt(entry, key);
            return true;
        }

        /// <summary>
        /// Забирает звучащую мелодию под новый ключ и громкость строки; ожидающий трек и смена сбрасываются.
        /// </summary>
        private void Adopt(ILoopTrack entry, string key)
        {
            _pending = null;
            KillFade();
            _key = key;
            _baseVolume = entry.Volume;
            ApplyVolume();
        }

        /// <summary>
        /// Уводит трек в ноль и останавливает, но ключ оставляет: ситуативная, чью мелодию играет основной
        /// источник, остаётся поставленной.
        /// </summary>
        public void FadeOutKeepingKey(string key, float duration)
        {
            KillFade();
            _key = key;
            Fade(0f, duration, StopSource);
        }

        /// <summary>
        /// Плавно ведёт множитель к цели.
        /// </summary>
        public void FadeTo(float target, float duration)
        {
            KillFade();
            Fade(target, duration, null);
        }

        /// <summary>
        /// Уводит трек в ноль и останавливает; ключ забывается сразу. Свободный источник не трогается.
        /// </summary>
        public void FadeOutAndStop(float duration)
        {
            if (_key == null)
                return;

            KillFade();
            _key = null;
            Fade(0f, duration, StopSource);
        }

        /// <summary>
        /// Мгновенно останавливает трек и забывает ключ.
        /// </summary>
        public void Stop()
        {
            KillFade();
            _key = null;
            _multiplier = 0f;
            StopSource();
        }

        /// <summary>
        /// Запускает смену множителя; нулевая длительность ставит цель сразу.
        /// </summary>
        private void Fade(float target, float duration, TweenCallback onComplete)
        {
            if (duration <= 0f)
            {
                SetMultiplier(target);
                onComplete?.Invoke();
                return;
            }

            _fade = DOTween.To(() => _multiplier, SetMultiplier, target, duration)
                .SetEase(Ease.Linear)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    _fade = null;
                    onComplete?.Invoke();
                });
        }

        /// <summary>
        /// Обрывает смену; ожидающий трек ставится сразу с нулевым множителем.
        /// </summary>
        private void KillFade()
        {
            if (_fade != null)
            {
                var fade = _fade;
                _fade = null;
                fade.Kill();
            }

            ApplyPending();
        }

        /// <summary>
        /// Ставит ожидающий трек с нулевым множителем под текущим ключом.
        /// </summary>
        private void ApplyPending()
        {
            if (_pending == null)
                return;

            var pending = _pending;
            _pending = null;
            Begin(pending, _key, 0f);
        }

        /// <summary>
        /// Ставит множитель и громкость источника.
        /// </summary>
        private void SetMultiplier(float value)
        {
            _multiplier = Mathf.Clamp01(value);
            ApplyVolume();
        }

        /// <summary>
        /// Громкость источника = громкость строки × множитель.
        /// </summary>
        private void ApplyVolume()
        {
            _source.volume = _baseVolume * _multiplier;
        }

        /// <summary>
        /// Останавливает источник и снимает клип.
        /// </summary>
        private void StopSource()
        {
            _source.Stop();
            _source.clip = null;
        }
    }
}
