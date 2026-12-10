using System;

namespace StarterKit.Audio
{
    /// <summary>
    /// Память заказов музыки и окружения, пришедших до подъёма проигрывателя: по последнему заказу основной
    /// музыки, ситуативной музыки и окружения. Новый заказ заменяет прежний; при подъёме заказы исполняются
    /// и забываются.
    /// </summary>
    internal static class PendingAudioOrders
    {
        /// <summary>
        /// Последний заказ основной музыки. Пусто — заказа нет.
        /// </summary>
        private static Action<MusicLayers> _main;

        /// <summary>
        /// Последний заказ ситуативной музыки. Пусто — заказа нет.
        /// </summary>
        private static Action<MusicLayers> _cover;

        /// <summary>
        /// Ключ, который ставит запомненный заказ ситуативной музыки. Пусто — заказ снимает ситуативную.
        /// </summary>
        private static string _coverKey;

        /// <summary>
        /// Последний заказ окружения. Пусто — заказа нет.
        /// </summary>
        private static Action<AmbianceLayer> _ambiance;

        /// <summary>
        /// Запоминает заказ основной музыки вместо прежнего.
        /// </summary>
        public static void RememberMain(Action<MusicLayers> order)
        {
            _main = order;
        }

        /// <summary>
        /// Запоминает заказ ситуативной музыки вместо прежнего; ключ — тот, что заказ ставит, пусто — заказ снимает.
        /// </summary>
        public static void RememberCover(Action<MusicLayers> order, string key)
        {
            _cover = order;
            _coverKey = key;
        }

        /// <summary>
        /// Забывает заказ ситуативной музыки, только если он ставит именно этот непустой ключ.
        /// </summary>
        public static void ForgetCover(string key)
        {
            if (_cover != null && !string.IsNullOrEmpty(key) && _coverKey == key)
                RememberCover(null, null);
        }

        /// <summary>
        /// Запоминает заказ окружения вместо прежнего.
        /// </summary>
        public static void RememberAmbiance(Action<AmbianceLayer> order)
        {
            _ambiance = order;
        }

        /// <summary>
        /// Исполняет запомненные заказы на поднятом проигрывателе — основная, ситуативная, окружение — и забывает их.
        /// </summary>
        public static void PlayOn(AudioPlayer player)
        {
            var main = _main;
            var cover = _cover;
            var ambiance = _ambiance;
            Clear();
            main?.Invoke(player.Music);
            cover?.Invoke(player.Music);
            ambiance?.Invoke(player.Ambiance);
        }

        /// <summary>
        /// Забывает все заказы.
        /// </summary>
        public static void Clear()
        {
            RememberMain(null);
            RememberCover(null, null);
            RememberAmbiance(null);
        }
    }
}
