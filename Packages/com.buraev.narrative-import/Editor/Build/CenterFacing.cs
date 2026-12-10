using System.Globalization;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Поворот персонажа к центру экрана в команде «@char»: персонаж с позицией по горизонтали и без поворота
    /// получает «look:right», если стоит левее середины сцены, и «look:left», если правее. Ровно посередине,
    /// без числа по горизонтали или с поворотом из таблицы строка остаётся как есть. Разворачивать ли картинку,
    /// решает Naninovel по тому, куда персонаж нарисован смотреть (Baked Look Direction).
    /// </summary>
    internal static class CenterFacing
    {
        /// <summary>
        /// Середина сцены по горизонтали в процентах ширины.
        /// </summary>
        private const float Middle = 50f;

        /// <summary>
        /// Поворот вправо, дописываемый персонажу левее середины.
        /// </summary>
        private const string LookRight = "look:right";

        /// <summary>
        /// Поворот влево, дописываемый персонажу правее середины.
        /// </summary>
        private const string LookLeft = "look:left";

        /// <summary>
        /// Возвращает строку с поворотом к центру, дописанным в конец, или строку как есть, если это не «@char»,
        /// поворот уже задан, числа по горизонтали нет или персонаж ровно посередине.
        /// </summary>
        public static string Apply(string line)
        {
            if (!CommandLines.TryFindCharTarget(line, out _, out var index))
                return line;

            var hasLook = false;
            float? horizontal = null;

            while (CharParameters.TryRead(line, ref index, out _, out var name, out var value))
            {
                if (CharParameters.IsOneOf(name, CharParameters.LookNames))
                    hasLook = true;
                else if (CharParameters.IsOneOf(name, CharParameters.PositionNames))
                    horizontal = HorizontalOf(value);
            }

            if (hasLook || !horizontal.HasValue || horizontal.Value == Middle)
                return line;

            return $"{line} {(horizontal.Value < Middle ? LookRight : LookLeft)}";
        }

        /// <summary>
        /// Возвращает позицию по горизонтали — первое число списка «X,Y,Z», или пусто, если оно пропущено
        /// или это не число (например, переменная).
        /// </summary>
        private static float? HorizontalOf(string value)
        {
            var comma = value.IndexOf(',');
            var first = (comma >= 0 ? value.Substring(0, comma) : value).Trim();

            if (float.TryParse(first, NumberStyles.Float, CultureInfo.InvariantCulture, out var horizontal))
                return horizontal;

            return null;
        }
    }
}
