using Naninovel;
using StarterKit.Localization;
using UnityEngine;
using AudioController = StarterKit.Audio.AudioController;

namespace StarterKit.Novel
{
    /// <summary>
    /// Запуск языка и звука вместе с Naninovel: один на проект, на объекте первой сцены, который живёт всё время.
    /// Сразу собирает словарь локализации, а при каждом подъёме движка новеллы возвращает в микшер громкости игрока
    /// (движок при подъёме ставит свои) и отдаёт движку язык словаря.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NovelStartup : MonoBehaviour
    {
        /// <summary>
        /// Префикс сообщений запуска.
        /// </summary>
        private const string Prefix = "[NovelStartup] ";

        /// <summary>
        /// Ассет локализации: языки и тексты игры.
        /// </summary>
        [SerializeField, Tooltip("Ассет локализации: языки и тексты игры.")]
        private GameLocalizationAsset _localization;

        /// <summary>
        /// Собран ли словарь локализации.
        /// </summary>
        private bool _localized;

        /// <summary>
        /// Переходник языка: ставит движку новеллы язык словаря. Пусто, пока движок не поднят.
        /// </summary>
        private NovelLanguage _novelLanguage;

        /// <summary>
        /// Собирает словарь до всего остального: тексты на экране встают, не дожидаясь движка.
        /// </summary>
        private void Awake()
        {
            _localized = TryStartLocalization();
        }

        /// <summary>
        /// Слушает подъём движка; если движок уже поднят — настраивает его сразу.
        /// </summary>
        private void OnEnable()
        {
            Engine.OnInitializationFinished += OnEngineReady;

            if (Engine.Initialized)
                OnEngineReady();
        }

        /// <summary>
        /// Снимает подписку на движок.
        /// </summary>
        private void OnDisable()
        {
            Engine.OnInitializationFinished -= OnEngineReady;
        }

        /// <summary>
        /// Отключает переходник языка от словаря.
        /// </summary>
        private void OnDestroy()
        {
            _novelLanguage?.Dispose();
        }

        /// <summary>
        /// Движок поднят: громкости игрока — в микшер, язык словаря — движку.
        /// </summary>
        private void OnEngineReady()
        {
            AudioController.ReapplyVolumes();
            StartNovelLanguage();
        }

        /// <summary>
        /// Подключает к движку переходник языка вместо прежнего; языки движка и словаря не сходятся — ошибка.
        /// </summary>
        private void StartNovelLanguage()
        {
            _novelLanguage?.Dispose();
            _novelLanguage = null;

            if (!_localized)
                return;

            _novelLanguage = NovelLanguage.FromEngine();

            if (!_novelLanguage.TryCheck(out var problems))
                Debug.LogError(Prefix + problems, _localization);
        }

        /// <summary>
        /// Собирает словарь локализации: язык из файла языка, иначе язык системы. Поломанный ассет — ошибка.
        /// </summary>
        private bool TryStartLocalization()
        {
            if (_localization == null)
            {
                Debug.LogError(Prefix + "Не задан ассет локализации.", this);
                return false;
            }

            if (TextDictionary.TryStart(
                    _localization, Application.persistentDataPath, Application.systemLanguage, out var problems))
                return true;

            Debug.LogError(Prefix + problems, _localization);
            return false;
        }
    }
}
