namespace Vortex.Tools.UI.TweenerSystem.UniTaskTweener
{
    /// <summary>
    /// Переключатель отладочного лога твинера.
    /// В оригинальном фреймворке флаг приходил из SettingsSystem
    /// (<c>Settings.Data().AsyncTweenerDebugMode</c>); в автономном пакете
    /// системы настроек нет, поэтому флаг живёт здесь.
    ///
    /// В редакторе значение сохраняется в EditorPrefs и переключается
    /// через меню <c>Tools/Vortex Tools/Async Tween Logs</c>.
    /// В билде — обычный статический флаг, по умолчанию выключен;
    /// его можно поднять из кода: <c>TweenerDebug.Enabled = true;</c>
    /// </summary>
    public static class TweenerDebug
    {
#if UNITY_EDITOR
        private const string PrefsKey = "VortexTools.AsyncTweenLogs";
        private const string MenuPath = "Tools/Vortex Tools/Async Tween Logs";

        public static bool Enabled
        {
            get => UnityEditor.EditorPrefs.GetBool(PrefsKey, false);
            set => UnityEditor.EditorPrefs.SetBool(PrefsKey, value);
        }

        [UnityEditor.MenuItem(MenuPath)]
        private static void Toggle() => Enabled = !Enabled;

        [UnityEditor.MenuItem(MenuPath, true)]
        private static bool ToggleValidate()
        {
            UnityEditor.Menu.SetChecked(MenuPath, Enabled);
            return true;
        }
#else
        public static bool Enabled { get; set; }
#endif
    }
}
