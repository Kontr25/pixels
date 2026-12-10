using System.Text;
using TMPro;
using UnityEngine;

namespace StarterKit.Localization
{
    /// <summary>
    /// Компонент на тексте: знает свой ключ и сам ставит перевод в текст на том же объекте.
    /// Стоит на примитиве текста, поэтому есть на каждом тексте игры: пустой ключ значит «текст не переводится» —
    /// его пишет код или он отладочный; такой компонент словарь не слушает и текст не трогает.
    /// Пока словарь не собран, на экране текст префаба; собрался или сменился язык — ставит перевод заново.
    /// Ключа нет в словаре — ошибка в консоль с ключом и путём объекта, на экране остаётся текст префаба.
    /// Слушает словарь, только пока включён.
    /// </summary>
    public sealed class LocalizedLabel : MonoBehaviour
    {
        /// <summary>
        /// Ключ текста в словаре.
        /// </summary>
        [SerializeField, LocalizationKey,
         Tooltip("Ключ текста из таблицы игры. Пусто — текст не переводится: его пишет код или он отладочный.")]
        private string _key;

        /// <summary>
        /// Текст на этом же объекте, куда ставится перевод.
        /// </summary>
        [SerializeField, Tooltip("Текст на этом же объекте.")]
        private TMP_Text _text;

        /// <summary>
        /// Возвращает ключ текста.
        /// </summary>
        public string Key => _key;

        /// <summary>
        /// Берёт текст своего объекта, когда компонент добавляют в редакторе.
        /// </summary>
        private void Reset()
        {
            _text = GetComponent<TMP_Text>();
        }

        /// <summary>
        /// Начинает слушать словарь и, если он собран, ставит перевод. Без ключа слушать нечего.
        /// </summary>
        private void OnEnable()
        {
            if (string.IsNullOrEmpty(_key))
                return;

            TextDictionary.Ready += Refresh;
            TextDictionary.LanguageChanged += Refresh;

            if (TextDictionary.IsReady)
                Refresh();
        }

        /// <summary>
        /// Перестаёт слушать словарь.
        /// </summary>
        private void OnDisable()
        {
            TextDictionary.Ready -= Refresh;
            TextDictionary.LanguageChanged -= Refresh;
        }

        /// <summary>
        /// Ставит перевод ключа в текст. Нет текста или перевода — ошибка с путём объекта, текст не трогается.
        /// </summary>
        private void Refresh()
        {
            if (_text == null)
            {
                Debug.LogError($"{TextDictionary.Prefix}у компонента на тексте '{PathOf(transform)}' не задан текст.", this);
                return;
            }

            if (TextDictionary.TryTranslate(_key, out var translation))
            {
                _text.text = translation;
                return;
            }

            Debug.LogError(
                $"{TextDictionary.Prefix}ключа '{_key}' нет в словаре — '{PathOf(transform)}' показывает текст префаба.",
                this);
        }

        /// <summary>
        /// Возвращает путь объекта от корня: имена через косую черту.
        /// </summary>
        private static string PathOf(Transform target)
        {
            var path = new StringBuilder(target.name);

            for (var parent = target.parent; parent != null; parent = parent.parent)
                path.Insert(0, '/').Insert(0, parent.name);

            return path.ToString();
        }
    }
}
