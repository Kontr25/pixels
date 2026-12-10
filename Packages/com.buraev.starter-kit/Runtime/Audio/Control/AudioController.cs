using UnityEngine;

namespace StarterKit.Audio
{
    /// <summary>
    /// Единственный вход в звук: «сыграй звук по ключу», «поставь основную
    /// или ситуативную музыку», «поставь окружение», громкости. Кто и почему позвал, контроллер не знает. Пока
    /// проигрыватель не поднят, звуки и громкости молчат и не бросают: в Play Mode — одно предупреждение на первый
    /// вызов, вне Play Mode — без записей. Музыка и окружение не теряются: заказы до подъёма помнит
    /// <see cref="PendingAudioOrders"/> и исполняет при подъёме.
    /// Один поднятый проигрыватель; второй не регистрируется.
    /// </summary>
    public static class AudioController
    {
        /// <summary>
        /// Громкость, которую контроллер называет, пока проигрывателя нет.
        /// </summary>
        private const float UnknownVolume = 1f;

        /// <summary>
        /// Поднятый проигрыватель. Пусто — звук молчит.
        /// </summary>
        private static AudioPlayer _player;

        /// <summary>
        /// Написано ли уже предупреждение о вызове до подъёма.
        /// </summary>
        private static bool _warnedNoPlayer;

        /// <summary>
        /// Общая громкость 0..1. Запись обрезается в 0..1 и применяется к микшеру; в файл — <see cref="SaveVolumes"/>.
        /// Проигрывателя нет — чтение даёт единицу, запись пропадает.
        /// </summary>
        public static float MasterVolume
        {
            get => _player != null ? _player.Volumes.Master : UnknownVolume;
            set
            {
                if (TryGetPlayer(out var player))
                    player.Volumes.SetMaster(value);
            }
        }

        /// <summary>
        /// Громкость музыки 0..1. Запись обрезается в 0..1 и применяется к микшеру; в файл — <see cref="SaveVolumes"/>.
        /// </summary>
        public static float MusicVolume
        {
            get => _player != null ? _player.Volumes.Music : UnknownVolume;
            set
            {
                if (TryGetPlayer(out var player))
                    player.Volumes.SetMusic(value);
            }
        }

        /// <summary>
        /// Громкость звуков 0..1: интерфейс, окружение и звуки игры разом. Запись обрезается в 0..1 и применяется
        /// к микшеру; в файл — <see cref="SaveVolumes"/>.
        /// </summary>
        public static float SoundsVolume
        {
            get => _player != null ? _player.Volumes.Sounds : UnknownVolume;
            set
            {
                if (TryGetPlayer(out var player))
                    player.Volumes.SetSounds(value);
            }
        }

        /// <summary>
        /// Громкость голосов 0..1 — реплик Naninovel. Запись обрезается в 0..1 и применяется к микшеру;
        /// в файл — <see cref="SaveVolumes"/>.
        /// </summary>
        public static float VoiceVolume
        {
            get => _player != null ? _player.Volumes.Voice : UnknownVolume;
            set
            {
                if (TryGetPlayer(out var player))
                    player.Volumes.SetVoice(value);
            }
        }

        /// <summary>
        /// Пишет громкости в файл, если они менялись с прошлой записи. Зовёт ползунок, когда его отпустили
        /// или окно настроек закрылось. Проигрывателя нет — тишина без предупреждения: при выходе из игры
        /// окно закрывается и после проигрывателя, а изменения он уже записал.
        /// </summary>
        public static void SaveVolumes()
        {
            if (_player != null)
                _player.Volumes.SaveChanges();
        }

        /// <summary>
        /// Ставит текущие громкости в микшер ещё раз, файл не пишет. Нужно после подъёма Naninovel: движок
        /// при подъёме ставит в те же параметры свои сохранённые громкости. Проигрывателя нет — тишина.
        /// </summary>
        public static void ReapplyVolumes()
        {
            if (TryGetPlayer(out var player))
                player.Volumes.Apply();
        }

        /// <summary>
        /// Играет звук по ключу: клип не из недавних, случайные высота и громкость, источник из пула.
        /// Пустой ключ и строка без клипов — тишина; ключа нет в каталоге — ошибка один раз; повтор ключа
        /// раньше минимального интервала — пропуск.
        /// </summary>
        public static void PlaySound(string key)
        {
            if (TryGetPlayer(out var player))
                player.Sounds.Play(key);
        }

        /// <summary>
        /// Ставит основную музыку с плавной сменой. Тот же ключ уже стоит или звучит та же мелодия — она
        /// продолжается без перезапуска. Во время ситуативной новая основная ставится приглушённой и зазвучит,
        /// когда ситуативная кончится.
        /// </summary>
        public static void PlayMusic(string key)
        {
            if (_player != null)
                _player.Music.PlayMain(key);
            else
                PendingAudioOrders.RememberMain(layers => layers.PlayMain(key));
        }

        /// <summary>
        /// Останавливает основную музыку с уходом в ноль; основная забывается.
        /// </summary>
        public static void StopMusic()
        {
            if (_player != null)
                _player.Music.StopMain();
            else
                PendingAudioOrders.RememberMain(layers => layers.StopMain());
        }

        /// <summary>
        /// Ставит ситуативную музыку поверх основной: основная уходит в ноль, ситуативная нарастает.
        /// </summary>
        public static void PlayCoverMusic(string key)
        {
            if (_player != null)
                _player.Music.PlayCover(key);
            else
                PendingAudioOrders.RememberCover(layers => layers.PlayCover(key), key);
        }

        /// <summary>
        /// Снимает ситуативную музыку: она уходит в ноль, основная возвращается сама.
        /// </summary>
        public static void StopCoverMusic()
        {
            if (_player != null)
                _player.Music.StopCover();
            else
                PendingAudioOrders.RememberCover(layers => layers.StopCover(), null);
        }

        /// <summary>
        /// Снимает ситуативную музыку, только если стоит именно этот ключ. Чужой или пустой ключ — ничего.
        /// </summary>
        public static void StopCoverMusic(string key)
        {
            if (_player != null)
                _player.Music.StopCover(key);
            else
                PendingAudioOrders.ForgetCover(key);
        }

        /// <summary>
        /// Ставит окружение с плавной сменой: звучит параллельно музыке, смена музыки его не трогает. Тот же ключ
        /// уже стоит или звучит то же окружение — оно продолжается без перезапуска. Пустой ключ — окружение уходит
        /// в ноль.
        /// </summary>
        public static void PlayAmbiance(string key)
        {
            if (_player != null)
                _player.Ambiance.Play(key);
            else
                PendingAudioOrders.RememberAmbiance(layer => layer.Play(key));
        }

        /// <summary>
        /// Снимает окружение: оно уходит в ноль и останавливается.
        /// </summary>
        public static void StopAmbiance()
        {
            if (_player != null)
                _player.Ambiance.Stop();
            else
                PendingAudioOrders.RememberAmbiance(layer => layer.Stop());
        }

        /// <summary>
        /// Регистрирует проигрыватель. Уже поднят другой — ошибка с именами обоих и ложь: первый остаётся.
        /// </summary>
        internal static bool TryAttach(AudioPlayer player)
        {
            if (_player != null && _player != player)
            {
                AudioLog.Error($"второй проигрыватель '{player.name}' не поднят: уже поднят '{_player.name}'.");
                return false;
            }

            _player = player;
            _warnedNoPlayer = false;
            return true;
        }

        /// <summary>
        /// Исполняет заказы музыки и окружения, пришедшие до подъёма, и забывает их. Зовёт проигрыватель в конце
        /// подъёма, когда музыка и окружение уже готовы.
        /// </summary>
        internal static void PlayPending(AudioPlayer player)
        {
            if (_player != player || player == null)
                return;

            PendingAudioOrders.PlayOn(player);
        }

        /// <summary>
        /// Снимает регистрацию проигрывателя. Чужой проигрыватель ничего не снимает.
        /// </summary>
        internal static void Detach(AudioPlayer player)
        {
            if (_player == player)
                _player = null;
        }

        /// <summary>
        /// Сбрасывает память контроллера при входе в Play Mode: без перезагрузки домена заказы прошлого запуска
        /// иначе дожили бы до следующего.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLaunch()
        {
            _warnedNoPlayer = false;
            PendingAudioOrders.Clear();
        }

        /// <summary>
        /// Отдаёт поднятый проигрыватель. Его нет — ложь; в Play Mode первый такой вызов пишет предупреждение.
        /// </summary>
        private static bool TryGetPlayer(out AudioPlayer player)
        {
            player = _player;

            if (player != null)
                return true;

            if (Application.isPlaying && !_warnedNoPlayer)
            {
                _warnedNoPlayer = true;
                AudioLog.Warning("вызов до подъёма проигрывателя: тишина, пока проигрыватель не поднят.");
            }

            return false;
        }
    }
}
