using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarterKit.Tooltips
{
    /// <summary>
    /// Базовый каталог одного типа окна подсказки: связывает префаб окна со списком записей этого типа.
    /// Для каждого нового вида подсказки в игре создаётся свой наследник каталога без правок пакета.
    /// </summary>
    public abstract class TooltipCatalog : ScriptableObject
    {
        /// <summary>
        /// Префаб окна подсказки, который рисует записи этого каталога.
        /// </summary>
        public abstract TooltipView WindowPrefab { get; }

        /// <summary>
        /// Сколько записей лежит в каталоге.
        /// </summary>
        public abstract int EntryCount { get; }

        /// <summary>
        /// Возвращает запись каталога по индексу.
        /// </summary>
        public abstract TooltipEntry GetEntry(int index);

        /// <summary>
        /// Преобразует запись каталога в данные представления и передаёт их окну.
        /// </summary>
        public abstract void Apply(TooltipView view, TooltipEntry entry, object[] formatArgs);

        /// <summary>
        /// Передаёт окну уже готовые динамические данные представления без чтения записи из каталога.
        /// </summary>
        public abstract void ApplyData(TooltipView view, object data);

        /// <summary>
        /// Проверяет готовность каталога: наличие префаба окна.
        /// </summary>
        public virtual void Validate(List<string> problems)
        {
            if (WindowPrefab == null)
                problems.Add($"каталог '{name}': не задан префаб окна подсказки");
        }
    }

    /// <summary>
    /// Типизированный каталог подсказок: хранит префаб окна своего типа и массив записей,
    /// а при показе собирает модель представления из записи.
    /// </summary>
    /// <typeparam name="TEntry">Тип записи каталога.</typeparam>
    /// <typeparam name="TViewData">Тип готовых данных для отображения в окне.</typeparam>
    public abstract class TooltipCatalog<TEntry, TViewData> : TooltipCatalog
        where TEntry : TooltipEntry
    {
        /// <summary>
        /// Префаб окна подсказки этого типа.
        /// </summary>
        [SerializeField, Tooltip("Префаб окна подсказки, который отображает записи этого каталога.")]
        private TooltipView<TViewData> _windowPrefab;

        /// <summary>
        /// Записи подсказок этого типа.
        /// </summary>
        [SerializeField, Tooltip("Список записей подсказок данного типа.")]
        private TEntry[] _entries = Array.Empty<TEntry>();

        /// <summary>
        /// Префаб окна подсказки.
        /// </summary>
        public override TooltipView WindowPrefab => _windowPrefab;

        /// <summary>
        /// Сколько записей лежит в каталоге.
        /// </summary>
        public override int EntryCount => _entries != null ? _entries.Length : 0;

        /// <summary>
        /// Возвращает запись каталога по индексу.
        /// </summary>
        public override TooltipEntry GetEntry(int index)
        {
            return _entries[index];
        }

        /// <summary>
        /// Собирает готовые данные из записи каталога и передаёт их типизированному окну.
        /// </summary>
        public override void Apply(TooltipView view, TooltipEntry entry, object[] formatArgs)
        {
            var typedView = RequireView(view);

            if (entry is not TEntry typedEntry)
                throw new ArgumentException(
                    $"Каталог '{name}' ожидает запись типа '{typeof(TEntry).Name}', получено '{entry?.GetType().Name ?? "null"}'.",
                    nameof(entry));

            typedView.Bind(BuildViewData(typedEntry, formatArgs));
        }

        /// <summary>
        /// Передаёт типизированному окну готовые динамические данные представления.
        /// </summary>
        public override void ApplyData(TooltipView view, object data)
        {
            var typedView = RequireView(view);

            if (data is not TViewData typedData)
                throw new ArgumentException(
                    $"Каталог '{name}' ожидает данные типа '{typeof(TViewData).Name}', получено '{data?.GetType().Name ?? "null"}'.",
                    nameof(data));

            typedView.Bind(typedData);
        }

        /// <summary>
        /// Собирает готовые данные представления из записи каталога и необязательных аргументов подстановки.
        /// </summary>
        protected abstract TViewData BuildViewData(TEntry entry, object[] formatArgs);

        /// <summary>
        /// Проверяет соответствие окна типу данных каталога.
        /// </summary>
        private TooltipView<TViewData> RequireView(TooltipView view)
        {
            if (view is TooltipView<TViewData> typedView)
                return typedView;

            throw new ArgumentException(
                $"Каталог '{name}' ожидает окно типа '{typeof(TooltipView<TViewData>).Name}', получено '{view?.GetType().Name ?? "null"}'.",
                nameof(view));
        }
    }
}
