using System;
using System.Collections.Generic;
using Game.Modifiers;
using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Правило предпочтения внешности Хорни (грин-флаг или ред-флаг) на уровне типа гостя или конкретного заказа.
    /// Должно указывать ровно одну цель: либо скин Хорни, либо аутфит Хорни.
    /// </summary>
    [Serializable]
    public sealed class GuestAppearancePreference
    {
        /// <summary>
        /// Целевой ключ скина Хорни (заполняется, если правило привязано к скину; взаимоисключающе с аутфитом).
        /// </summary>
        [SerializeField, Tooltip("Целевой скин Хорни (заполните либо это поле, либо HorneyOutfitId).")]
        private string _horneySkinId;

        /// <summary>
        /// Целевой ключ аутфита Хорни (заполняется, если правило привязано к аутфиту; взаимоисключающе со скином).
        /// </summary>
        [SerializeField, Tooltip("Целевой аутфит Хорни (заполните либо это поле, либо HorneySkinId).")]
        private string _horneyOutfitId;

        /// <summary>
        /// Вид предпочтения: грин-флаг или ред-флаг.
        /// </summary>
        [SerializeField, Tooltip("Вид реакции гостя: GreenFlag (нравится) или RedFlag (не нравится).")]
        private AppearancePreferenceKind _kind;

        /// <summary>
        /// Опциональные индивидуальные модификаторы; если список пуст, применяются модификаторы по умолчанию из <see cref="CampaignConfig"/>.
        /// </summary>
        [SerializeField, Tooltip("Индивидуальные модификаторы; если список пуст — используются дефолты из CampaignConfig.")]
        private List<ModifierEntry> _customModifiers = new List<ModifierEntry>();

        /// <summary>
        /// Создаёт пустое правило предпочтения для сериализации Unity.
        /// </summary>
        public GuestAppearancePreference()
        {
        }

        /// <summary>
        /// Создаёт настроенное правило предпочтения внешности Хорни.
        /// </summary>
        public GuestAppearancePreference(
            string horneySkinId,
            string horneyOutfitId,
            AppearancePreferenceKind kind,
            IEnumerable<ModifierEntry> customModifiers = null)
        {
            _horneySkinId = horneySkinId ?? string.Empty;
            _horneyOutfitId = horneyOutfitId ?? string.Empty;
            _kind = kind;
            _customModifiers = customModifiers != null
                ? new List<ModifierEntry>(customModifiers)
                : new List<ModifierEntry>();
        }

        /// <summary>
        /// Целевой идентификатор скина Хорни (пусто, если правило привязано к аутфиту).
        /// </summary>
        public string HorneySkinId => _horneySkinId ?? string.Empty;

        /// <summary>
        /// Целевой идентификатор аутфита Хорни (пусто, если правило привязано к скину).
        /// </summary>
        public string HorneyOutfitId => _horneyOutfitId ?? string.Empty;

        /// <summary>
        /// Вид предпочтения (грин-флаг или ред-флаг).
        /// </summary>
        public AppearancePreferenceKind Kind => _kind;

        /// <summary>Доступ к коллекции CustomModifiers без команд изменения.</summary>
        private ReadOnlyListCache<ModifierEntry> _customModifiersView;

        /// <summary>
        /// Индивидуальные модификаторы правила (пусто — применяются дефолты кампании).
        /// </summary>
        public IReadOnlyList<ModifierEntry> CustomModifiers => _customModifiersView.Read(_customModifiers);

        /// <summary>
        /// Проверяет, срабатывает ли это правило для указанных скина и аутфита Хорни.
        /// Некорректное правило с 0 или 2 заполненными целями безопасно возвращает ложь.
        /// </summary>
        public bool Matches(string horneySkinId, string horneyOutfitId)
        {
            var hasSkinTarget = !string.IsNullOrEmpty(_horneySkinId);
            var hasOutfitTarget = !string.IsNullOrEmpty(_horneyOutfitId);

            if (hasSkinTarget == hasOutfitTarget)
                return false;

            if (hasSkinTarget)
                return !string.IsNullOrEmpty(horneySkinId)
                    && string.Equals(horneySkinId, _horneySkinId, StringComparison.Ordinal);

            return !string.IsNullOrEmpty(horneyOutfitId)
                && string.Equals(horneyOutfitId, _horneyOutfitId, StringComparison.Ordinal);
        }
    }
}
