using System;
using System.IO;
using UnityEngine;

namespace Game.Host
{
    /// <summary>
    /// Файл сохранения на диске. Пишется подменой: текст сначала ложится во временный файл, потом занимает место
    /// прежнего, и оборванная запись готовое сохранение не портит. Сбой диска игру не останавливает: он уходит в лог.
    /// </summary>
    public sealed class SaveFile
    {
        /// <summary>
        /// Имя файла сохранения.
        /// </summary>
        private const string FileName = "save.json";

        /// <summary>
        /// Окончание имени временного файла.
        /// </summary>
        private const string TemporarySuffix = ".tmp";

        /// <summary>
        /// Полный путь к файлу.
        /// </summary>
        private readonly string _path;

        /// <summary>
        /// Запоминает папку, где лежит сохранение.
        /// </summary>
        public SaveFile(string folder)
        {
            _path = Path.Combine(folder, FileName);
        }

        /// <summary>
        /// Читает сохранение. Пусто, если файла нет или он испорчен; испорченный файл — ошибка в лог.
        /// </summary>
        public GameSave Read()
        {
            if (!File.Exists(_path))
                return null;

            try
            {
                return JsonUtility.FromJson<GameSave>(File.ReadAllText(_path));
            }
            catch (Exception exception)
            {
                Debug.LogError($"Сохранение '{_path}' не прочиталось: {exception.Message}");
                return null;
            }
        }

        /// <summary>
        /// Пишет сохранение вместо прежнего.
        /// </summary>
        public void Write(GameSave save)
        {
            var temporary = _path + TemporarySuffix;

            try
            {
                File.WriteAllText(temporary, JsonUtility.ToJson(save, true));

                if (File.Exists(_path))
                    File.Replace(temporary, _path, null);
                else
                    File.Move(temporary, _path);
            }
            catch (Exception exception)
            {
                Debug.LogError($"Сохранение '{_path}' не записалось: {exception.Message}");
            }
        }

        /// <summary>
        /// Удаляет сохранение: история пройдена, продолжать нечего.
        /// </summary>
        public void Delete()
        {
            try
            {
                File.Delete(_path);
            }
            catch (Exception exception)
            {
                Debug.LogError($"Сохранение '{_path}' не удалилось: {exception.Message}");
            }
        }
    }
}
