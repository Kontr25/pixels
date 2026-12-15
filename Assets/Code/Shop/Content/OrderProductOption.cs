using System;
using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Вариант товара внутри заказа или гипотезы: ссылка на товар, роль, базовая награда и сцены реакции.
    /// </summary>
    [Serializable]
    public sealed class OrderProductOption
    {
        /// <summary>
        /// Самостоятельный ассет товара.
        /// </summary>
        [SerializeField, Tooltip("Ссылка на самостоятельный ассет товара.")]
        private ProductAsset _product;

        /// <summary>
        /// Необязательный идентификатор визуального варианта товара. Пусто — базовый вид.
        /// </summary>
        [SerializeField, Tooltip("Необязательный вариант товара из списка Variants у ProductAsset. Пусто — базовый вид.")]
        private string _variantId;

        /// <summary>
        /// Роль товара в данном заказе.
        /// </summary>
        [SerializeField, Tooltip("Роль товара: неверный, допустимый или приоритетный.")]
        private DeductionOptionRole _role;

        /// <summary>
        /// Базовая награда в монетах при успешном изготовлении.
        /// </summary>
        [SerializeField, Min(0), Tooltip("Базовая награда в монетах при успешном изготовлении.")]
        private int _coinsReward;

        /// <summary>
        /// Базовая награда в похоти при успешном изготовлении.
        /// </summary>
        [SerializeField, Min(0), Tooltip("Базовая награда в похоти при успешном изготовлении.")]
        private int _lustReward;

        /// <summary>
        /// Имя сцены реакции после успешного крафта. Пусто — показывается панель-заглушка реакции.
        /// </summary>
        [SerializeField, Tooltip("Имя сцены реакции после крафта. Пусто — панель-заглушка.")]
        private string _reactionScene;

        /// <summary>
        /// Имя необязательной сцены дополнительного диалога после основной реакции.
        /// </summary>
        [SerializeField, Tooltip("Необязательный дополнительный диалог после сцены реакции.")]
        private string _extraDialogScene;

        /// <summary>
        /// Создаёт пустую опцию товара для сериализации Unity.
        /// </summary>
        public OrderProductOption()
        {
        }

        /// <summary>
        /// Создаёт опцию товара с указанными параметрами.
        /// </summary>
        public OrderProductOption(
            ProductAsset product,
            DeductionOptionRole role,
            int coinsReward,
            int lustReward,
            string reactionScene = "",
            string extraDialogScene = "",
            string variantId = "")
        {
            _product = product;
            _variantId = variantId ?? string.Empty;
            _role = role;
            _coinsReward = coinsReward < 0 ? 0 : coinsReward;
            _lustReward = lustReward < 0 ? 0 : lustReward;
            _reactionScene = reactionScene ?? string.Empty;
            _extraDialogScene = extraDialogScene ?? string.Empty;
        }

        /// <summary>
        /// Самостоятельный ассет товара.
        /// </summary>
        public ProductAsset Product => _product;

        /// <summary>
        /// Необязательный идентификатор визуального варианта товара (пусто для базового вида).
        /// </summary>
        public string VariantId => _variantId ?? string.Empty;

        /// <summary>
        /// Роль товара в заказе.
        /// </summary>
        public DeductionOptionRole Role => _role;

        /// <summary>
        /// Базовая награда в монетах.
        /// </summary>
        public int CoinsReward => _coinsReward;

        /// <summary>
        /// Базовая награда в похоти.
        /// </summary>
        public int LustReward => _lustReward;

        /// <summary>
        /// Имя сцены реакции после крафта.
        /// </summary>
        public string ReactionScene => _reactionScene;

        /// <summary>
        /// Имя дополнительного диалога после сцены реакции.
        /// </summary>
        public string ExtraDialogScene => _extraDialogScene;
    }
}
