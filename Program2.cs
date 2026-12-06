using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace VeriHash
{
    /// <summary>
    /// Headless single-pass scan helper for batch or scheduled execution.
    /// </summary>
    public static class Program2
    {
        public static async Task RunHeadlessScanAsync(CancellationToken cancellationToken = default)
        {
            Globals.LoadSettings();

            if (string.IsNullOrWhiteSpace(Globals.hashOutputFilename) ||
                string.IsNullOrWhiteSpace(Globals.directoryToCheck) ||
                !Directory.Exists(Globals.directoryToCheck))
            {
                Globals.Log("Headless scan aborted: monitored directory or hash output filename is not configured.");
                return;
            }

            string directory = Globals.directoryToCheck;
            string outputFile = Globals.hashOutputFilename;

            var previousHashes = Globals.LoadPreviousHashes(outputFile);
            var (currentHashes, _, _) = GenerateHash.ScanDirectory(
                directory,
                Globals.HASHTYPE,
                Globals.includeSubdirectories,
                Globals.excludePatterns,
                cancellationToken
            );

            var added = currentHashes.Keys
                .Where(k => !previousHashes.ContainsKey(k))
                .Select(k => Path.GetRelativePath(directory, k))
                .ToList();

            var modified = currentHashes
                .Where(kvp => previousHashes.TryGetValue(kvp.Key, out var prev) && prev != kvp.Value)
                .Select(kvp => Path.GetRelativePath(directory, kvp.Key))
                .ToList();

            var deleted = previousHashes.Keys
                .Except(currentHashes.Keys, StringComparer.OrdinalIgnoreCase)
                .Select(k => Path.GetRelativePath(directory, k))
                .ToList();

            Globals.SaveCurrentHashes(outputFile, currentHashes);

            if (added.Count > 0 || modified.Count > 0 || deleted.Count > 0)
            {
                Globals.Log($"Headless scan changes — Added: {added.Count}, Modified: {modified.Count}, Deleted: {deleted.Count}");
                await Globals.SendWebhookAlertAsync(added, modified, deleted, cancellationToken);
            }
        }
    }
}
