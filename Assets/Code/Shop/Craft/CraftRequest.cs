using System;

namespace Game.Shop
{
    /// <summary>
    /// Входные данные для запуска режима изготовления товара.
    /// </summary>
    public readonly struct CraftRequest
    {
        /// <summary>
        /// Создаёт запрос на изготовление указанного товара.
        /// </summary>
        public CraftRequest(string productId)
        {
            if (string.IsNullOrWhiteSpace(productId))
                throw new ArgumentException("Идентификатор товара для крафта не может быть пустым.", nameof(productId));

            ProductId = productId;
        }

        /// <summary>
        /// Идентификатор изготавливаемого товара.
        /// </summary>
        public string ProductId { get; }
    }
}
