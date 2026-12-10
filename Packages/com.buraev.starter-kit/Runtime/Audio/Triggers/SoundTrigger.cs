using UnityEngine;

namespace StarterKit.Audio
{
    /// <summary>
    /// Триггер звука: компонент на префабе или объекте сцены с ключом звука. Играет по <see cref="Play"/> —
    /// его выбирают в действии FireEvent состояния свитчера или в любом UnityEvent — и, если стоит галка,
    /// при включении объекта. Зовёт только контроллер и ничего не хранит; пустой ключ — тишина без записи.
    /// </summary>
    public sealed class SoundTrigger : MonoBehaviour
    {
        /// <summary>
        /// Ключ звука из каталога звуков.
        /// </summary>
        [SerializeField, Tooltip("Ключ звука из каталога звуков. Пусто — тишина.")]
        private string _key;

        /// <summary>
        /// Играть при включении объекта: для звуковых префабов эффектов и пустышек, которые включает состояние.
        /// </summary>
        [SerializeField, Tooltip("Играть при включении объекта. На кнопках — выключено: их звук зовут события.")]
        private bool _playOnEnable;

        /// <summary>
        /// Ключ звука.
        /// </summary>
        public string Key => _key;

        /// <summary>
        /// Играет ли триггер при включении объекта.
        /// </summary>
        public bool PlayOnEnable => _playOnEnable;

        /// <summary>
        /// Играет звук по ключу. Без параметров и возврата, чтобы его показывал выбор UnityEvent.
        /// Пустой ключ — ничего.
        /// </summary>
        public void Play()
        {
            AudioController.PlaySound(_key);
        }

        /// <summary>
        /// Играет при включении объекта, если стоит галка.
        /// </summary>
        private void OnEnable()
        {
            if (_playOnEnable)
                Play();
        }
    }
}
