using System;

namespace Game.Node06.Tests
{
    /// <summary>Воспроизводит исключение при записи текста баланса.</summary>
    internal static class FailingBalanceLabel
    {
        /// <summary>Отказ при запросе перерисовки настоящей текстовой метки.</summary>
        public static void OnDirty() => throw new InvalidOperationException("Сбой текста баланса");
    }
}
