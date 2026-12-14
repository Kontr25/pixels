namespace Game.ShopView
{
    /// <summary>
    /// Активная панель действий экрана рабочего дня магазина.
    /// Порядок значений совпадает с состояниями переключателя на корне экрана.
    /// </summary>
    public enum ShopPanelMode
    {
        /// <summary>
        /// Все панели действий скрыты (например, во время сцены Naninovel).
        /// </summary>
        None = 0,

        /// <summary>
        /// Панель-заглушка утреннего инструктажа.
        /// </summary>
        MorningStub = 1,

        /// <summary>
        /// Панель свободного времени («пустой магазин») с кнопкой «Следующий».
        /// </summary>
        FreeTime = 2,

        /// <summary>
        /// Панель-заглушка диалога с гостем.
        /// </summary>
        DialogStub = 3,

        /// <summary>
        /// Панель выбора гипотезы (этап 1 дедукции).
        /// </summary>
        HypothesisSelection = 4,

        /// <summary>
        /// Панель выбора товара (этап 2 дедукции).
        /// </summary>
        ProductSelection = 5,

        /// <summary>
        /// Панель-заглушка режима крафта.
        /// </summary>
        CraftStub = 6,

        /// <summary>
        /// Панель-заглушка реакции или недовольного ухода гостя.
        /// </summary>
        ReactionStub = 7,

        /// <summary>
        /// Экран итогов рабочего дня.
        /// </summary>
        DayEnd = 8
    }
}
