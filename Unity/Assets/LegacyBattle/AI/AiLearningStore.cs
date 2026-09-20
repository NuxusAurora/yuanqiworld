using System;
using System.IO;

namespace YuanQi.Battle.AI
{
    public interface IAiLearningStore
    {
        string Load();
        void Save(string json);
        void Reset();
    }

    public sealed class FileAiLearningStore : IAiLearningStore
    {
        private readonly string path;

        public FileAiLearningStore(string path)
        {
            this.path = string.IsNullOrWhiteSpace(path)
                ? throw new ArgumentException("Learning model path is required.", nameof(path))
                : Path.GetFullPath(path);
        }

        public string Load()
        {
            try
            {
                return File.Exists(path) ? File.ReadAllText(path) : string.Empty;
            }
            catch (IOException)
            {
                return string.Empty;
            }
            catch (UnauthorizedAccessException)
            {
                return string.Empty;
            }
        }

        public void Save(string json)
        {
            string temporaryPath = path + ".tmp";
            try
            {
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(temporaryPath, json ?? string.Empty);
                if (File.Exists(path))
                {
                    File.Replace(temporaryPath, path, null);
                }
                else
                {
                    File.Move(temporaryPath, path);
                }
            }
            catch (IOException)
            {
                TryDelete(temporaryPath);
            }
            catch (UnauthorizedAccessException)
            {
                TryDelete(temporaryPath);
            }
        }

        public void Reset()
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        private static void TryDelete(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
