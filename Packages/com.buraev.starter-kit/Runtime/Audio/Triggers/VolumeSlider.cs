using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StarterKit.Audio
{
    /// <summary>
    /// Связь ползунка с громкостью: компонент на инстансе ползунка в окне настроек. При включении ставит
    /// слайдеру текущую громкость без события — только что прочитанное не записывается заново; при изменении
    /// ставит громкость в контроллер и слышно сразу. В файл громкость пишется, когда ползунок отпустили
    /// и когда окно закрылось, — одна запись на движение, а не на каждый шаг. Компонент стоит на объекте
    /// слайдера: так до него доходит «отпустили». Меню на сборку звука не ссылается: связь живёт в префабе окна.
    /// Проигрыватель не поднят — слайдер встаёт на единицу и его движения пропадают молча.
    /// </summary>
    public sealed class VolumeSlider : MonoBehaviour, IPointerUpHandler
    {
        /// <summary>
        /// Какую громкость крутит ползунок.
        /// </summary>
        [SerializeField, Tooltip("Какую громкость крутит ползунок: общую, музыки, звуков (интерфейс, окружение и звуки игры) или голосов.")]
        private VolumeKind _kind;

        /// <summary>
        /// Слайдер UGUI на инстансе ползунка.
        /// </summary>
        [SerializeField, Tooltip("Слайдер UGUI ползунка: значение 0..1.")]
        private Slider _slider;

        /// <summary>
        /// Какую громкость крутит ползунок.
        /// </summary>
        public VolumeKind Kind => _kind;

        /// <summary>
        /// Ставит слайдеру текущую громкость без события и начинает слушать его.
        /// </summary>
        private void OnEnable()
        {
            if (_slider == null)
            {
                AudioLog.Error($"ползунок громкости '{name}': не задан слайдер.");
                return;
            }

            _slider.SetValueWithoutNotify(Read());
            _slider.onValueChanged.AddListener(OnValueChanged);
        }

        /// <summary>
        /// Перестаёт слушать слайдер и пишет громкость в файл, если она менялась: окно закрылось.
        /// </summary>
        private void OnDisable()
        {
            if (_slider != null)
                _slider.onValueChanged.RemoveListener(OnValueChanged);

            AudioController.SaveVolumes();
        }

        /// <summary>
        /// Ползунок отпустили: громкость пишется в файл, если менялась.
        /// </summary>
        public void OnPointerUp(PointerEventData eventData)
        {
            AudioController.SaveVolumes();
        }

        /// <summary>
        /// Слайдер подвинули: громкость уходит в контроллер.
        /// </summary>
        private void OnValueChanged(float value)
        {
            switch (_kind)
            {
                case VolumeKind.Music:
                    AudioController.MusicVolume = value;
                    break;
                case VolumeKind.Sounds:
                    AudioController.SoundsVolume = value;
                    break;
                case VolumeKind.Voice:
                    AudioController.VoiceVolume = value;
                    break;
                default:
                    AudioController.MasterVolume = value;
                    break;
            }
        }

        /// <summary>
        /// Текущая громкость своего вида из контроллера.
        /// </summary>
        private float Read()
        {
            switch (_kind)
            {
                case VolumeKind.Music:
                    return AudioController.MusicVolume;
                case VolumeKind.Sounds:
                    return AudioController.SoundsVolume;
                case VolumeKind.Voice:
                    return AudioController.VoiceVolume;
                default:
                    return AudioController.MasterVolume;
            }
        }
    }
}
