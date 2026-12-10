using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarterKit.UI
{
    /// <summary>
    /// Группа выбираемых кнопок: следит, что выбрана не больше одной. Слушает щелчки своих кнопок и по щелчку
    /// переносит выбор — снимает его со прежней кнопки и ставит новой, — после чего сообщает, кого выбрали.
    /// Владелец экрана может задать выбор и сам. Что выбор значит, группа не знает: она только ведёт его
    /// и сообщает о нём. Выбранной кнопки может не быть — пока владелец не выбрал первую.
    /// Кнопки задаются списком в инспекторе или, если список пуст, кодом владельца через <see cref="SetButtons"/> —
    /// когда кнопок столько, сколько записей в данных (квадратики карусели).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SelectableStateButtonGroup : MonoBehaviour
    {
        /// <summary>
        /// Сколько кнопок нужно группе из инспектора хотя бы: выбор одной из одной смысла не имеет. Кнопок от кода
        /// может быть и одна — столько, сколько записей в данных.
        /// </summary>
        private const int MinButtons = 2;

        /// <summary>
        /// Кнопки группы. Выбранной может быть только одна из них.
        /// </summary>
        [SerializeField, Tooltip("Кнопки группы: выбранной может быть только одна из них.")]
        private SelectableStateButton[] _buttons;

        /// <summary>
        /// Слушает ли группа щелчки своих кнопок.
        /// </summary>
        private bool _listens;

        /// <summary>
        /// Сообщено ли уже, что состав группы задан неверно.
        /// </summary>
        private bool _brokenSetupReported;

        /// <summary>
        /// Кнопки отдал код владельца: тогда хватает и одной.
        /// </summary>
        private bool _setByCode;

        /// <summary>
        /// Выбор перешёл на другую кнопку. Щелчок по уже выбранной кнопке ничего не меняет и не сообщается.
        /// </summary>
        public event Action<SelectableStateButton> SelectionChanged;

        /// <summary>
        /// Выбранная кнопка или пусто, если не выбрана ни одна.
        /// </summary>
        public SelectableStateButton Selected { get; private set; }

        /// <summary>
        /// Есть ли кнопка в группе. Владелец экрана этим проверяет, что его кнопки действительно в ней.
        /// </summary>
        public bool Contains(SelectableStateButton button)
        {
            if (button == null || _buttons == null)
                return false;

            for (var index = 0; index < _buttons.Length; index++)
            {
                if (_buttons[index] == button)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Переносит выбор на кнопку группы. Уже выбранная кнопка ничего не меняет и о себе не сообщает.
        /// Доступность кнопки группа не смотрит: гасит и включает кнопки владелец.
        /// </summary>
        public void Select(SelectableStateButton button)
        {
            if (button == null)
                throw new ArgumentNullException(nameof(button));

            if (!Contains(button))
                throw new ArgumentException(
                    $"Группа кнопок '{name}': кнопки '{button.name}' в группе нет — её нельзя выбрать.", nameof(button));

            if (Selected == button)
                return;

            if (Selected != null)
                Selected.SetSelected(false);

            Selected = button;
            button.SetSelected(true);
            SelectionChanged?.Invoke(button);
        }

        /// <summary>
        /// Отдаёт группе кнопки, созданные кодом: прежний выбор снимается, группа слушает новые кнопки.
        /// Нужна хотя бы одна кнопка, без пустых мест и повторов, иначе — ошибка. Для групп, чьи кнопки заданы
        /// в инспекторе, не нужна.
        /// </summary>
        public void SetButtons(IReadOnlyList<SelectableStateButton> buttons)
        {
            if (buttons == null || buttons.Count == 0)
                throw new ArgumentException($"Группа кнопок '{name}': нужна хотя бы одна кнопка.", nameof(buttons));

            var copy = new SelectableStateButton[buttons.Count];

            for (var index = 0; index < copy.Length; index++)
            {
                if (buttons[index] == null || Array.IndexOf(copy, buttons[index], 0, index) >= 0)
                    throw new ArgumentException(
                        $"Группа кнопок '{name}': кнопка {index + 1} пустая или повторяется.", nameof(buttons));

                copy[index] = buttons[index];
            }

            Listen(false);

            if (Selected != null)
                Selected.SetSelected(false);

            Selected = null;
            _buttons = copy;
            _setByCode = true;
            _brokenSetupReported = false;

            if (isActiveAndEnabled)
                Listen(true);
        }

        /// <summary>
        /// Сразу сообщает о неверном составе группы, чтобы его не пришлось искать по первому щелчку.
        /// Пустой список — кнопки придут от кода владельца, проверять пока нечего.
        /// </summary>
        private void Awake()
        {
            if (HasButtons)
                IsSetUp();
        }

        /// <summary>
        /// Есть ли у группы хоть одна кнопка.
        /// </summary>
        private bool HasButtons => _buttons != null && _buttons.Length > 0;

        /// <summary>
        /// Объект включили: группа слушает щелчки своих кнопок.
        /// </summary>
        private void OnEnable()
        {
            Listen(true);
        }

        /// <summary>
        /// Объект выключили или уничтожают: группа перестаёт слушать. Выбор остаётся как был.
        /// </summary>
        private void OnDisable()
        {
            Listen(false);
        }

        /// <summary>
        /// Начинает или перестаёт слушать щелчки кнопок. Повторный вызов с тем же значением ничего не делает.
        /// Слушать начинает только верно собранная группа, а перестаёт всегда — даже если кнопку из неё
        /// уже уничтожили: оставшиеся кнопки не должны держать обработчики группы. Пока кнопок нет, слушать нечего.
        /// </summary>
        private void Listen(bool listen)
        {
            if (_listens == listen || !HasButtons || (listen && !IsSetUp()))
                return;

            for (var index = 0; index < _buttons.Length; index++)
            {
                if (_buttons[index] == null)
                    continue;

                if (listen)
                    _buttons[index].Clicked += OnButtonClicked;
                else
                    _buttons[index].Clicked -= OnButtonClicked;
            }

            _listens = listen;
        }

        /// <summary>
        /// По кнопке группы щёлкнули: выбор переходит на неё.
        /// </summary>
        private void OnButtonClicked(SelectableStateButton button)
        {
            Select(button);
        }

        /// <summary>
        /// Верен ли состав группы: кнопок хватает, пустых мест и повторов нет.
        /// Если нет — один раз пишет ошибку с именем группы.
        /// </summary>
        private bool IsSetUp()
        {
            if (IsComposed())
                return true;

            if (_brokenSetupReported)
                return false;

            _brokenSetupReported = true;
            Debug.LogError(
                $"Группа кнопок '{name}': нужно хотя бы {MinButtons} разных кнопки без пустых мест.", this);
            return false;
        }

        /// <summary>
        /// Хватает ли кнопок и нет ли среди них пустых мест и повторов.
        /// </summary>
        private bool IsComposed()
        {
            if (_buttons == null || _buttons.Length < (_setByCode ? 1 : MinButtons))
                return false;

            for (var index = 0; index < _buttons.Length; index++)
            {
                if (_buttons[index] == null)
                    return false;

                for (var other = index + 1; other < _buttons.Length; other++)
                {
                    if (_buttons[index] == _buttons[other])
                        return false;
                }
            }

            return true;
        }
    }
}
