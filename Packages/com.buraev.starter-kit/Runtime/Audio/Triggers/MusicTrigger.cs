using UnityEngine;

namespace StarterKit.Audio
{
    /// <summary>
    /// Триггер музыки: компонент на корне сцены экрана или режима с ключом трека. Включился объект — трек поставлен
    /// основным или, с галкой, ситуативным поверх основного. Выключился или уничтожен — ситуативный трек снимается
    /// (только если стоит именно его ключ), а основной звучит дальше, пока следующий экран не поставит свой:
    /// так одна и та же мелодия двух экранов подряд не обрывается и не начинается заново. Зовёт только контроллер;
    /// пустой ключ — ничего.
    /// </summary>
    public sealed class MusicTrigger : MonoBehaviour
    {
        /// <summary>
        /// Ключ трека из каталога музыки.
        /// </summary>
        [SerializeField, Tooltip("Ключ трека из каталога музыки. Пусто — ничего.")]
        private string _key;

        /// <summary>
        /// Ситуативная музыка: ставится поверх основной, после снятия основная возвращается сама.
        /// </summary>
        [SerializeField, Tooltip("Ситуативная: поверх основной, после снятия основная вернётся сама.")]
        private bool _cover;

        /// <summary>
        /// Ключ трека.
        /// </summary>
        public string Key => _key;

        /// <summary>
        /// Ситуативная ли музыка.
        /// </summary>
        public bool IsCover => _cover;

        /// <summary>
        /// Ставит трек при включении объекта.
        /// </summary>
        private void OnEnable()
        {
            if (string.IsNullOrEmpty(_key))
                return;

            if (_cover)
                AudioController.PlayCoverMusic(_key);
            else
                AudioController.PlayMusic(_key);
        }

        /// <summary>
        /// Снимает свой ситуативный трек при выключении или уничтожении объекта. Чужой трек не трогается;
        /// основной трек не снимается — его сменит следующий экран.
        /// </summary>
        private void OnDisable()
        {
            if (_cover && !string.IsNullOrEmpty(_key))
                AudioController.StopCoverMusic(_key);
        }
    }
}
