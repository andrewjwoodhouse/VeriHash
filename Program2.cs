using VeriHash;

public class Program2
{
    public static async Task Main(string[] args)
    {
        // 1. Load previous hashes
        var previousHashes = Globals.LoadPreviousHashes(Globals.hashOutputFilename);

        // 2. Get all changes (added, removed, changed)
        var changedFiles = Globals.GetChangedOrAddedOrRemovedFiles(Globals.directoryToCheck, previousHashes);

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
        foreach (var file in changedFiles)
        {
            string alertType = previousHashes.ContainsKey(file) && !currentHashes.ContainsKey(file)
                ? "deleted"
                : "changed";
            await Globals.SendWebhookIfFilesChangedAsync(new[] { file }, alertType);
        }
    }
}
