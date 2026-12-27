using Game.Ids;
using UnityEditor;

namespace Game.Tools.Inspector.Editor
{
    /// <summary>
    /// Находит единственный каталог идентификаторов проекта в базе ассетов.
    /// Если каталога нет или их несколько, списки ключей не собираются и инспектор показывает причину ошибки.
    /// </summary>
    [InitializeOnLoad]
    public static class IdCatalogSource
    {
        /// <summary>
        /// Выполнялся ли уже поиск каталога.
        /// </summary>
        private static bool _searched;

        /// <summary>
        /// Найденный каталог идентификаторов или пусто.
        /// </summary>
        private static IdCatalog _catalog;

        /// <summary>
        /// Описание проблемы поиска каталога или пусто, если каталог найден.
        /// </summary>
        private static string _problem;

        /// <summary>
        /// Подписывается на изменения состава ассетов и правки свойств каталога в инспекторе.
        /// </summary>
        static IdCatalogSource()
        {
            EditorApplication.projectChanged += Invalidate;
            Undo.postprocessModifications += OnPropertiesModified;
        }

        /// <summary>
        /// Найденный каталог идентификаторов или пусто, если его нет или их несколько.
        /// </summary>
        public static IdCatalog Catalog
        {
            get
            {
                Search();
                return _catalog;
            }
        }

        /// <summary>
        /// Описание причины, по которой каталог недоступен, или пусто.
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
        /// Сбрасывает кэш каталога и собранных выпадающих списков.
        /// </summary>
        public static void Invalidate()
        {
            _searched = false;
            _catalog = null;
            _problem = null;
            IdOptions.Invalidate();
        }

        /// <summary>
        /// Сбрасывает кэш списков ключей при изменении свойств каталога в инспекторе.
        /// </summary>
        private static UndoPropertyModification[] OnPropertiesModified(UndoPropertyModification[] modifications)
        {
            for (var index = 0; index < modifications.Length; index++)
            {
                if (modifications[index].currentValue?.target is IdCatalog)
                {
                    IdOptions.Invalidate();
                    break;
                }
            }

            return modifications;
        }

        /// <summary>
        /// Ищет единственный ассет каталога идентификаторов в проекте.
        /// </summary>
        private static void Search()
        {
            if (_searched)
                return;

            _searched = true;
            var guids = AssetDatabase.FindAssets("t:" + nameof(IdCatalog));

            if (guids.Length == 0)
            {
                _problem = "Каталога идентификаторов нет в проекте. Создайте его: Create → Game → Id Catalog.";
                return;
            }

            if (guids.Length > 1)
            {
                _problem = "Каталогов идентификаторов в проекте " + guids.Length + ", а должен быть один. Уберите лишние.";
                return;
            }

            _catalog = AssetDatabase.LoadAssetAtPath<IdCatalog>(AssetDatabase.GUIDToAssetPath(guids[0]));

            if (_catalog == null)
                _problem = "Каталог идентификаторов найден, но не читается.";
        }
    }
}
