using System.Text;
using StarterKit.UI;
using UnityEngine;
using UnityEngine.UI;
using Vortex.Tools.UI.Attributes;
using Vortex.Tools.UI.StateSwitcher;

namespace StarterKit.Tooltips
{
    /// <summary>
    /// Базовое окно подсказки: отвечает только за видимость через <see cref="UIStateSwitcher"/>
    /// и полную некликабельность всех элементов окна. Ничего не знает о каталогах, словаре и правилах.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class TooltipView : MonoBehaviour
    {
        /// <summary>
        /// Переключатель видимости окна подсказки.
        /// </summary>
        [StateSwitcher(typeof(VisibilityState))]
        [SerializeField, Tooltip("Переключатель видимости окна подсказки (Hidden / Visible).")]
        private UIStateSwitcher _visibilitySwitcher;

        /// <summary>
        /// Группа канваса корня окна для жёсткого отключения перехвата кликов и наведения.
        /// </summary>
        private CanvasGroup _canvasGroup;

        /// <summary>
        /// Прямоугольник окна подсказки.
        /// </summary>
        public RectTransform RectTransform => (RectTransform)transform;

        /// <summary>
        /// Гарантирует полную некликабельность окна и предупреждает, если у дочерних элементов остался Raycast Target.
        /// </summary>
        public void InitializeNonInteractive()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;

            var graphics = GetComponentsInChildren<Graphic>(true);

            for (var index = 0; index < graphics.Length; index++)
            {
                if (!graphics[index].raycastTarget)
                    continue;

                Debug.LogWarning(
                    $"[Tooltips] У элемента '{PathOf(graphics[index].transform)}' включён Raycast Target — отключаю принудительно.",
                    graphics[index]);
                graphics[index].raycastTarget = false;
            }
        }

        /// <summary>
        /// Показывает окно подсказки.
        /// </summary>
        public void Show()
        {
            _visibilitySwitcher.Set(VisibilityState.Visible);
        }

        /// <summary>
        /// Прячет окно подсказки.
        /// </summary>
        public void Hide()
        {
            _visibilitySwitcher.Set(VisibilityState.Hidden);
        }

        /// <summary>
        /// Собирает путь объекта в иерархии для понятного предупреждения.
        /// </summary>
        private static string PathOf(Transform target)
        {
            var path = new StringBuilder(target.name);

            for (var parent = target.parent; parent != null; parent = parent.parent)
                path.Insert(0, '/').Insert(0, parent.name);

            return path.ToString();
        }
    }

    /// <summary>
    /// Типизированное окно подсказки: принимает готовые данные своего типа и выводит их на экран.
    /// </summary>
    /// <typeparam name="TViewData">Тип готовых данных представления.</typeparam>
    public abstract class TooltipView<TViewData> : TooltipView
    {
        /// <summary>
        /// Заполняет элементы окна готовыми данными представления.
        /// </summary>
        public abstract void Bind(TViewData data);
    }
}
