using System;
using System.IO;
using UnityEngine;

namespace StarterKit.Localization
{
    /// <summary>
    /// Файл языка на диске: JSON с тегом выбранного языка в папке данных приложения, рядом с файлом громкостей.
    /// Пишется подменой: текст сначала ложится во временный файл, потом занимает место прежнего —
    /// оборванная запись готовый файл не портит.
    /// </summary>
    internal static class LanguageFile
    {
        /// <summary>
        /// Окончание имени временного файла, куда пишется текст перед подменой.
        /// </summary>
        private const string TemporarySuffix = ".tmp";

        /// <summary>
        /// Читает тег языка из файла. Файла нет, он не разбирается или тег пуст — ложь и причина словами.
        /// </summary>
        public static bool TryRead(string path, out string tag, out string problem)
        {
            tag = null;

            if (!File.Exists(path))
            {
                problem = "файла нет";
                return false;
            }

            try
            {
                var data = JsonUtility.FromJson<LanguageFileData>(File.ReadAllText(path));
                tag = data != null ? data.TextLanguage : null;
            }
            catch (Exception exception)
            {
                problem = exception.Message;
                return false;
            }

            if (string.IsNullOrEmpty(tag))
            {
                problem = "в файле нет языка";
                return false;
            }

            problem = string.Empty;
            return true;
        }

        /// <summary>
        /// Пишет тег языка в файл подменой. Сбой — временный файл убирается, ошибка уходит вызывающему,
        /// прежний файл цел.
        /// </summary>
        public static void Write(string path, string tag)
        {
            var temporary = path + TemporarySuffix;
            var data = new LanguageFileData { TextLanguage = tag };

            try
            {
                File.WriteAllText(temporary, JsonUtility.ToJson(data, true));

                if (File.Exists(path))
                    File.Replace(temporary, path, null);
                else
                    File.Move(temporary, path);
            }
            catch
            {
                ForgetTemporary(temporary);
                throw;
            }
        }

        /// <summary>
        /// Убирает временный файл после неудачной записи. Не убрался — следующая запись его перепишет.
        /// </summary>
        private static void ForgetTemporary(string temporary)
        {
            try
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"{TextDictionary.Prefix}временный файл языка '{temporary}' не удалён: {exception.Message}.");
            }
        }
    }
}
