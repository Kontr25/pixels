using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Modifiers
{
    /// <summary>
    /// Единый реестр активных поставщиков модификаторов визита: хранит уникальные источники без дублей
    /// и собирает все актуальные записи модификаторов для переданного контекста визита.
    /// </summary>
    public sealed class VisitModifierRegistry
    {
        /// <summary>
        /// Зарегистрированные уникальные источники модификаторов.
        /// </summary>
        private readonly List<IVisitModifierSource> _sources = new List<IVisitModifierSource>();

        /// <summary>
        /// Промежуточный буфер для безопасного приёма записей от одного источника.
        /// </summary>
        private readonly List<ModifierEntry> _sourceBuffer = new List<ModifierEntry>();

        /// <summary>
        /// Число зарегистрированных в реестре источников модификаторов.
        /// </summary>
        public int Count => _sources.Count;

        /// <summary>
        /// Регистрирует источник модификаторов. Пустые ссылки и дубликаты игнорируются.
        /// </summary>
        public bool Register(IVisitModifierSource source)
        {
            if (source == null || _sources.Contains(source))
                return false;

            _sources.Add(source);
            return true;
        }

        /// <summary>
        /// Снимает источник модификаторов с регистрации. Пустые ссылки игнорируются.
        /// </summary>
        public bool Unregister(IVisitModifierSource source)
        {
            if (source == null)
                return false;

            return _sources.Remove(source);
        }

        /// <summary>
        /// Удаляет все зарегистрированные источники модификаторов.
        /// </summary>
        public void Clear()
        {
            _sources.Clear();
        }

        /// <summary>
        /// Опрашивает все зарегистрированные источники и добавляет их непустые записи в <paramref name="target"/>.
        /// </summary>
        public void CollectAll(in VisitModifierContext context, List<ModifierEntry> target)
        {
            if (target == null)
                throw new ArgumentNullException(nameof(target));

            for (var sourceIndex = 0; sourceIndex < _sources.Count; sourceIndex++)
            {
                var source = _sources[sourceIndex];
                _sourceBuffer.Clear();
                source.CollectModifiers(context, _sourceBuffer);

                for (var entryIndex = 0; entryIndex < _sourceBuffer.Count; entryIndex++)
                {
                    var entry = _sourceBuffer[entryIndex];

                    if (entry == null)
                    {
                        Debug.LogWarning(
                            $"VisitModifierRegistry: источник '{source.GetType().Name}' вернул пустую запись модификатора; запись пропущена.");
                        continue;
                    }

                    target.Add(entry);
                }
            }

            _sourceBuffer.Clear();
        }
    }
}
