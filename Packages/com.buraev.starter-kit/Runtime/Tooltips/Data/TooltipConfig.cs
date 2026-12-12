using System;
using UnityEngine;

namespace StarterKit.Tooltips
{
    /// <summary>
    /// Общий конфиг системы подсказок: список подключённых каталогов всех типов окон,
    /// задержка перед показом и отступы позиционирования.
    /// </summary>
    [CreateAssetMenu(menuName = "StarterKit/Tooltips/Config", fileName = "TooltipConfig")]
    public sealed class TooltipConfig : ScriptableObject
    {
        /// <summary>
        /// Подключённые каталоги всех типов окон подсказок.
        /// </summary>
        [SerializeField, Tooltip("Каталоги всех типов подсказок проекта. Идентификаторы должны быть уникальны между всеми каталогами.")]
        private TooltipCatalog[] _catalogs = Array.Empty<TooltipCatalog>();

        /// <summary>
        /// Задержка перед показом подсказки в секундах. Ноль — мгновенный показ.
        /// </summary>
        [SerializeField, Min(0f), Tooltip("Задержка перед показом в секундах. 0 — показывать сразу.")]
        private float _showDelay;

        /// <summary>
        /// Отступ окна подсказки от края элемента-якоря в единицах канваса.
        /// </summary>
        [SerializeField, Min(0f), Tooltip("Отступ между элементом и окном подсказки.")]
        private float _anchorOffset = 8f;

        /// <summary>
        /// Минимальный отступ окна подсказки от краёв канваса.
        /// </summary>
        [SerializeField, Tooltip("Минимальный отступ от краёв экрана: X — по горизонтали, Y — по вертикали.")]
        private Vector2 _screenPadding = new Vector2(16f, 16f);

        /// <summary>
        /// Подключённые каталоги подсказок.
        /// </summary>
        public TooltipCatalog[] Catalogs => _catalogs;

        /// <summary>
        /// Задержка перед показом подсказки в секундах.
        /// </summary>
        public float ShowDelay => _showDelay;

        /// <summary>
        /// Отступ окна подсказки от края элемента-якоря.
        /// </summary>
        public float AnchorOffset => _anchorOffset;

        /// <summary>
        /// Минимальный отступ окна подсказки от краёв канваса.
        /// </summary>
        public Vector2 ScreenPadding => _screenPadding;
    }
}
