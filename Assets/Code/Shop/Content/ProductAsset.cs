using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Самостоятельная сущность товара в правилах магазина. Не хранит спрайтов и текстов:
    /// внешний вид и подсказка товара связываются по идентификатору в каталоге вида.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Shop/Product", fileName = "Product")]
    public sealed class ProductAsset : ScriptableObject
    {
        /// <summary>
        /// Уникальный идентификатор товара из каталога ключей.
        /// </summary>
        [SerializeField, Tooltip("Уникальный идентификатор товара из каталога ключей.")]
        private string _id;

        /// <summary>
        /// Уникальный идентификатор товара.
        /// </summary>
        public string Id => _id;

        /// <summary>
        /// Задаёт идентификатор товара программно (используется при создании ассета и в проверках).
        /// </summary>
        public void Configure(string id)
        {
            _id = id;
        }
    }
}
