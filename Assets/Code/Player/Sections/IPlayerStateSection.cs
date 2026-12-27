namespace Game.Player
{
    /// <summary>
    /// Раздел сохраняемых данных, подключаемый к модели игрока. Раздел объявляет механика,
    /// которой принадлежат эти данные, а подключает его точка сборки игры.
    /// </summary>
    public interface IPlayerStateSection
    {
        /// <summary>
        /// Постоянный уникальный ключ раздела в сохранении. Переименованию не подлежит.
        /// </summary>
        string Key { get; }

        /// <summary>Тип снимка для проверки полей до восстановления раздела.</summary>
        System.Type PayloadType { get; }

        /// <summary>
        /// Стартовое состояние раздела для новой игры.
        /// </summary>
        string StartingPayload { get; }

        /// <summary>
        /// Сериализует текущее содержимое раздела в плоскую строку.
        /// </summary>
        string WritePayload();

        /// <summary>
        /// Восстанавливает содержимое раздела из плоской строки.
        /// Отсутствующие поля берут значения по умолчанию, лишние игнорируются.
        /// </summary>
        void ReadPayload(string payload);
    }
}
