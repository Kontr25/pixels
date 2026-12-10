using System;
using System.IO;
using UnityEngine;

namespace StarterKit.Audio
{
    /// <summary>
    /// Файл громкостей на диске: JSON из четырёх чисел в папке данных приложения, рядом с папкой игр.
    /// Пишется подменой: текст сначала ложится во временный файл, потом занимает место прежнего —
    /// оборванная запись готовый файл не портит. Версий и миграций нет: нет поля — остаётся умолчание.
    /// </summary>
    internal static class VolumeFile
    {
        /// <summary>
        /// Окончание имени временного файла, куда пишется текст перед подменой.
        /// </summary>
        private const string TemporarySuffix = ".tmp";

        /// <summary>
        /// Читает громкости из файла поверх переданных: чего в файле нет, то остаётся как было.
        /// Файла нет или он не разбирается — ложь и причина словами, данные не тронуты или тронуты частично.
        /// </summary>
        public static bool TryRead(string path, VolumeData data, out string problem)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            if (!File.Exists(path))
            {
                problem = "файла нет";
                return false;
            }

            try
            {
                JsonUtility.FromJsonOverwrite(File.ReadAllText(path), data);
                problem = string.Empty;
                return true;
            }
            catch (Exception exception)
            {
                problem = exception.Message;
                return false;
            }
        }

        /// <summary>
        /// Пишет громкости в файл подменой. Сбой — временный файл убирается, ошибка уходит вызывающему,
        /// прежний файл цел.
        /// </summary>
        public static void Write(string path, VolumeData data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            var temporary = path + TemporarySuffix;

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
                AudioLog.Warning($"временный файл громкостей '{temporary}' не удалён: {exception.Message}.");
            }
        }
    }
}
