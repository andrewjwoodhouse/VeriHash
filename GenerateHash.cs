using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Text.Json;

namespace VeriHash
{
    public static class GenerateHash
    {
        public static void WriteHashesWithTimestamp(string directory, string outputFilename, string hashType, string outputFormat, DateTime timestamp)
        {
            var files = System.IO.Directory.GetFiles(directory);
            var hashCache = new Dictionary<string, string?>();

            // Compute and cache hashes once
            foreach (var file in files)
            {
                if (!hashCache.ContainsKey(file))
                    hashCache[file] = ComputeFileHash(file, hashType);
            }

            if (outputFormat == "JSON")
            {
                var scanResult = new
                {
                    timestamp = timestamp.ToString("o"),
                    files = files.Select(file => new HashResult
                    {
                        filename = System.IO.Path.GetFileName(file),
                        hash = hashCache[file],
                        algorithm = hashType
                    }).Where(hr => hr.hash != null).ToList()
                };
                string json = JsonSerializer.Serialize(scanResult, new JsonSerializerOptions { WriteIndented = true });
                System.IO.File.WriteAllText(outputFilename, json, Encoding.UTF8);
            }
            else if (outputFormat == "CSV")
            {
                using (var writer = new System.IO.StreamWriter(outputFilename, false, Encoding.UTF8))
                {
                    writer.WriteLine($"Timestamp,{timestamp:O}");
                    writer.WriteLine("Filename,Hash");
                    foreach (var file in files)
                    {
                        var hash = hashCache[file];
                        if (hash == null)
                            continue; // Already logged, skip this file

                        writer.WriteLine($"{System.IO.Path.GetFileName(file)},{hash}");
                    }
                }
            }
            else // Plaintext
            {
                using (var writer = new System.IO.StreamWriter(outputFilename, false, Encoding.UTF8))
                {
                    writer.WriteLine($"Timestamp: {timestamp:O}");
                    foreach (var file in files)
                    {
                        var hash = hashCache[file];
                        if (hash == null)
                            continue; // Already logged, skip this file

                        writer.WriteLine($"{System.IO.Path.GetFileName(file)}: {hash}");
                    }
                }
            }
        }

        public static string ComputeFileHash(string filePath, string hashType)
        {
            const int maxRetries = 3;
            const int delayMs = 200; // 200 milliseconds between retries

            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                try
                {
                    using (var stream = System.IO.File.OpenRead(filePath))
                    {
                        System.Security.Cryptography.HashAlgorithm algorithm = hashType switch
                        {
                            "SHA256" => System.Security.Cryptography.SHA256.Create(),
                            "SHA512" => System.Security.Cryptography.SHA512.Create(),
                            "SHA1" => System.Security.Cryptography.SHA1.Create(),
                            _ => throw new NotSupportedException($"Hash type {hashType} is not supported.")
                        };
                        var hashBytes = algorithm.ComputeHash(stream);
                        return BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
                    }
                }
                catch (System.IO.IOException) when (attempt < maxRetries)
                {
                    // Wait and retry
                    System.Threading.Thread.Sleep(delayMs);
                }
                catch (System.IO.IOException)
                {
                    Globals.Log($"File skipped - in use after {maxRetries} attempts: {filePath}");
                    return null;
                }
            }
            // Should never reach here
            return null;
        }

        private class HashResult
        {
            public string filename { get; set; }
            public string hash { get; set; }
            public string algorithm { get; set; }
        }

        // Add this method to your scan logic where file changes are detected
        private static async Task SendWebhookAlertAsync(string alertMessage)
        {
            if (Globals.useWebhooks && !string.IsNullOrWhiteSpace(Globals.webhookURL))
            {
                using var httpClient = new HttpClient();
                var content = new StringContent(alertMessage, Encoding.UTF8, "application/json");
                try
                {
                    var timestamp = DateTime.UtcNow.ToString("o");
                    System.Diagnostics.Debug.WriteLine($"Webhook sent at: {timestamp}");
                    System.Diagnostics.Debug.WriteLine($"Payload: {alertMessage}");

                    // Log webhook event with URL and payload
                    // Globals.Log($"Webhook called at {timestamp}: URL={Globals.webhookUrl}, Payload={alertMessage}");

                    var response = await httpClient.PostAsync(Globals.webhookURL, content);
                    System.Diagnostics.Debug.WriteLine($"Webhook response status: {response.StatusCode}");
                    if (!response.IsSuccessStatusCode)
                    {
                        Globals.Log($"Webhook send failed: {response.StatusCode} {await response.Content.ReadAsStringAsync()}");
                    }
                }
                catch (Exception ex)
                {
                    Globals.Log($"Webhook send error: {ex.Message}");
                }
            }
        }

        // Example usage inside your scan logic:
        private static async Task ExampleUsage(string directory, string hashType, string outputFormat)
        {
            var previousFiles = LoadPreviousFileHashes(directory, hashType);
            var currentFiles = GetCurrentFileHashes(directory, hashType);

            var addedFiles = currentFiles.Keys.Except(previousFiles.Keys).ToList();
            var deletedFiles = previousFiles.Keys.Except(currentFiles.Keys).ToList();
            var changedFiles = currentFiles.Keys
                .Intersect(previousFiles.Keys)
                .Where(f => previousFiles[f] != currentFiles[f])
                .Select(f => (Filename: f, OldHash: previousFiles[f], NewHash: currentFiles[f]))
                .ToList();

            // Fire webhook and log event if changed files detected
            if (Globals.useWebhooks && !string.IsNullOrWhiteSpace(Globals.webhookURL) && changedFiles.Count > 0)
            {
                var alert = new
                {
                    timestamp = DateTime.UtcNow.ToString("o"),
                    changed = changedFiles.Select(f => new {
                        filename = f.Filename,
                        oldHash = f.OldHash,
                        newHash = f.NewHash
                    }).ToList()
                };

                string alertMessage = JsonSerializer.Serialize(alert);
                Globals.Log($"Webhook fired: URL={Globals.webhookURL}, Payload={alertMessage}");
                await SendWebhookAlertAsync(alertMessage);
            }

            // Save current hashes for next scan
            SaveCurrentFileHashes(directory, currentFiles);
        }

        // Add this method to GenerateHash class
        private static void SaveCurrentFileHashes(string directory, Dictionary<string, string> hashes)
        {
            string filePath = System.IO.Path.Combine(directory, "previous_hashes.json");
            var json = JsonSerializer.Serialize(hashes);
            System.IO.File.WriteAllText(filePath, json, Encoding.UTF8);
        }

        // To ensure SendWebhookAlertAsync is executed, call ExampleUsage from your scan logic
        public static async Task ScanAndNotify(string directory, string hashType, string outputFormat)
        {
            Globals.Log($"Scan started for directory: {directory} with hashType: {hashType} and outputFormat: {outputFormat}");
            System.Diagnostics.Debug.WriteLine($"Scan started for directory: {directory} with hashType: {hashType} and outputFormat: {outputFormat}");

            await ExampleUsage(directory, hashType, outputFormat);

            Globals.Log("Scan completed.");
            System.Diagnostics.Debug.WriteLine("Scan completed.");
        }

        // Add this method to GenerateHash class
        private static Dictionary<string, string> LoadPreviousFileHashes(string directory, string hashType)
        {
            // Example: Load from a file named "previous_hashes.json" in the directory
            string filePath = System.IO.Path.Combine(directory, "previous_hashes.json");
            if (!System.IO.File.Exists(filePath))
                return new Dictionary<string, string>();

            var json = System.IO.File.ReadAllText(filePath, Encoding.UTF8);
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new Dictionary<string, string>();
        }

        // Add this method to GenerateHash class
        private static Dictionary<string, string> GetCurrentFileHashes(string directory, string hashType)
        {
            var files = System.IO.Directory.GetFiles(directory);
            var hashes = new Dictionary<string, string>();
            foreach (var file in files)
            {
                string filename = System.IO.Path.GetFileName(file);
                string hash = ComputeFileHash(file, hashType);
                hashes[filename] = hash;
            }
            return hashes;
        }
    }
}