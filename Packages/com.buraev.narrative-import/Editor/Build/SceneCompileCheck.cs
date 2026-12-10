using System;
using System.Collections.Generic;
using Naninovel;

namespace Buraev.NarrativeImport
{
    /// <summary>
    /// Проверка собранной сцены самим Naninovel в памяти: разбор без ошибок и каждый ключ сцены дошёл до текстов
    /// Naninovel. Ошибка Naninovel переводится в строку таблицы по номеру строки сцены — «сломана таблица».
    /// </summary>
    internal static class SceneCompileCheck
    {
        /// <summary>
        /// Разбирает сцену средствами Naninovel и пишет ошибки в отчёт со строкой таблицы.
        /// </summary>
        internal static void Check(NarrativeScene scene, ImportReport report)
        {
            var errors = new List<CompileError>();
            var sheet = scene.Sheet.Label;
            Script script;

            try
            {
                script = Compiler.ScriptCompiler.CompileScript(scene.Script, scene.Text, new CompileOptions(errors));
            }
            catch (Exception exception)
            {
                report.Broken(sheet, scene.Lines[0].Row, $"сцена '{scene.Name}': Naninovel не разобрал сцену — {exception.Message}");
                return;
            }

            try
            {
                for (var index = 0; index < errors.Count; index++)
                    ReportError(scene, errors[index], report);

                CheckKeys(scene, script, report);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(script);
            }
        }

        /// <summary>
        /// Пишет ошибку Naninovel со строкой таблицы, из которой пришла строка сцены.
        /// </summary>
        private static void ReportError(NarrativeScene scene, CompileError error, ImportReport report)
        {
            var index = error.LineIndex;
            var known = index >= 0 && index < scene.Lines.Count;
            var row = known ? scene.Lines[index].Row : scene.Lines[0].Row;
            var line = known ? $" «{scene.Lines[index].Text.Trim()}»" : string.Empty;
            report.Broken(scene.Sheet.Label, row,
                $"сцена '{scene.Name}', строка сцены {error.LineNumber}{line}: Naninovel — {error.Description}");
        }

        /// <summary>
        /// Проверяет, что каждый ключ сцены Naninovel увидел ключом текста: иначе перевод до него не дойдёт.
        /// </summary>
        private static void CheckKeys(NarrativeScene scene, Script script, ImportReport report)
        {
            var map = script.TextMap?.Map;

            for (var index = 0; index < scene.Keys.Count; index++)
                if (map == null || !map.ContainsKey(scene.Keys[index]))
                    report.Broken(scene.Sheet.Label, RowOf(scene, scene.Keys[index]),
                        $"ключ '{scene.Keys[index]}' не стал ключом текста в Naninovel — {NarrativeMarks.KeyMark} " +
                        "должен стоять в тексте, который Naninovel переводит (реплика, выбор, вывод текста)");
        }

        /// <summary>
        /// Возвращает строку таблицы, в которой стоит ключ, — по первой строке сцены с ним.
        /// </summary>
        private static int RowOf(NarrativeScene scene, string key)
        {
            var id = CommandLines.TextId(key);

            for (var index = 0; index < scene.Lines.Count; index++)
                if (scene.Lines[index].Text.IndexOf(id, StringComparison.Ordinal) >= 0)
                    return scene.Lines[index].Row;

            return scene.Lines[0].Row;
        }
    }
}
