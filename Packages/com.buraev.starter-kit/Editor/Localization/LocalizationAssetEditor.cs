using StarterKit.Localization;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;

namespace StarterKit.Tools
{
    /// <summary>
    /// Инспектор ассета локализации: над обычными полями — кнопка «Проверить ключи в префабах и сценах».
    /// Проверка идёт после отрисовки инспектора: она открывает сцены, а посреди отрисовки этого делать нельзя.
    /// </summary>
    [CustomEditor(typeof(GameLocalizationAsset))]
    public sealed class LocalizationAssetEditor : OdinEditor
    {
        /// <summary>
        /// Рисует кнопку проверки и поля ассета.
        /// </summary>
        public override void OnInspectorGUI()
        {
            if (GUILayout.Button("Проверить ключи в префабах и сценах"))
            {
                var asset = (GameLocalizationAsset)target;
                EditorApplication.delayCall += () => LocalizationKeyAudit.Run(asset);
            }

            base.OnInspectorGUI();
        }
    }
}
