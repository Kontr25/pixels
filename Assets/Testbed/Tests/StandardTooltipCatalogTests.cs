using System;
using NUnit.Framework;
using UnityEngine;

namespace StarterKit.Tooltips.Tests
{
    /// <summary>
    /// Проверяет <see cref="StandardTooltipCatalog"/>: разрешение запасного текста, подстановку аргументов
    /// и корректные флаги необязательных заголовка и иконки.
    /// </summary>
    public sealed class StandardTooltipCatalogTests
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
        /// Запись только с текстом (без заголовка и иконки) не ломается и даёт HasTitle = false, HasIcon = false.
        /// </summary>
        [Test]
        public void StandardCatalog_TextOnlyEntry_LeavesTitleAndIconHidden()
        {
            var spy = CreateSpyView();
            var catalog = CreateCatalogWithSpy(spy, new StandardEntrySpec("only_text", "Только текст"));

            catalog.Apply(spy, catalog.GetEntry(0), null);

            Assert.AreEqual("Только текст", spy.LastData.Text);
            Assert.IsFalse(spy.LastData.HasTitle);
            Assert.IsFalse(spy.LastData.HasIcon);
            UnityEngine.Object.DestroyImmediate(spy.gameObject);
        }

        /// <summary>
        /// Запись с заголовком и параметрами форматирования подставляет значения в шаблон.
        /// </summary>
        [Test]
        public void StandardCatalog_FormatArgs_SubstitutesValues()
        {
            var spy = CreateSpyView();
            var catalog = CreateCatalogWithSpy(spy,
                new StandardEntrySpec("price_tip", "Цена: {0} монет", "Товар"));

            catalog.Apply(spy, catalog.GetEntry(0), new object[] { 50 });

            Assert.AreEqual("Товар", spy.LastData.Title);
            Assert.AreEqual("Цена: 50 монет", spy.LastData.Text);
            Assert.IsTrue(spy.LastData.HasTitle);
            UnityEngine.Object.DestroyImmediate(spy.gameObject);
        }

        /// <summary>
        /// Прямая передача данных через ApplyData попадает в окно без чтения каталога.
        /// </summary>
        [Test]
        public void StandardCatalog_ApplyData_PassesDirectDataToView()
        {
            var spy = CreateSpyView();
            var catalog = CreateCatalogWithSpy(spy);
            var direct = new StandardTooltipData("Динамика", "Осталось 2 из 3", null);

            catalog.ApplyData(spy, direct);

            Assert.AreEqual("Динамика", spy.LastData.Title);
            Assert.AreEqual("Осталось 2 из 3", spy.LastData.Text);
            UnityEngine.Object.DestroyImmediate(spy.gameObject);
        }

        /// <summary>
        /// Создаёт тестовое окно-шпион, запоминающее переданные данные.
        /// </summary>
        private static SpyStandardView CreateSpyView()
        {
            var gameObject = new GameObject("SpyStandardView", typeof(RectTransform), typeof(CanvasGroup));
            return gameObject.AddComponent<SpyStandardView>();
        }

        /// <summary>
        /// Создаёт каталог, ссылающийся на окно-шпион.
        /// </summary>
        private static StandardTooltipCatalog CreateCatalogWithSpy(
            SpyStandardView spy,
            params StandardEntrySpec[] specs)
        {
            var catalog = TooltipTestFactory.CreateStandardCatalog("SpyCatalog", null, specs);
            var serialized = new UnityEditor.SerializedObject(catalog);
            serialized.FindProperty("_windowPrefab").objectReferenceValue = spy;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return catalog;
        }

        /// <summary>
        /// Тестовое окно-шпион для проверки передачи <see cref="StandardTooltipData"/>.
        /// </summary>
        private sealed class SpyStandardView : TooltipView<StandardTooltipData>
        {
            /// <summary>
            /// Последние данные, полученные в <see cref="Bind"/>.
            /// </summary>
            public StandardTooltipData LastData { get; private set; }

            /// <summary>
            /// Запоминает переданные данные.
            /// </summary>
            public override void Bind(StandardTooltipData data)
            {
                LastData = data;
            }
        }
    }
}
