#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Vortex.Tools.EditorSupport.EditorSettings
{
    /// <summary>
    /// Палитра инспектора.
    ///
    /// В полном Vortex Framework цвета лежали в ScriptableObject-ассете <c>ToolsSettings</c>
    /// и настраивались проектом. Автономному пакету ассет и система CoreAssets не нужны,
    /// поэтому здесь — те же встроенные пресеты Light/Pro, выбираемые по теме редактора.
    /// Палитру можно подменить целиком через <see cref="OverrideTheme"/>.
    /// </summary>
    public static class ToolsSettings
    {
        private static ThemeColors _light = ThemeColors.CreateLight();
        private static ThemeColors _pro = ThemeColors.CreatePro();

        /// <summary>
        /// Подменить встроенную палитру (например, из настроек своего проекта).
        /// </summary>
        public static void OverrideTheme(ThemeColors light, ThemeColors pro)
        {
            _light = light;
            _pro = pro;
        }

        public static Color GetColor(DefaultColors key) =>
            EditorGUIUtility.isProSkin ? _pro.GetColor(key) : _light.GetColor(key);

        /// <summary>
        /// Цвет для линии/текста.
        /// </summary>
        public static Color GetLineColor(DefaultColors key) => GetColor(key);

        /// <summary>
        /// Цвет для фона.
        /// </summary>
        public static Color GetBgColor(DefaultColors key) => GetColor(key);
    }
}
#endif
