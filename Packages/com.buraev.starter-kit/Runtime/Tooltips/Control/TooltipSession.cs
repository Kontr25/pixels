namespace StarterKit.Tooltips
{
    /// <summary>
    /// Чистая модель состояния активной подсказки: помнит владельца текущего запроса, видимость и номер поколения,
    /// чтобы запоздалое скрытие от старого триггера не закрывало подсказку нового.
    /// </summary>
    public sealed class TooltipSession
    {
        /// <summary>
        /// Текущий активный запрос или пусто, если подсказка не запрошена.
        /// </summary>
        public TooltipRequest ActiveRequest { get; private set; }

        /// <summary>
        /// Отображается ли сейчас окно подсказки на экране.
        /// </summary>
        public bool IsVisible { get; private set; }

        /// <summary>
        /// Счётчик поколений запросов: растёт при каждом новом показе и отмене.
        /// </summary>
        public int Version { get; private set; }

        /// <summary>
        /// Начинает новый запрос, заменяя предыдущий, и возвращает его номер поколения.
        /// </summary>
        public int Begin(TooltipRequest request)
        {
            ActiveRequest = request;
            IsVisible = false;
            Version++;
            return Version;
        }

        /// <summary>
        /// Помечает запрос видимым, если за время задержки не пришёл новый запрос или отмена.
        /// </summary>
        public bool MarkVisible(int version)
        {
            if (version != Version || ActiveRequest == null)
                return false;

            IsVisible = true;
            return true;
        }

        /// <summary>
        /// Отменяет текущий запрос, только если его открыл указанный владелец.
        /// </summary>
        public bool TryCancel(object owner)
        {
            if (ActiveRequest == null || !ReferenceEquals(ActiveRequest.Owner, owner))
                return false;

            CancelAll();
            return true;
        }

        /// <summary>
        /// Безусловно сбрасывает текущий запрос.
        /// </summary>
        public void CancelAll()
        {
            ActiveRequest = null;
            IsVisible = false;
            Version++;
        }
    }
}
