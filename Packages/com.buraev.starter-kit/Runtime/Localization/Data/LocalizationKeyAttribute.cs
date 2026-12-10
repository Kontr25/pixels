using System;

namespace StarterKit.Localization
{
    /// <summary>
    /// Помечает строковое поле ключа локализации: инспектор рисует его выпадающим списком ключей ассета
    /// локализации с предпросмотром перевода. Сама пометка ничего не делает: рисует её инструмент редактора,
    /// сборки игры про него не знают.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class LocalizationKeyAttribute : Attribute
    {
    }
}
