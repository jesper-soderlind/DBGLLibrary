
using Playnite.SDK;
using System;
using System.Collections.Generic;
using System.IO;

namespace DBGLLibrary
{
    public class DBGLSettings : ISettings
    {
        private readonly DBGLLibrary plugin;
        private DBGLSettings backup;

        public string DBGLDirectory { get; set; }

        public Guid EmulatorId { get; set; }

        public string EmulatorProfileId { get; set; }

        public DBGLSettings()
        {
            DBGLDirectory = "";
            EmulatorId = Guid.Empty;
            EmulatorProfileId = "";
        }

        public DBGLSettings(DBGLLibrary plugin)
        {
            this.plugin = plugin;

            DBGLSettings saved =
                plugin.LoadPluginSettings<DBGLSettings>();

            if (saved != null)
            {
                DBGLDirectory = saved.DBGLDirectory;
                EmulatorId = saved.EmulatorId;
                EmulatorProfileId = saved.EmulatorProfileId;
            }
            else
            {
                DBGLDirectory = "";
                EmulatorId = Guid.Empty;
                EmulatorProfileId = "";
            }
        }

        public void BeginEdit()
        {
            backup = new DBGLSettings
            {
                DBGLDirectory = DBGLDirectory,
                EmulatorId = EmulatorId,
                EmulatorProfileId = EmulatorProfileId
            };
        }

        public void CancelEdit()
        {
            if (backup == null)
                return;

            DBGLDirectory = backup.DBGLDirectory;
            EmulatorId = backup.EmulatorId;
            EmulatorProfileId = backup.EmulatorProfileId;

            backup = null;
        }

        public void EndEdit()
        {
            plugin.SavePluginSettings(this);
            backup = null;
        }

        public bool VerifySettings(out List<string> errors)
        {
            errors = new List<string>();

            if (string.IsNullOrWhiteSpace(DBGLDirectory))
            {
                errors.Add(ResourceProvider.GetString(
                    "LOCDBGLLibraryErrorSelectDbglDirectory"));
            }
            else
            {
                string database = Path.Combine(
                    DBGLDirectory, "db", "database.script");

                if (!File.Exists(database))
                {
                    errors.Add(ResourceProvider.GetString(
                        "LOCDBGLLibraryErrorDatabaseNotFound"));
                }
            }

            if (EmulatorId == Guid.Empty)
            {
                errors.Add(ResourceProvider.GetString(
                    "LOCDBGLLibraryErrorSelectEmulator"));
            }

            if (string.IsNullOrWhiteSpace(EmulatorProfileId))
            {
                errors.Add(ResourceProvider.GetString(
                    "LOCDBGLLibraryErrorSelectProfile"));
            }

            return errors.Count == 0;
        }
    }
}
