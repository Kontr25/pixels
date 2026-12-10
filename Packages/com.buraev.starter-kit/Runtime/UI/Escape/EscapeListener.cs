using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StarterKit.UI
{
    /// <summary>
    /// Единственный слушатель Escape в игре: один на проект, на объекте, который живёт всё время. Escape получает
    /// верхнее на экране окно со слоем <see cref="EscapeLayer"/>; окон нет — поднимается <see cref="Unclaimed"/>:
    /// по нему игра открывает, например, меню паузы. Когда Escape не должен работать (переход между экранами),
    /// компонент выключают: взятое окном нажатие сбрасывается без щелчка.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EscapeListener : MonoBehaviour
    {
        /// <summary>
        /// Действие ввода «отмена» (Escape).
        /// </summary>
        [SerializeField, Tooltip("Действие ввода UI/Cancel: Escape во всей игре.")]
        private InputActionReference _cancelAction;

        /// <summary>
        /// Включил ли слушатель действие сам: выключает он только то, что включил.
        /// </summary>
        private bool _enabledCancelAction;

        /// <summary>
        /// Escape нажат, а окон на экране нет.
        /// </summary>
        public event Action Unclaimed;

        /// <summary>
        /// Начинает слушать нажатие и отпускание «отмены» и включает действие, если оно выключено.
        /// </summary>
        private void OnEnable()
        {
            if (_cancelAction == null || _cancelAction.action == null)
            {
                Debug.LogError($"Слушатель Escape '{name}' не настроен: нужно действие «отмена» (UI/Cancel).", this);
                return;
            }

            var action = _cancelAction.action;
            action.performed += OnCancelPerformed;
            action.canceled += OnCancelReleased;

            if (action.enabled)
                return;

            action.Enable();
            _enabledCancelAction = true;
        }

        /// <summary>
        /// Перестаёт слушать «отмену», сбрасывает взятое окном нажатие и выключает действие, если включал сам.
        /// </summary>
        private void OnDisable()
        {
            if (_cancelAction == null || _cancelAction.action == null)
                return;

            var action = _cancelAction.action;
            action.performed -= OnCancelPerformed;
            action.canceled -= OnCancelReleased;
            EscapeLayers.Abort();

            if (!_enabledCancelAction)
                return;

            action.Disable();
            _enabledCancelAction = false;
        }

        /// <summary>
        /// Escape нажат: есть окно — нажатие ему, иначе событие игре.
        /// </summary>
        private void OnCancelPerformed(InputAction.CallbackContext context)
        {
            if (!EscapeLayers.Press())
                Unclaimed?.Invoke();
        }

        /// <summary>
        /// Escape отпущен: окно, взявшее нажатие, получает щелчок.
        /// </summary>
        private void OnCancelReleased(InputAction.CallbackContext context)
        {
            EscapeLayers.Release();
        }
    }
}
