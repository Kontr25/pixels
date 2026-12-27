using Game.ShopView;

namespace Game.Entry
{
    /// <summary>
    /// Набор каталогов внешнего вида экрана рабочего дня.
    /// </summary>
    internal readonly struct ShopLookCatalogs
    {
        /// <summary>
        /// Сохраняет ссылки на все каталоги внешнего вида дня.
        /// </summary>
        public ShopLookCatalogs(
            BiomeLookCatalog biomes,
            GuestLookCatalog guests,
            ProductLookCatalog products,
            ProductVariantLookCatalog variants,
            IngredientLookCatalog ingredients,
            HorneySkinLookCatalog horneySkins,
            HorneyOutfitLookCatalog horneyOutfits)
        {
            Biomes = biomes;
            Guests = guests;
            Products = products;
            Variants = variants;
            Ingredients = ingredients;
            HorneySkins = horneySkins;
            HorneyOutfits = horneyOutfits;
        }

        /// <summary>
        /// Каталог внешнего вида биомов.
        /// </summary>
        public BiomeLookCatalog Biomes { get; }

        /// <summary>
        /// Каталог внешности и имён гостей.
        /// </summary>
        public GuestLookCatalog Guests { get; }

        /// <summary>
        /// Каталог внешности и подсказок товаров.
        /// </summary>
        public ProductLookCatalog Products { get; }

        /// <summary>
        /// Каталог внешности и подсказок визуальных вариантов товаров.
        /// </summary>
        public ProductVariantLookCatalog Variants { get; }

        /// <summary>
        /// Каталог внешности и подсказок ингредиентов.
        /// </summary>
        public IngredientLookCatalog Ingredients { get; }

        /// <summary>
        /// Каталог внешнего вида и подсказок скинов Хорни.
        /// </summary>
        public HorneySkinLookCatalog HorneySkins { get; }

        /// <summary>
        /// Каталог внешнего вида и подсказок аутфитов Хорни.
        /// </summary>
        public HorneyOutfitLookCatalog HorneyOutfits { get; }
    }
}
