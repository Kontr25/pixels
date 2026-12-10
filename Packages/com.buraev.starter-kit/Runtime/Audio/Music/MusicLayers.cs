using System;
using System.Collections.Generic;

namespace StarterKit.Audio
{
    /// <summary>
    /// Музыка в два слоя: основная — тема экрана, ситуативная — тема поверх неё. Поставили ситуативную —
    /// основная уходит в ноль; сняли — основная возвращается сама. Одновременно одна основная и одна
    /// ситуативная. Смена решается по мелодии, а не по ключу: просят мелодию, которая уже звучит, — пусть
    /// под другим ключом, — она не прерывается и не начинается заново. Ключа нет в каталоге — одна ошибка
    /// на ключ; пустой ключ — тишина без записи.
    /// </summary>
    internal sealed class MusicLayers
    {
        /// <summary>
        /// Каталог музыки.
        /// </summary>
        private readonly MusicCatalog _catalog;

        /// <summary>
        /// Источник основной музыки.
        /// </summary>
        private readonly MusicPlayer _main;

        /// <summary>
        /// Источник ситуативной музыки.
        /// </summary>
        private readonly MusicPlayer _cover;

        /// <summary>
        /// Длительность плавной смены, с.
        /// </summary>
        private readonly float _duration;

        /// <summary>
        /// Ключи, о которых уже написана ошибка «нет в каталоге».
        /// </summary>
        private readonly HashSet<string> _reportedMissing = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Играет ли поставленная ситуативная музыка на источнике основной: её мелодия совпала с основной,
        /// и основная просто осталась звучать.
        /// </summary>
        private bool _coverOnMain;

        /// <summary>
        /// Берёт каталог, два источника и длительность смены из настроек.
        /// </summary>
        public MusicLayers(MusicCatalog catalog, MusicPlayer main, MusicPlayer cover, float duration)
        {
            _catalog = catalog != null ? catalog : throw new ArgumentNullException(nameof(catalog));
            _main = main ?? throw new ArgumentNullException(nameof(main));
            _cover = cover ?? throw new ArgumentNullException(nameof(cover));
            _duration = duration;
        }

        /// <summary>
        /// Ставит основную музыку. Тот же ключ уже стоит — ничего. Идёт ситуативная поверх — новая основная
        /// ставится приглушённой и не слышна, пока ситуативная не кончится (та же мелодия при этом
        /// не перезапускается). Иначе — плавная смена; та же мелодия, что уже звучит, просто продолжается.
        /// </summary>
        public void PlayMain(string key)
        {
            if (!TryFind(key, out var entry) || _main.Key == key)
                return;

            if (_cover.Key != null && !_coverOnMain)
            {
                if (!_main.TryKeep(entry, key))
                    _main.Begin(entry, key, 0f);

                return;
            }

            _coverOnMain = false;
            _main.Switch(entry, key, _duration);
        }

        /// <summary>
        /// Останавливает основную музыку с уходом в ноль; основная забывается. Во время ситуативной —
        /// после её снятия возвращаться нечему.
        /// </summary>
        public void StopMain()
        {
            _coverOnMain = false;
            _main.FadeOutAndStop(_duration);
        }

        /// <summary>
        /// Ставит ситуативную музыку поверх основной: основная уходит в ноль, ситуативная нарастает.
        /// Тот же ключ уже стоит — ничего. Другая ситуативная играла — сменяется так же, как основная.
        /// Мелодия ситуативной совпала с основной — основная не глушится и звучит дальше, а прежняя ситуативная
        /// уходит; ключ ситуативной при этом поставлен, и её снятие работает как обычно.
        /// </summary>
        public void PlayCover(string key)
        {
            if (!TryFind(key, out var entry) || _cover.Key == key)
                return;

            if (_main.Key != null && _main.Plays(entry.Clip))
            {
                _coverOnMain = true;
                _cover.FadeOutKeepingKey(key, _duration);
                _main.FadeTo(1f, _duration);
                return;
            }

            _coverOnMain = false;

            if (_main.Key != null)
                _main.FadeTo(0f, _duration);

            _cover.Switch(entry, key, _duration);
        }

        /// <summary>
        /// Снимает ситуативную музыку: она уходит в ноль и останавливается, основная нарастает.
        /// Ситуативной не было — ничего. Основной нет — тишина.
        /// </summary>
        public void StopCover()
        {
            if (_cover.Key == null)
                return;

            _coverOnMain = false;
            _cover.FadeOutAndStop(_duration);

            if (_main.Key != null)
                _main.FadeTo(1f, _duration);
        }

        /// <summary>
        /// Снимает ситуативную музыку, только если стоит именно этот ключ. Чужой или пустой ключ — ничего.
        /// </summary>
        public void StopCover(string key)
        {
            if (IsCurrent(_cover, key))
                StopCover();
        }

        /// <summary>
        /// Мгновенно останавливает обе музыки и обрывает смены.
        /// </summary>
        public void StopAll()
        {
            _coverOnMain = false;
            _main.Stop();
            _cover.Stop();
        }

        /// <summary>
        /// Стоит ли у источника именно этот непустой ключ.
        /// </summary>
        private static bool IsCurrent(MusicPlayer player, string key)
        {
            return !string.IsNullOrEmpty(key) && string.Equals(player.Key, key, StringComparison.Ordinal);
        }

        /// <summary>
        /// Ищет строку трека. Пустой ключ — ложь без записи; ключа нет — одна ошибка на ключ.
        /// </summary>
        private bool TryFind(string key, out MusicEntry entry)
        {
            entry = null;

            if (string.IsNullOrEmpty(key))
                return false;

            if (_catalog.TryFind(key, out entry))
                return true;

            if (_reportedMissing.Add(key))
                AudioLog.Error($"трека '{key}' нет в каталоге '{_catalog.name}': музыка не меняется.");

            return false;
        }
    }
}
