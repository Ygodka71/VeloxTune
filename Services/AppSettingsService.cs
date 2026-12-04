using System;
using System.IO;
using System.Text.Json;

namespace ModernPlayer.Services
{
    public class AppSettings
    {
        public double WindowWidth { get; set; } = 500;
        public double WindowHeight { get; set; } = 640;
        public bool IsMaximized { get; set; } = false;
        public float Volume { get; set; } = 1.0f;
        public RepeatMode Repeat { get; set; } = RepeatMode.Off;
    }

    public static class AppSettingsService
    {
        private static readonly string StorageDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "VeloxTune");

        private static readonly string LegacyStorageDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ModernPlayer");

        private static readonly string StorageFilePath = Path.Combine(StorageDir, "settings.json");

        private static readonly object _fileLock = new();

        public static AppSettings Current { get; private set; } = new();

        public static void Load()
        {
            lock (_fileLock)
            {
                try
                {
                    string filePath = StorageFilePath;
                    if (!File.Exists(filePath))
                    {
                        string legacyPath = Path.Combine(LegacyStorageDir, "settings.json");
                        if (File.Exists(legacyPath))
                        {
                            filePath = legacyPath;
                        }
                        else
                        {
                            string localPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.json");
                            if (File.Exists(localPath)) filePath = localPath;
                        }
                    }

                    if (File.Exists(filePath))
                    {
                        string json = File.ReadAllText(filePath);
                        var loaded = JsonSerializer.Deserialize<AppSettings>(json);
                        if (loaded != null)
                        {
                            if (loaded.WindowWidth < 420 || double.IsNaN(loaded.WindowWidth)) loaded.WindowWidth = 500;
                            if (loaded.WindowHeight < 520 || double.IsNaN(loaded.WindowHeight)) loaded.WindowHeight = 640;
                            loaded.Volume = Math.Clamp(loaded.Volume, 0f, 1f);
                            Current = loaded;
                            return;
                        }
                    }
                }
                catch
                {
                }

                Current = new AppSettings();
                Save();
            }
        }

        public static void Save()
        {
            lock (_fileLock)
            {
                try
                {
                    if (!Directory.Exists(StorageDir))
                    {
                        Directory.CreateDirectory(StorageDir);
                    }

                    var options = new JsonSerializerOptions { WriteIndented = true };
                    string json = JsonSerializer.Serialize(Current, options);
                    File.WriteAllText(StorageFilePath, json);
                }
                catch
                {
                }
            }
        }
    }
}
