using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;
using System.Security.Cryptography;

namespace VeriHash
{
    public static class Globals
    {
        public const string APP_NAME = "VeriHash";
        public const string APP_VERSION = "1.0.0";
        public static string HASHTYPE = "SHA512"; // default to SHA512
        public static int HashFrequency = 600; // default to 10 minutes
        public static string? hashOutputFilename;
        public static string? hashOutputFormat = "JSON";
        public static string? directoryToCheck;
        public static string? logFilename;
        public static string webhookURL = ""; // default webhook URL for testing
        public static bool useNotifications = true; // default to true
        public static bool useWebhooks = true; // default to true;
        public static string webhookPayloadTemplate = "{\"timestamp\":\"{timestamp}\",\"files\":{files}}"; // default payload template for real notifications
        public static bool minimizeToTray = true;
        public static bool closeToTray = true;



        // future settings
        // public static bool runInBackground = true;


        public static List<string> AddedFiles;
        public static List<string> DeletedFiles;
        public static List<string> ChangedFiles;

        /// <summary>
        /// Load persisted settings from application settings.
        /// </summary>
        public static void LoadSettings()
        {
            HashFrequency = Properties.Settings.Default.HashFrequency;
            hashOutputFilename = Properties.Settings.Default.hashOutputFilename;
            hashOutputFormat = Properties.Settings.Default.hashOutputFormat;
            directoryToCheck = Properties.Settings.Default.directoryToCheck;
            logFilename = Properties.Settings.Default.logFilename;
            HASHTYPE = Properties.Settings.Default.HASHTYPE;
            useNotifications = Properties.Settings.Default.useNotifications;
        }

        /// <summary>
        /// Save current settings to application settings.
        /// </summary>
        public static void SaveSettings()
        {
            Properties.Settings.Default.HashFrequency = HashFrequency;
            Properties.Settings.Default.hashOutputFilename = hashOutputFilename;
            Properties.Settings.Default.hashOutputFormat = hashOutputFormat;
            Properties.Settings.Default.directoryToCheck = directoryToCheck;
            Properties.Settings.Default.logFilename = logFilename;
            Properties.Settings.Default.Save();
        }

        private static readonly object logLock = new();

        public static void Log(string message)
        {
            System.Diagnostics.Debug.WriteLine(message);
            if (string.IsNullOrWhiteSpace(logFilename))
                return;
            try
            {
                var logDir = Path.GetDirectoryName(logFilename);
                if (!string.IsNullOrEmpty(logDir) && !Directory.Exists(logDir))
                    Directory.CreateDirectory(logDir);
                lock (logLock)
                {
                    File.AppendAllText(logFilename, $"{DateTime.Now:u} {message}{Environment.NewLine}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Globals.Log error: {ex.Message}");
            }
        }

        public static void ClearLog()
        {
            if (!string.IsNullOrWhiteSpace(logFilename))
            {
                try
                {
                    var logDir = Path.GetDirectoryName(logFilename);
                    if (!string.IsNullOrEmpty(logDir) && !Directory.Exists(logDir))
                        Directory.CreateDirectory(logDir);
                    lock (logLock)
                    {
                        File.WriteAllText(logFilename, string.Empty);
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Globals.ClearLog error: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Sends a webhook notification if files have changed.
        /// </summary>
        /// <param name="changedFiles">List of changed file paths.</param>
        public static async Task SendWebhookIfFilesChangedAsync(IEnumerable<string> files, string alertType)
        {
            var payload = new
            {
                alert = alertType,
                files = files.ToArray()
            };

            // Replace with your actual webhook sending logic
            await SendWebhookAsync(payload);
        }

        /// <summary>
        /// Sends a webhook with the given payload to the configured webhook URL.
        /// </summary>
        /// <param name="payload">The payload object to send as JSON.</param>
        public static async Task SendWebhookAsync(object payload)
        {
            if (string.IsNullOrWhiteSpace(webhookURL))
                return;

            try
            {
                using var client = new HttpClient();
                var response = await client.PostAsJsonAsync(webhookURL, payload);
                response.EnsureSuccessStatusCode();
            }
            catch (Exception ex)
            {
                Log($"SendWebhookAsync error: {ex.Message}");
            }
        }

        public static Dictionary<string, string> LoadPreviousHashes(string hashFile)
        {
            // Load previous hashes from file (implement as needed)
            // Format: filename|hash
            var dict = new Dictionary<string, string>();
            if (File.Exists(hashFile))
            {
                foreach (var line in File.ReadAllLines(hashFile))
                {
                    var parts = line.Split('|');
                    if (parts.Length == 2)
                        dict[parts[0]] = parts[1];
                }
            }
            return dict;
        }

        public static void SaveCurrentHashes(string hashFile, Dictionary<string, string> currentHashes)
        {
            var lines = currentHashes.Select(kvp => $"{kvp.Key}|{kvp.Value}");
            File.WriteAllLines(hashFile, lines);
        }

        public static string ComputeFileHash(string filePath)
        {
            using var stream = File.OpenRead(filePath);
            using var sha = SHA512.Create();
            var hash = sha.ComputeHash(stream);
            return Convert.ToHexString(hash);
        }

        public static List<string> GetChangedFiles(string directory, Dictionary<string, string> previousHashes)
        {
            var changedFiles = new List<string>();
            foreach (var file in Directory.GetFiles(directory, "*", SearchOption.AllDirectories))
            {
                var currentHash = ComputeFileHash(file);
                if (!previousHashes.TryGetValue(file, out var oldHash) || oldHash != currentHash)
                {
                    changedFiles.Add(file);
                }
            }
            return changedFiles;
        }

        public static List<(string filename, string reason)> GetChangedOrAddedOrRemovedFilesWithReason(
    string directory, Dictionary<string, string> previousHashes)
        {
            var currentFiles = Directory.GetFiles(directory, "*", SearchOption.AllDirectories);
            var currentHashes = currentFiles.ToDictionary(f => f, f => ComputeFileHash(f));

            var result = new List<(string filename, string reason)>();

            // Added or changed
            foreach (var file in currentFiles)
            {
                if (!previousHashes.TryGetValue(file, out var oldHash))
                    result.Add((file, "added"));
                else if (oldHash != currentHashes[file])
                    result.Add((file, "changed"));
            }

            // Removed
            foreach (var prevFile in previousHashes.Keys)
            {
                if (!currentHashes.ContainsKey(prevFile))
                    result.Add((prevFile, "removed"));
            }

            return result;
        }

        /// <summary>
        /// Returns a list of added, removed, and changed files compared to previous hashes.
        /// </summary>
        public static List<string> GetChangedOrAddedOrRemovedFiles(string directory, Dictionary<string, string> previousHashes)
        {
            var currentFiles = Directory.GetFiles(directory, "*", SearchOption.AllDirectories);
            var currentHashes = currentFiles.ToDictionary(f => f, f => ComputeFileHash(f));

            var changedFiles = new List<string>();

            // Detect changed or added files
            foreach (var file in currentFiles)
            {
                if (!previousHashes.TryGetValue(file, out var oldHash))
                {
                    changedFiles.Add(file + " [ADDED]");
                }
                else if (oldHash != currentHashes[file])
                {
                    changedFiles.Add(file + " [CHANGED]");
                }
            }

            // Detect removed files
            foreach (var prevFile in previousHashes.Keys)
            {
                if (!currentHashes.ContainsKey(prevFile))
                {
                    changedFiles.Add(prevFile + " [REMOVED]");
                }
            }

            return changedFiles;
        }
    }

    public class Program2
    {
        public static async Task Main(string[] args)
        {
            // 1. Load previous hashes
            if (string.IsNullOrWhiteSpace(Globals.hashOutputFilename))
            {
                Console.WriteLine("Error: hashOutputFilename is not set.");
                return;
            }
            if (string.IsNullOrWhiteSpace(Globals.directoryToCheck))
            {
                Console.WriteLine("Error: directoryToCheck is not set.");
                return;
            }
            var previousHashes = Globals.LoadPreviousHashes(Globals.hashOutputFilename);

            // 2. Get all changes (added, removed, changed)
            var changedFiles = Globals.GetChangedOrAddedOrRemovedFiles(Globals.directoryToCheck, previousHashes)
                .Select(f => f.Split(' ')[0]) // Remove status suffixes
                .ToList();
            foreach (var file in changedFiles)
            {
                // Log the changes immediately after detection
                if (changedFiles.Any())
                {
                    Globals.Log("Changed files detected: " + string.Join(", ", changedFiles));
                }

                // 3. Compute current hashes for saving
                var currentHashes = Directory.GetFiles(Globals.directoryToCheck, "*", SearchOption.AllDirectories)
                    .ToDictionary(f => f, f => Globals.ComputeFileHash(f));

                // 4. Store new hashes
                Globals.SaveCurrentHashes(Globals.hashOutputFilename, currentHashes);

                // 5. Send webhook if any files changed, added, or removed
                await Globals.SendWebhookIfFilesChangedAsync(changedFiles, "change");
            }
        }
    }
}

