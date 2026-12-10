using System;
using System.Collections.Generic;

namespace StarterKit.Audio
{
    /// <summary>
    /// Окружение: один зацикленный трек в шине Ambiance, параллельно основной и ситуативной музыке. Смена музыки
    /// его не трогает — снимает только свой стоп. Смена плавная, как у музыки, и тоже решается по мелодии:
    /// то же окружение под другим ключом не перезапускается. Пустой ключ — окружение уходит в ноль; ключа нет
    /// в каталоге — одна ошибка на ключ, окружение не меняется.
    /// </summary>
    internal sealed class AmbianceLayer
    {
        /// <summary>
        /// Каталог окружения.
        /// </summary>
        private readonly AmbianceCatalog _catalog;

        /// <summary>
        /// Источник окружения.
        /// </summary>
        private readonly MusicPlayer _player;

        /// <summary>
        /// Длительность плавной смены, с.
        /// </summary>
        private readonly float _duration;

        /// <summary>
        /// Ключи, о которых уже написана ошибка «нет в каталоге».
        /// </summary>
        private readonly HashSet<string> _reportedMissing = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Берёт каталог, источник и длительность смены из настроек.
        /// </summary>
        public AmbianceLayer(AmbianceCatalog catalog, MusicPlayer player, float duration)
        {
            _catalog = catalog != null ? catalog : throw new ArgumentNullException(nameof(catalog));
            _player = player ?? throw new ArgumentNullException(nameof(player));
            _duration = duration;
        }

        /// <summary>
        /// Ставит окружение с плавной сменой. Тот же ключ уже стоит — ничего. Пустой ключ — окружение уходит
        /// в ноль. Ключа нет в каталоге — одна ошибка на ключ, окружение не меняется.
        /// </summary>
        public void Play(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                Stop();
                return;
            }

            if (_player.Key == key || !TryFind(key, out var entry))
                return;

            _player.Switch(entry, key, _duration);
        }

        /// <summary>
        /// Уводит окружение в ноль и останавливает; ключ забывается. Окружения нет — ничего.
        /// </summary>
        public void Stop()
        {
            _player.FadeOutAndStop(_duration);
        }

        /// <summary>
        /// Мгновенно останавливает окружение и обрывает смену.
        /// </summary>
        public void StopAll()
        {
            _player.Stop();
        }

        /// <summary>
        /// Ищет строку окружения; ключа нет — одна ошибка на ключ.
        /// </summary>
        private bool TryFind(string key, out AmbianceEntry entry)
        {
            if (_catalog.TryFind(key, out entry))
                return true;

            if (_reportedMissing.Add(key))
                AudioLog.Error($"окружения '{key}' нет в каталоге '{_catalog.name}': окружение не меняется.");

            return false;
        }
    }
}
