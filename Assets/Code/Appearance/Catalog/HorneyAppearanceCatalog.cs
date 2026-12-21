using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Appearance
{
    /// <summary>
    /// Корневой реестр всех скинов и аутфитов Хорни в правилах: задаёт стартовый облик новой игры,
    /// выполняет поиск скинов и аутфитов вместе с родительским скином и собирает стартовый снимок гардероба.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Appearance/Horney Appearance Catalog", fileName = "HorneyAppearanceCatalog")]
    public sealed class HorneyAppearanceCatalog : ScriptableObject
    {
        /// <summary>
        /// Обязательный ключ стартового скина Хорни в новой игре.
        /// </summary>
        [SerializeField, Tooltip("Стартовый скин Хорни: должен существовать в списке Skins, иметь режим Always, цену 0/0 и пустой RequiredSkinId.")]
        private string _startingSkinId;

        /// <summary>
        /// Опциональный ключ стартового аутфита Хорни (пусто — базовый вид стартового скина).
        /// </summary>
        [SerializeField, Tooltip("Опциональный стартовый аутфит Хорни (пусто — базовый вид стартового скина).")]
        private string _startingOutfitId;

        /// <summary>
        /// Упорядоченный список всех скинов Хорни и привязанных к ним аутфитов.
        /// </summary>
        [SerializeField, Tooltip("Упорядоченный список всех уровней внешности (скинов) Хорни.")]
        private List<HorneySkinDefinition> _skins = new List<HorneySkinDefinition>();

        /// <summary>
        /// Ключ стартового скина Хорни.
        /// </summary>
        public string StartingSkinId => _startingSkinId ?? string.Empty;

        /// <summary>
        /// Опциональный ключ стартового аутфита Хорни (пусто для базового вида).
        /// </summary>
        public string StartingOutfitId => _startingOutfitId ?? string.Empty;

        /// <summary>
        /// Упорядоченный список всех скинов Хорни (только чтение).
        /// </summary>
        public IReadOnlyList<HorneySkinDefinition> Skins => _skins;

        /// <summary>
        /// Заменяет содержимое каталога программно (используется при сборке ассетов и в автопроверках).
        /// </summary>
        public void Configure(
            string startingSkinId,
            string startingOutfitId,
            IEnumerable<HorneySkinDefinition> skins)
        {
            _startingSkinId = startingSkinId ?? string.Empty;
            _startingOutfitId = startingOutfitId ?? string.Empty;
            _skins = skins != null
                ? new List<HorneySkinDefinition>(skins)
                : new List<HorneySkinDefinition>();
        }

        /// <summary>
        /// Ищет скин Хорни по идентификатору.
        /// </summary>
        public bool TryGetSkin(string skinId, out HorneySkinDefinition skin)
        {
            skin = null;

            if (string.IsNullOrEmpty(skinId) || _skins == null)
                return false;

            for (var index = 0; index < _skins.Count; index++)
            {
                var candidate = _skins[index];

                if (candidate != null && string.Equals(candidate.Id, skinId, StringComparison.Ordinal))
                {
                    skin = candidate;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Ищет аутфит по идентификатору во всём каталоге и возвращает его вместе с родительским скином.
        /// </summary>
        public bool TryGetOutfit(
            string outfitId,
            out HorneySkinDefinition parentSkin,
            out HorneyOutfitDefinition outfit)
        {
            parentSkin = null;
            outfit = null;

            if (string.IsNullOrEmpty(outfitId) || _skins == null)
                return false;

            for (var index = 0; index < _skins.Count; index++)
            {
                var candidateSkin = _skins[index];

                if (candidateSkin != null && candidateSkin.TryGetOutfit(outfitId, out var candidateOutfit))
                {
                    parentSkin = candidateSkin;
                    outfit = candidateOutfit;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Ищет аутфит с указанным ключом, принадлежащий конкретному скину.
        /// </summary>
        public bool TryGetOutfitOnSkin(string skinId, string outfitId, out HorneyOutfitDefinition outfit)
        {
            outfit = null;
            return TryGetSkin(skinId, out var skin) && skin.TryGetOutfit(outfitId, out outfit);
        }

        /// <summary>
        /// Формирует стартовый снимок гардероба для новой игры и старых сохранений без секции гардероба.
        /// </summary>
        public WardrobeSnapshot CreateStartingSnapshot()
        {
            var snapshot = new WardrobeSnapshot
            {
                EquippedSkinId = StartingSkinId,
                EquippedOutfitId = StartingOutfitId
            };

            if (!string.IsNullOrWhiteSpace(StartingSkinId))
                snapshot.OwnedSkinIds.Add(StartingSkinId);

            if (!string.IsNullOrWhiteSpace(StartingOutfitId))
            {
                snapshot.OwnedOutfitIds.Add(StartingOutfitId);

                if (!string.IsNullOrWhiteSpace(StartingSkinId))
                {
                    snapshot.LastOutfitPerSkin.Add(new SkinLastOutfitSnapshot
                    {
                        SkinId = StartingSkinId,
                        OutfitId = StartingOutfitId
                    });
                }
            }

            return snapshot;
        }
    }
}
