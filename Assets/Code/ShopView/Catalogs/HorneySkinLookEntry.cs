using System;
using System.Collections.Generic;
using StarterKit.Localization;
using StarterKit.Tooltips;
using UnityEngine;

namespace Game.ShopView
{
    /// <summary>
    /// Запись внешнего вида и подсказки одного скина Хорни: основной спрайт для сцены магазина,
    /// опциональная миниатюра для карточки и подсказки, ключ названия и ключ описания.
    /// Идентификатор наследуется от <see cref="TooltipEntry"/> и одновременно служит ключом подсказки.
    /// </summary>
    [Serializable]
    public sealed class HorneySkinLookEntry : TooltipEntry
    {
        /// <summary>
        /// Основной спрайт Хорни в сцене рабочего дня магазина (обязателен).
        /// </summary>
        [SerializeField, Tooltip("Основной спрайт Хорни для отображения в магазине (обязателен).")]
        private Sprite _shopSprite;

        /// <summary>
        /// Опциональная миниатюра для карточки гардероба и окна подсказки (если пусто — берётся ShopSprite).
        /// </summary>
        [SerializeField, Tooltip("Опциональная иконка для карточки гардероба и подсказки (если пусто — берётся ShopSprite).")]
        private Sprite _icon;

        /// <summary>
        /// Ключ названия скина Хорни в таблице локализации.
        /// </summary>
        [SerializeField, LocalizationKey, Tooltip("Ключ названия скина Хорни в таблице локализации.")]
        private string _nameKey;

        /// <summary>
        /// Ключ описания скина Хорни в таблице локализации.
        /// </summary>
        [SerializeField, LocalizationKey, Tooltip("Ключ описания скина Хорни в таблице локализации.")]
        private string _descriptionKey;

        /// <summary>
        /// Основной спрайт Хорни в магазине.
        /// </summary>
        public Sprite ShopSprite => _shopSprite;

        /// <summary>
        /// Явно заданная миниатюра (может быть пустой).
        /// </summary>
        public Sprite Icon => _icon;

        /// <summary>
        /// Итоговая иконка для карточки и подсказки: <see cref="Icon"/> или запасной <see cref="ShopSprite"/>.
        /// </summary>
        public Sprite ResolvedIcon => _icon != null ? _icon : _shopSprite;

        /// <summary>
        /// Ключ названия скина Хорни в локализации.
        /// </summary>
        public string NameKey => _nameKey;

        /// <summary>
        /// Ключ описания скина Хорни в локализации.
        /// </summary>
        public string DescriptionKey => _descriptionKey;

        /// <summary>
        /// Проверяет заполненность идентификатора, основного спрайта, ключа названия и ключа описания скина.
        /// </summary>
        public override void Validate(List<string> problems, string context)
        {
            base.Validate(problems, context);

            if (_shopSprite == null)
                problems.Add($"{context}: не задан основной спрайт скина Хорни (ShopSprite)");

            if (string.IsNullOrWhiteSpace(_nameKey))
                problems.Add($"{context}: пустой ключ названия скина Хорни");

            if (string.IsNullOrWhiteSpace(_descriptionKey))
                problems.Add($"{context}: пустой ключ описания скина Хорни");
        }
    }
}
