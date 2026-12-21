namespace Game.ShopView
{
    /// <summary>
    /// Визуальное состояние кнопки действия на карточке гардероба (подписи и оформление задаются в префабе через свитчер).
    /// </summary>
    public enum WardrobeActionButtonState
    {
        /// <summary>
        /// Позиция закрыта («Закрыто»).
        /// </summary>
        Locked = 0,

        /// <summary>
        /// Позиция доступна для покупки за валюту («Купить»).
        /// </summary>
        Buy = 1,

        /// <summary>
        /// Бесплатная доступная позиция 0/0 («Получить»).
        /// </summary>
        Claim = 2,

        /// <summary>
        /// Позиция открыта и готова к надеванию («Надеть»).
        /// </summary>
        Equip = 3,

        /// <summary>
        /// Позиция уже надета («Надето»).
        /// </summary>
        Equipped = 4
    }
}
