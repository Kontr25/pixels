using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StarterKit.UI
{
    /// <summary>
    /// Подпись значения ползунка: пишет значение слайдера UGUI 0..1 в текст целыми процентами по формату
    /// из префаба. Стоит на объекте текста внутри варианта ползунка: так её включение идёт после компонентов
    /// самого ползунка, и при показе окна она читает уже выставленное значение. Движение ползунка слушает
    /// событием слайдера; установка без события перерисовывается при следующем включении.
    /// </summary>
    public sealed class SliderValueLabel : MonoBehaviour
    {
        /// <summary>
        /// Слайдер UGUI ползунка: значение 0..1.
        /// </summary>
        [SerializeField, Tooltip("Слайдер UGUI ползунка, чьё значение показывается.")]
        private Slider _slider;

        /// <summary>
        /// Текст на этом же объекте, куда пишется значение.
        /// </summary>
        [SerializeField, Tooltip("Текст на этом же объекте.")]
        private TMP_Text _text;

        /// <summary>
        /// Формат строки: {0} — значение в целых процентах.
        /// </summary>
        [SerializeField, Tooltip("Формат подписи: {0} — значение в целых процентах.")]
        private string _format = "{0}%";

        /// <summary>
        /// Во сколько раз значение 0..1 больше в процентах.
        /// </summary>
        private const float PercentScale = 100f;

        /// <summary>
        /// Берёт текст своего объекта, когда компонент добавляют в редакторе.
        /// </summary>
        private void Reset()
        {
            _text = GetComponent<TMP_Text>();
        }

        /// <summary>
        /// Слушает слайдер и пишет текущее значение. Не настроена — ошибка с именем объекта, ничего не пишет.
        /// </summary>
        private void OnEnable()
        {
            if (_slider == null || _text == null)
            {
                Debug.LogError($"Подпись ползунка '{name}': не заданы слайдер или текст.", this);
                return;
            }

            _slider.onValueChanged.AddListener(Draw);
            Draw(_slider.value);
        }

        /// <summary>
        /// Перестаёт слушать слайдер.
        /// </summary>
        private void OnDisable()
        {
            if (_slider != null)
                _slider.onValueChanged.RemoveListener(Draw);
        }

        /// <summary>
        /// Пишет значение в текст целыми процентами по формату.
        /// </summary>
        private void Draw(float value)
        {
            _text.text = string.Format(_format, Mathf.RoundToInt(value * PercentScale));
        }
    }
}
