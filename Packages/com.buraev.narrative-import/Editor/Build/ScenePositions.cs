using System;
using System.Collections.Generic;
using Naninovel;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Позиция персонажа без хвоста из прошлой сцены. В команде «@char» с «pos:» пропущенные горизонталь и высота
    /// дописываются: значением из последней «pos:» этого персонажа выше в той же сцене, а если её нет — нулём.
    /// Так позиция из прошлой сцены не тянется, а внутри сцены сохраняется при любой ветке. Глубина (третье число)
    /// и «@char» без «pos:» не трогаются. Память — на одну сцену: перед каждой сценой она очищается.
    /// </summary>
    internal sealed class ScenePositions
    {
        /// <summary>
        /// Сколько чисел позиции дописывается: горизонталь и высота.
        /// </summary>
        private const int FilledAxes = 2;

        /// <summary>
        /// Значение пропущенного числа, если в сцене этот персонаж ещё не получал позицию.
        /// </summary>
        private const string Zero = "0";

        /// <summary>
        /// Разделитель чисел позиции.
        /// </summary>
        private const char Separator = ',';

        /// <summary>
        /// Последние горизонталь и высота персонажа в текущей сцене по его имени в команде.
        /// </summary>
        private readonly Dictionary<string, string[]> _last = new Dictionary<string, string[]>(StringComparer.Ordinal);

        /// <summary>
        /// Начинает новую сцену: позиции прошлой забываются.
        /// </summary>
        public void StartScene()
        {
            _last.Clear();
        }

        /// <summary>
        /// Возвращает строку с дописанными горизонталью и высотой в «pos:» и запоминает их, или строку как есть,
        /// если это не «@char» или «pos:» в ней нет.
        /// </summary>
        public string Apply(string line)
        {
            if (!CommandLines.TryFindCharTarget(line, out var targetStart, out var index))
                return line;

            var character = CharacterOf(line.Substring(targetStart, index - targetStart));

            while (CharParameters.TryRead(line, ref index, out var start, out var name, out var value))
            {
                if (!CharParameters.IsOneOf(name, CharParameters.PositionNames))
                    continue;

                var filled = Fill(character, value);
                return line.Substring(0, start) + name + ":" + filled + line.Substring(index);
            }

            return line;
        }

        /// <summary>
        /// Дописывает пропущенные горизонталь и высоту значения «X,Y,Z» и запоминает итог для персонажа.
        /// Указанные числа и глубина остаются как в таблице.
        /// </summary>
        private string Fill(string character, string value)
        {
            var parts = new List<string>(value.Split(Separator));

            if (!_last.TryGetValue(character, out var last))
            {
                last = new[] { Zero, Zero };
                _last[character] = last;
            }

            for (var axis = 0; axis < FilledAxes; axis++)
            {
                if (parts.Count <= axis)
                    parts.Add(string.Empty);

                if (parts[axis].Trim().Length == 0)
                    parts[axis] = last[axis];
                else
                    last[axis] = parts[axis];
            }

            return string.Join(Separator.ToString(), parts);
        }

        /// <summary>
        /// Возвращает имя персонажа из цели «Персонаж» или «Персонаж.Эмоция».
        /// </summary>
        private static string CharacterOf(string target)
        {
            var dot = target.IndexOf(Compiler.Symbols.AuthorAppearance, StringComparison.Ordinal);
            return dot >= 0 ? target.Substring(0, dot) : target;
        }
    }
}
