
using Playnite.SDK;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace DBGLLibrary
{
    public class DBGLLibrary : LibraryPlugin
    {
        private readonly IPlayniteAPI api;
        private readonly ILogger logger;

        public override Guid Id =>
            Guid.Parse("d2c68d21-7d63-4c72-9b41-8d7e9c4a1f20");

        // I don't want to use reflection here but that's what Playnite's own test library does, so I guess it's okay.
        private static readonly string PluginDirectory =
            Path.GetDirectoryName(
                typeof(DBGLLibrary).Assembly.Location)
            ?? string.Empty;

        public override string LibraryIcon =>
            Path.Combine(PluginDirectory, "Resources\\icon.png");

        public override string Name => "DBGL";

        public DBGLLibrary(IPlayniteAPI api) : base(api)
        {
            this.api = api;
            logger = LogManager.GetLogger();

            Properties = new LibraryPluginProperties
            {
                HasSettings = true
            };
        }

        public override ISettings GetSettings(bool firstRunSettings)
        {
            return new DBGLSettings(this);
        }

        public override System.Windows.Controls.UserControl
            GetSettingsView(bool firstRunSettings)
        {
            return new DBGLSettingsView(api);
        }

        public override IEnumerable<GameMetadata> GetGames(
            LibraryGetGamesArgs args)
        {
            var results = new List<GameMetadata>();

            var settings =
                LoadPluginSettings<DBGLSettings>();

            if (settings == null ||
                string.IsNullOrWhiteSpace(settings.DBGLDirectory))
            {
                return results;
            }

            string root;

            try
            {
                root = Path.GetFullPath(settings.DBGLDirectory);
            }
            catch
            {
                return results;
            }

            string rootPrefix = root.TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;

            string database = Path.Combine(
                root, "db", "database.script");

            if (!File.Exists(database))
                return results;

            // Check that the selected emulator and profile
            // still exist in Playnite.
            var emulator = api.Database.Emulators
                .FirstOrDefault(
                    x => x.Id == settings.EmulatorId);

            if (emulator == null)
                return results;

            var profile = emulator.AllProfiles
                .FirstOrDefault(
                    x => x.Id == settings.EmulatorProfileId);

            if (profile == null)
                return results;

            if (!ValidateEmulator(emulator, profile))
            {
                logger.Error(
                    "DBGL: Import cancelled because emulator validation failed.");

                return results;
            }


            List<DBGLGame> games;

            try
            {
                logger.Info($"DBGL: Reading database: {database}");

                games = DBGLDatabase.Read(database);

                logger.Info($"DBGL: Found {games.Count} database entries.");
            }
            catch (Exception ex)
            {
                logger.Error(ex, "DBGL: Failed to read database.");
                return results;
            }

            int imported = 0;
            int missingProfiles = 0;
            int invalidProfiles = 0;

            string playActionName = ResourceProvider.GetString(
                "LOCDBGLLibraryPlayAction");

            foreach (var game in games)
            {
                if (args.CancelToken.IsCancellationRequested)
                    break;

                try
                {
                    string relativeProfile = game.ConfigFile
                        .Replace('\\', Path.DirectorySeparatorChar)
                        .Replace('/', Path.DirectorySeparatorChar);

                    string profilePath = Path.GetFullPath(
                        Path.Combine(root, relativeProfile));

                    if (!profilePath.StartsWith(
                        rootPrefix,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        invalidProfiles++;

                        logger.Warn(
                            $"DBGL: Invalid profile path for '{game.Title}': " +
                            profilePath);

                        continue;
                    }

                    if (!File.Exists(profilePath))
                    {
                        missingProfiles++;

                        logger.Warn(
                            $"DBGL: Missing profile for '{game.Title}': " +
                            profilePath);

                        continue;
                    }

                    var metadata = new GameMetadata
                    {
                        Name = game.Title,
                        GameId = "dbgl-" + game.Id,
                        IsInstalled = true,

                        InstallDirectory = GetGameDirectory(
                            profilePath, root),

                        Roms = new List<GameRom>
            {
                new GameRom(game.Title, profilePath)
            },

                        GameActions = new List<GameAction>
            {
                new GameAction
                {
                    Name = playActionName,
                    Type = GameActionType.Emulator,
                    IsPlayAction = true,
                    EmulatorId = settings.EmulatorId,
                    EmulatorProfileId =
                        settings.EmulatorProfileId
                }
            }
                    };

                    results.Add(metadata);
                    imported++;
                }
                catch (Exception ex)
                {
                    logger.Error(
                        ex,
                        $"DBGL: Failed to process '{game.Title}'.");
                }
            }

            logger.Info(
                $"DBGL scan complete: {imported} imported, " +
                $"{missingProfiles} missing profiles, " +
                $"{invalidProfiles} invalid paths.");


            return results;
        }

        private static string GetGameDirectory(
            string profilePath, string dbglRoot)
        {
            try
            {
                foreach (string line in File.ReadLines(profilePath))
                {
                    var match = Regex.Match(
                        line,
                        @"^\s*mount\s+[A-Za-z]\s+""([^""]+)""",
                        RegexOptions.IgnoreCase);

                    if (!match.Success)
                        continue;

                    string directory = match.Groups[1].Value;

                    if (!Path.IsPathRooted(directory))
                    {
                        directory = Path.Combine(
                            dbglRoot, directory);
                    }

                    directory = Path.GetFullPath(directory);

                    if (Directory.Exists(directory))
                        return directory;
                }
            }
            catch
            {
                // Fall back to the DBGL directory.
            }

            return dbglRoot;
        }


        private bool ValidateEmulator(
            Emulator emulator,
            EmulatorProfile profile)
        {
            if (emulator == null)
            {
                logger.Error("DBGL: No emulator selected.");
                return false;
            }

            if (profile == null)
            {
                logger.Error("DBGL: No emulator profile selected.");
                return false;
            }

            // Check emulator installation directory.
            if (string.IsNullOrWhiteSpace(emulator.InstallDir) ||
                !Directory.Exists(emulator.InstallDir))
            {
                logger.Error(
                    $"DBGL: Emulator installation directory does not exist: " +
                    $"{emulator.InstallDir}");

                return false;
            }

            // Custom profiles have an explicit executable path.
            var customProfile = profile as CustomEmulatorProfile;

            if (customProfile != null)
            {
                if (string.IsNullOrWhiteSpace(customProfile.Executable))
                {
                    logger.Error(
                        $"DBGL: Emulator profile '{profile.Name}' has no executable.");

                    return false;
                }

                string executable = customProfile.Executable;

                if (!Path.IsPathRooted(executable))
                {
                    executable = Path.Combine(
                        emulator.InstallDir, executable);
                }

                if (!File.Exists(executable))
                {
                    logger.Error(
                        $"DBGL: Emulator executable not found: {executable}");

                    return false;
                }

                if (customProfile.ImageExtensions != null &&
                    customProfile.ImageExtensions.Count > 0 &&
                    !customProfile.ImageExtensions.Any(
                        x => x.TrimStart('.').Equals(
                            "conf",
                            StringComparison.OrdinalIgnoreCase)))
                {
                    logger.Warn(
                        $"DBGL: Emulator profile '{profile.Name}' " +
                        "does not list .conf as a supported file type.");
                }
            }

            logger.Info(
                $"DBGL: Emulator '{emulator.Name}', " +
                $"profile '{profile.Name}' validated.");

            return true;
        }

    }
}
