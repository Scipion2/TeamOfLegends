// Saves the settings as a JSON file in the data folder of the user; the write goes through a temporary file.
using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LolTeam.Client.Services
{

    public sealed class JsonSettingsStore : ISettingsStore
    {

        private static readonly JsonSerializerOptions Options=new JsonSerializerOptions
        {

            WriteIndented=true,
            Converters={ new JsonStringEnumConverter() },

        };

        private readonly string FilePath;
        private readonly string DefaultDatabasePath;

        public JsonSettingsStore(string FilePath, string DefaultDatabasePath)
        {

            this.FilePath=FilePath;
            this.DefaultDatabasePath=DefaultDatabasePath;

        }// The file to use, and the database location proposed until the user chooses one.

        public static string GetDefaultFolder()
        {

            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TeamOfLegends");

        }// Data folder of the application for the current user.

        public AppSettings GetSettings()
        {

            AppSettings Defaults=new AppSettings { DatabasePath=DefaultDatabasePath };

            if(!File.Exists(FilePath))
                return Defaults;

            try
            {

                AppSettings? Loaded=JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), Options);

                if(Loaded is null)
                    return Defaults;

                return string.IsNullOrWhiteSpace(Loaded.DatabasePath) ? Loaded with { DatabasePath=DefaultDatabasePath } : Loaded;

            }
            catch(JsonException)
            {

                // A damaged file must not prevent the application from starting.
                return Defaults;

            }

        }// Settings from the file.

        public void SetSettings(AppSettings Settings)
        {

            string? Folder=Path.GetDirectoryName(FilePath);

            if(!string.IsNullOrEmpty(Folder))
                Directory.CreateDirectory(Folder);

            string TemporaryPath=FilePath+".tmp";

            File.WriteAllText(TemporaryPath, JsonSerializer.Serialize(Settings, Options));
            File.Move(TemporaryPath, FilePath, true);

        }// Writes a temporary file, then replaces the real one.

    }

}
