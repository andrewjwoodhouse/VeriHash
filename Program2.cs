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
                cancellationToken,
                Globals.subfolderDepth
            );

            var diff = GenerateHash.DiffHashes(previousHashes, currentHashes, directory);

            Globals.SaveCurrentHashes(outputFile, currentHashes);

            if (diff.TotalChanges > 0)
            {
                Globals.Log($"Headless scan changes — Added: {diff.Added.Count}, Modified: {diff.Modified.Count}, Renamed: {diff.Renamed.Count}, Deleted: {diff.Deleted.Count}");
                await Globals.SendWebhookAlertAsync(diff.Added, diff.Modified, diff.Renamed, diff.Deleted, cancellationToken);
                await Globals.SendGrpcAlertAsync(directory, Globals.HASHTYPE, diff.Added, diff.Modified, diff.Renamed, diff.Deleted, cancellationToken);
            }
        }
    }
}
