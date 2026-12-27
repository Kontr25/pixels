using System;
using System.Threading;
using Game.Host;
using StarterKit.Localization;
using StarterKit.UI;
using UnityEngine;

namespace Game.Entry
{
    /// <summary>Показывает локализованные ошибки и вопрос о повторе записи начала финала.</summary>
    internal sealed class ShopDayDialogs : IDisposable
    {
        /// <summary>
        /// Хозяин игры.
        /// </summary>
        private readonly GameHost _host;

        /// <summary>
        /// Опциональное окно сообщения об ошибке.
        /// </summary>
        private readonly ErrorDialog _errorDialog;

        /// <summary>
        /// Ключ локализации ошибки повреждённого сохранения.
        /// </summary>
        private readonly string _errorSaveUnreadableKey;

        /// <summary>
        /// Ключ локализации ошибки конфигурации контента.
        /// </summary>
        private readonly string _errorContentInvalidKey;

        /// <summary>
        /// Ключ локализации ошибки очистки старых файлов сохранений при начале новой игры.
        /// </summary>
        private readonly string _errorSaveClearFailedKey;

        /// <summary>
        /// Ключ локализации ошибки записи или блокировки автосохранения.
        /// </summary>
        private readonly string _errorSaveFailedKey;

        /// <summary>
        /// Ключ объяснения блокировки сохранений после сбоя изменения данных.
        /// </summary>
        private readonly string _errorSavesBlockedKey;

        /// <summary>
        /// Вопрос о повторной записи начала финального дня.
        /// </summary>
        private readonly string _retryFinalDayKey;

        /// <summary>
        /// Общее окно подтверждения, доступное при запуске из игровой сцены.
        /// </summary>
        private readonly ConfirmDialog _confirmDialog;

        /// <summary>
        /// Перевод сообщения на текущий язык с исходным текстом из точки входа игры.
        /// </summary>
        private readonly Func<string, string> _dialogText;

        /// <summary>
        /// Освобождён ли контроллер.
        /// </summary>
        private bool _disposed;

        /// <summary>Подключает сообщения хозяина после настройки перевода.</summary>
        public ShopDayDialogs(GameHost host, ErrorDialog errorDialog, string unreadable, string invalid,
            string clearFailed, string failed, ConfirmDialog confirm = null, string retry = null,
            string blocked = null, Func<string, string> translate = null)
        {
            _host = host;
            _errorDialog = errorDialog;
            _errorSaveUnreadableKey = unreadable ?? string.Empty;
            _errorContentInvalidKey = invalid ?? string.Empty;
            _errorSaveClearFailedKey = clearFailed ?? string.Empty;
            _errorSaveFailedKey = failed ?? string.Empty;
            _confirmDialog = confirm;
            _retryFinalDayKey = retry;
            _errorSavesBlockedKey = blocked;
            _dialogText = translate ?? TextDictionary.TranslateOrKey;
            _host.SaveFailedChanged += OnSaveFailedChanged;
            _host.SavesBlockedChanged += OnSavesBlockedChanged;
        }

        /// <summary>Отключает сообщения хозяина, оставляя окна владельцу.</summary>
        public void Dispose()
        {
            _disposed = true;
            _host.SaveFailedChanged -= OnSaveFailedChanged;
            _host.SavesBlockedChanged -= OnSavesBlockedChanged;
        }

        /// <summary>Сообщает о повреждении файла.</summary>
        public void ShowUnreadable() => ShowError(_errorSaveUnreadableKey);

        /// <summary>Объясняет отказ начать игру после ошибки очистки.</summary>
        public void ShowClearFailed() => ShowError(_errorSaveClearFailedKey);

        /// <summary>Сообщает о неверном контенте до начала игры.</summary>
        public void ShowContentError() => ShowError(_errorContentInvalidKey);

        /// <summary>При обрыве дня сохраняет уже показанное объяснение сбоя записи.</summary>
        public void ShowUnexpectedStop()
        {
            if (!_host.SavesBlocked && !_host.SaveFailed)
                ShowContentError();
        }

        /// <summary>Спрашивает о повторе записи, отмена закрывает только ожидаемый вопрос.</summary>
        public async Awaitable<bool> AskRetryAsync(CancellationToken token)
        {
            if (_confirmDialog == null || _host.SavesBlocked)
            {
                ShowError(_host.SavesBlocked ? _errorSavesBlockedKey ?? _errorSaveFailedKey : _errorSaveFailedKey);
                return false;
            }

            using (token.Register(_confirmDialog.Dismiss))
                return await _confirmDialog.Ask(_dialogText(_retryFinalDayKey)) && !token.IsCancellationRequested;
        }

        /// <summary>
        /// Показывает окно ошибки при переходе флага сбоя записи автосохранения в истину.
        /// </summary>
        private void OnSaveFailedChanged(bool failed)
        {
            if (failed)
                ShowError(_errorSaveFailedKey);
        }

        /// <summary>
        /// Показывает окно ошибки при блокировке сохранений после сбоя изменения данных.
        /// </summary>
        private void OnSavesBlockedChanged(bool blocked)
        {
            if (blocked)
                ShowError(_errorSavesBlockedKey ?? _errorSaveFailedKey);
        }

        /// <summary>
        /// Показывает переведённое сообщение об ошибке в <see cref="ErrorDialog"/>, если окно подключено.
        /// </summary>
        private void ShowError(string localizationKey)
        {
            if (!_disposed && _errorDialog != null)
                _errorDialog.Show(_dialogText(localizationKey));
        }
    }
}
