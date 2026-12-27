using System.Collections.Generic;

namespace Game.Shop
{
    /// <summary>Сохраняет обёртку списка до замены сериализованного поля.</summary>
    internal struct ReadOnlyListCache<T>
    {
        /// <summary>Список, для которого создана текущая обёртка.</summary>
        private List<T> _source;

        /// <summary>Содержимое без доступа к командам списка.</summary>
        private IReadOnlyList<T> _view;

        /// <summary>Обновляет обёртку при смене источника, включая замену через инспектор.</summary>
        public IReadOnlyList<T> Read(List<T> source)
        {
            if (_source != source)
            {
                _source = source;
                _view = source?.AsReadOnly();
            }

            return _view ?? System.Array.Empty<T>();
        }
    }
}
