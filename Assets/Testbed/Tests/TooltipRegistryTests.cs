using NUnit.Framework;

namespace StarterKit.Tooltips.Tests
{
    /// <summary>
    /// Проверяет сборку и валидацию <see cref="TooltipRegistry"/>: индексацию нескольких каталогов,
    /// поиск по ID и отлов ошибок настройки (пустые ссылки, пустые ID, дубликаты, отсутствие префаба).
    /// </summary>
    public sealed class TooltipRegistryTests
    {
        /// <summary>
        /// Убирает временные объекты после каждого теста.
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            TooltipTestFactory.Clear();
        }

        /// <summary>
        /// Несколько каталогов с уникальными ID индексируются в один реестр и находятся по ID.
        /// </summary>
        [Test]
        public void Registry_BuildsFromMultipleCatalogs_AndFindsEntries()
        {
            var view = TooltipTestFactory.CreateStubView();
            var first = TooltipTestFactory.CreateStandardCatalog("CatalogA", view,
                new StandardEntrySpec("item_potion", "Описание зелья", "Зелье"));
            var second = TooltipTestFactory.CreateStandardCatalog("CatalogB", view,
                new StandardEntrySpec("status_vip", "Даёт x3 награды", "ВИП"));
            var config = TooltipTestFactory.CreateConfig("Config", first, second);

            var built = TooltipRegistry.TryBuild(config, out var registry, out var error);

            Assert.IsTrue(built, error);
            Assert.AreEqual(2, registry.Count);
            Assert.IsTrue(registry.TryGet("item_potion", out var potion));
            Assert.AreSame(first, potion.Catalog);
            Assert.AreEqual("item_potion", potion.Entry.Id);
            Assert.IsTrue(registry.TryGet("status_vip", out var vip));
            Assert.AreSame(second, vip.Catalog);
            Assert.IsFalse(registry.TryGet("unknown_id", out _));
        }

        /// <summary>
        /// Дубликат ID между разными каталогами отклоняется с понятным сообщением.
        /// </summary>
        [Test]
        public void Registry_DuplicateIdAcrossCatalogs_Fails()
        {
            var view = TooltipTestFactory.CreateStubView();
            var first = TooltipTestFactory.CreateStandardCatalog("CatalogA", view,
                new StandardEntrySpec("shared_id", "Текст 1"));
            var second = TooltipTestFactory.CreateStandardCatalog("CatalogB", view,
                new StandardEntrySpec("shared_id", "Текст 2"));
            var config = TooltipTestFactory.CreateConfig("Config", first, second);

            var built = TooltipRegistry.TryBuild(config, out var registry, out var error);

            Assert.IsFalse(built);
            Assert.IsNull(registry);
            StringAssert.Contains("shared_id", error);
        }

        /// <summary>
        /// Пустой конфиг, пустой список каталогов, каталог без префаба, пустой ID и пустой текст отклоняются.
        /// </summary>
        [Test]
        public void Registry_InvalidSetup_FailsWithErrors()
        {
            Assert.IsFalse(TooltipRegistry.TryBuild(null, out _, out _));

            var emptyConfig = TooltipTestFactory.CreateConfig("Empty");
            Assert.IsFalse(TooltipRegistry.TryBuild(emptyConfig, out _, out _));

            var noPrefabCatalog = TooltipTestFactory.CreateStandardCatalog("NoPrefab", null,
                new StandardEntrySpec("tip_1", "Текст"));
            Assert.IsFalse(TooltipRegistry.TryBuild(
                TooltipTestFactory.CreateConfig("NoPrefabConfig", noPrefabCatalog), out _, out _));

            var view = TooltipTestFactory.CreateStubView();
            var emptyIdCatalog = TooltipTestFactory.CreateStandardCatalog("EmptyId", view,
                new StandardEntrySpec("", "Текст"));
            Assert.IsFalse(TooltipRegistry.TryBuild(
                TooltipTestFactory.CreateConfig("EmptyIdConfig", emptyIdCatalog), out _, out _));

            var emptyTextCatalog = TooltipTestFactory.CreateStandardCatalog("EmptyText", view,
                new StandardEntrySpec("tip_empty", ""));
            Assert.IsFalse(TooltipRegistry.TryBuild(
                TooltipTestFactory.CreateConfig("EmptyTextConfig", emptyTextCatalog), out _, out _));

            var duplicateCatalog = TooltipTestFactory.CreateStandardCatalog("DupCat", view,
                new StandardEntrySpec("tip_ok", "Текст"));
            Assert.IsFalse(TooltipRegistry.TryBuild(
                TooltipTestFactory.CreateConfig("DupCatConfig", duplicateCatalog, duplicateCatalog), out _, out _));
        }
    }
}
