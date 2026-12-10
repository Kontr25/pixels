using StarterKit.Localization;
using UnityEditor;

namespace StarterKit.Tools
{
    /// <summary>
    /// Находит в проекте ассет локализации для выпадающего списка ключей. Ассет один на проект: нет ни одного
    /// или их несколько — список не собирается, а поле показывает, что не так. Найденный ассет запоминается
    /// и ищется заново, когда в проекте что-то изменилось.
    /// </summary>
    [InitializeOnLoad]
    public static class LocalizationAssetSource
    {
        /// <summary>
        /// Искали ли ассет после последнего изменения проекта.
        /// </summary>
        private static bool _searched;

        /// <summary>
        /// Найденный ассет или пусто.
        /// </summary>
        private static GameLocalizationAsset _asset;

        /// <summary>
        /// Почему ассета нет, или пусто, если он есть.
        /// </summary>
        private static string _problem;

        /// <summary>
        /// Подписывается на изменения проекта, после которых найденный ассет устаревает.
        /// </summary>
        static LocalizationAssetSource()
        {
            EditorApplication.projectChanged += Invalidate;
        }

        /// <summary>
        /// Возвращает ассет локализации или пусто, если его нет или их несколько.
        /// </summary>
        public static GameLocalizationAsset Asset
        {
            get
            {
                Search();
                return _asset;
            }
        }

        /// <summary>
        /// Возвращает, почему ассета нет, или пусто, если он есть.
        /// </summary>
        public static string Problem
        {
            get
            {
                Search();
                return _problem;
            }
        }

        /// <summary>
        /// Забывает найденный ассет: следующий запрос ищет его заново.
        /// </summary>
        public static void Invalidate()
        {
            _searched = false;
            _asset = null;
            _problem = null;
        }

        /// <summary>
        /// Ищет ассет, если его ещё не искали.
        /// </summary>
        private static void Search()
        {
            if (_searched)
                return;

            _searched = true;
            var guids = AssetDatabase.FindAssets("t:" + nameof(GameLocalizationAsset));

            if (guids.Length == 0)
            {
                _problem = "Ассета локализации нет в проекте. Заведите его: Create → Starter Kit → Локализация.";
                return;
            }

            if (guids.Length > 1)
            {
                _problem = "Ассетов локализации в проекте " + guids.Length + ", а должен быть один. Лишние уберите.";
                return;
            }

            _asset = AssetDatabase.LoadAssetAtPath<GameLocalizationAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));

            if (_asset == null)
                _problem = "Ассет локализации найден, но не читается.";
        }
    }
}
