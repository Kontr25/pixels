using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarterKit.Audio
{
    /// <summary>
    /// Основа каталогов звука: список строк по ключу, поиск и самопроверка. Строки — контент владельца:
    /// в рантайме каталог только читается. Пустой и повторный ключ — ошибка проверки с номером строки;
    /// проверка зовётся при чтении ассета, при правке в инспекторе и при подъёме проигрывателя.
    /// </summary>
    public abstract class AudioCatalog<TEntry> : ScriptableObject where TEntry : class
    {
        /// <summary>
        /// Строки каталога.
        /// </summary>
        [SerializeField, Tooltip("Строки каталога: по одной на ключ.")]
        private List<TEntry> _entries = new List<TEntry>();

        /// <summary>
        /// Строки каталога.
        /// </summary>
        public IReadOnlyList<TEntry> Entries => _entries;

        /// <summary>
        /// Как каталог называет себя в сообщениях об ошибках: «Каталог звуков», «Каталог музыки».
        /// </summary>
        protected abstract string Title { get; }

        /// <summary>
        /// Ключ строки.
        /// </summary>
        protected abstract string KeyOf(TEntry entry);

        /// <summary>
        /// Дописывает собственные поломки строки с её номером.
        /// </summary>
        protected abstract void CollectEntryProblems(TEntry entry, int index, List<string> problems);

        /// <summary>
        /// Ищет строку по ключу. Пустой ключ и ключ, которого нет, — ложь.
        /// </summary>
        public bool TryFind(string key, out TEntry entry)
        {
            entry = null;

            if (string.IsNullOrEmpty(key))
                return false;

            for (var index = 0; index < _entries.Count; index++)
            {
                var candidate = _entries[index];

                if (candidate != null && string.Equals(KeyOf(candidate), key, StringComparison.Ordinal))
                {
                    entry = candidate;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Складывает в список поломки каталога: незаданная строка, поломки самой строки и повтор ключа.
        /// Пустой список — каталог настроен верно.
        /// </summary>
        public void CollectProblems(List<string> problems)
        {
            if (problems == null)
                throw new ArgumentNullException(nameof(problems));

            for (var index = 0; index < _entries.Count; index++)
            {
                var entry = _entries[index];

                if (entry == null)
                {
                    problems.Add($"строка {index + 1} не задана");
                    continue;
                }

                CollectEntryProblems(entry, index, problems);

                var earlier = IndexOfEarlier(index);

                if (earlier >= 0)
                    problems.Add($"строка {index + 1}: ключ '{KeyOf(entry)}' повторяет строку {earlier + 1}");
            }
        }

        /// <summary>
        /// Проверяет каталог и пишет найденное в лог: одна ошибка на поломку, с именем ассета.
        /// Истина — поломок нет.
        /// </summary>
        public bool Validate()
        {
            var problems = new List<string>();
            CollectProblems(problems);

            for (var index = 0; index < problems.Count; index++)
                Debug.LogError($"{Title} '{name}': {problems[index]}.", this);

            return problems.Count == 0;
        }

        /// <summary>
        /// Номер более ранней строки с тем же непустым ключом или −1, если такой нет.
        /// </summary>
        private int IndexOfEarlier(int index)
        {
            var key = KeyOf(_entries[index]);

            if (string.IsNullOrWhiteSpace(key))
                return -1;

            for (var earlier = 0; earlier < index; earlier++)
            {
                var other = _entries[earlier];

                if (other != null && string.Equals(KeyOf(other), key, StringComparison.Ordinal))
                    return earlier;
            }

            return -1;
        }

        /// <summary>
        /// Проверяет каталог при чтении ассета и при каждой правке в редакторе.
        /// </summary>
        private void OnValidate()
        {
            Validate();
        }
    }
}
