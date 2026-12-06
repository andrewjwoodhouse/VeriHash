using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Enumeration;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace VeriHash
{
    public sealed class MultiHashResult
    {
        public string FilePath { get; init; } = string.Empty;
        public long FileSizeBytes { get; init; }
        public string Sha1 { get; init; } = string.Empty;
        public string Sha256 { get; init; } = string.Empty;
        public string Sha384 { get; init; } = string.Empty;
        public string Sha512 { get; init; } = string.Empty;
        public string Sha3_256 { get; init; } = string.Empty;
        public string Sha3_512 { get; init; } = string.Empty;
        public string Blake3 { get; init; } = string.Empty;
    }

    public sealed record RenamedFile(string From, string To)
    {
        public override string ToString() => $"{From} -> {To}";
    }

    public sealed class ScanDiffResult
    {
        public List<string> Added { get; init; } = new();
        public List<string> Modified { get; init; } = new();
        public List<RenamedFile> Renamed { get; init; } = new();
        public List<string> Deleted { get; init; } = new();

        public int TotalChanges => Added.Count + Modified.Count + Renamed.Count + Deleted.Count;
    }

    public static class GenerateHash
    {
        private static readonly JsonSerializerOptions IndentedJsonOptions = new()
        {
            WriteIndented = true
        };

        /// <summary>
        /// Compares previous and current hash maps to classify added, modified, renamed (same hash, new path), and deleted files.
        /// </summary>
        public static ScanDiffResult DiffHashes(
            IReadOnlyDictionary<string, string> previousHashes,
            IReadOnlyDictionary<string, string> currentHashes,
            string baseDirectory)
        {
            var modified = currentHashes
                .Where(kvp => previousHashes.TryGetValue(kvp.Key, out var prevHash) && !string.Equals(prevHash, kvp.Value, StringComparison.OrdinalIgnoreCase))
                .Select(kvp => Path.GetRelativePath(baseDirectory, kvp.Key))
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var rawAdded = currentHashes.Keys
                .Where(k => !previousHashes.ContainsKey(k))
                .OrderBy(k => Path.GetRelativePath(baseDirectory, k), StringComparer.OrdinalIgnoreCase)
                .ToList();

            var rawDeleted = previousHashes.Keys
                .Where(k => !currentHashes.ContainsKey(k))
                .OrderBy(k => Path.GetRelativePath(baseDirectory, k), StringComparer.OrdinalIgnoreCase)
                .ToList();

            // Group deleted files by their prior hash so 1-to-1 renames/moves with identical hashes are paired deterministically
            var deletedByHash = new Dictionary<string, Queue<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var delPath in rawDeleted)
            {
                string oldHash = previousHashes[delPath];
                if (!deletedByHash.TryGetValue(oldHash, out var queue))
                {
                    queue = new Queue<string>();
                    deletedByHash[oldHash] = queue;
                }
                queue.Enqueue(delPath);
            }

            var added = new List<string>();
            var renamed = new List<RenamedFile>();

            foreach (var addPath in rawAdded)
            {
                string newHash = currentHashes[addPath];
                if (deletedByHash.TryGetValue(newHash, out var queue) && queue.Count > 0)
                {
                    string oldPath = queue.Dequeue();
                    renamed.Add(new RenamedFile(
                        Path.GetRelativePath(baseDirectory, oldPath),
                        Path.GetRelativePath(baseDirectory, addPath)
                    ));
                }
                else
                {
                    added.Add(Path.GetRelativePath(baseDirectory, addPath));
                }
            }

            var deleted = deletedByHash.Values
                .SelectMany(q => q)
                .Select(p => Path.GetRelativePath(baseDirectory, p))
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();

            return new ScanDiffResult
            {
                Added = added,
                Modified = modified,
                Renamed = renamed,
                Deleted = deleted
            };
        }

        /// <summary>
        /// Splits a comma/semicolon-separated exclusion list into trimmed wildcard patterns.
        /// </summary>
        public static List<string> ParseExcludePatterns(string? rawPatterns)
        {
            if (string.IsNullOrWhiteSpace(rawPatterns))
                return new List<string>();

            return rawPatterns
                .Split(new[] { ',', ';', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(p => p.Trim())
                .Where(p => p.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>
        /// Returns true if a relative path's filename or any parent folder segment matches an exclusion pattern.
        /// </summary>
        public static bool IsExcluded(string relativePath, IReadOnlyList<string> patterns)
        {
            if (patterns.Count == 0 || string.IsNullOrWhiteSpace(relativePath))
                return false;

            string fileName = Path.GetFileName(relativePath);
            string[] segments = relativePath.Split(
                new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
                StringSplitOptions.RemoveEmptyEntries
            );

            foreach (var pattern in patterns)
            {
                if (FileSystemName.MatchesSimpleExpression(pattern, fileName, ignoreCase: true))
                    return true;

                if (FileSystemName.MatchesSimpleExpression(pattern, relativePath, ignoreCase: true))
                    return true;

                foreach (var segment in segments)
                {
                    if (FileSystemName.MatchesSimpleExpression(pattern, segment, ignoreCase: true))
                        return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Returns the subfolder nesting depth of a relative file path (0 = root folder, 1 = immediate subfolder, etc.).
        /// </summary>
        public static int GetSubfolderDepth(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
                return 0;

            string? dir = Path.GetDirectoryName(relativePath);
            if (string.IsNullOrEmpty(dir) || dir == ".")
                return 0;

            return dir.Split(
                new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
                StringSplitOptions.RemoveEmptyEntries
            ).Length;
        }

        /// <summary>
        /// Returns true if a relative file path falls within the configured subfolder inclusion & depth limit.
        /// maxSubfolderDepth == 0 means unlimited (all subfolders) when includeSubdirectories is true.
        /// </summary>
        public static bool IsWithinSubfolderDepth(string relativePath, bool includeSubdirectories, int maxSubfolderDepth)
        {
            int depth = GetSubfolderDepth(relativePath);
            if (!includeSubdirectories)
                return depth == 0;
            if (maxSubfolderDepth <= 0)
                return true;
            return depth <= maxSubfolderDepth;
        }

        public static string FormatSubfolderScope(bool includeSubdirectories, int maxSubfolderDepth)
        {
            if (!includeSubdirectories)
                return "Top-level only";
            if (maxSubfolderDepth <= 0)
                return "All subfolders";
            return maxSubfolderDepth == 1
                ? "Subfolders (1 level deep)"
                : $"Subfolders (up to {maxSubfolderDepth} levels deep)";
        }

        /// <summary>
        /// Computes hashes for a directory (with optional subdirectory recursion, max depth, and exclusion patterns) in a single pass.
        /// </summary>
        public static (Dictionary<string, string> Hashes, List<string> Errors, int ExcludedCount) ScanDirectory(
            string directory,
            string hashType,
            bool includeSubdirectories,
            string? excludePatternsRaw = null,
            CancellationToken cancellationToken = default,
            int maxSubfolderDepth = 0)
        {
            var hashes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var errors = new List<string>();
            int excludedCount = 0;

            var patterns = ParseExcludePatterns(excludePatternsRaw ?? Globals.excludePatterns);

            var enumerationOptions = new EnumerationOptions
            {
                RecurseSubdirectories = includeSubdirectories,
                MaxRecursionDepth = !includeSubdirectories
                    ? 0
                    : (maxSubfolderDepth > 0 ? maxSubfolderDepth : int.MaxValue),
                IgnoreInaccessible = true,
                AttributesToSkip = FileAttributes.System | FileAttributes.ReparsePoint
            };

            IEnumerable<string> files;
            try
            {
                files = Directory.EnumerateFiles(directory, "*", enumerationOptions);
            }
            catch (Exception ex)
            {
                errors.Add($"Failed to enumerate directory '{directory}': {ex.Message}");
                return (hashes, errors, excludedCount);
            }

            foreach (var file in files)
            {
                cancellationToken.ThrowIfCancellationRequested();

                string relativePath = Path.GetRelativePath(directory, file);
                if (IsExcluded(relativePath, patterns))
                {
                    excludedCount++;
                    continue;
                }

                try
                {
                    string? hash = ComputeFileHash(file, hashType, cancellationToken);
                    if (hash != null)
                    {
                        hashes[file] = hash;
                    }
                    else
                    {
                        errors.Add($"Skipped (locked/in use): {relativePath}");
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    errors.Add($"{relativePath}: {ex.Message}");
                    Globals.Log($"{file}: {ex.Message}");
                }
            }

            return (hashes, errors, excludedCount);
        }

        /// <summary>
        /// Attempts to load a previous baseline from an existing JSON, CSV, or Plaintext hash snapshot file
        /// so offline changes made while VeriHash was closed are detected on the next scan.
        /// </summary>
        public static Dictionary<string, string>? LoadBaselineFromSnapshot(
            string? snapshotPath,
            string? baseDirectory,
            string expectedHashType)
        {
            if (string.IsNullOrWhiteSpace(snapshotPath) ||
                string.IsNullOrWhiteSpace(baseDirectory) ||
                !File.Exists(snapshotPath))
            {
                return null;
            }

            try
            {
                string content = File.ReadAllText(snapshotPath, Encoding.UTF8).Trim();
                if (string.IsNullOrEmpty(content))
                    return null;

                string normalizedBase = Path.GetFullPath(baseDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                var loaded = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                // JSON format
                if (content.StartsWith('{'))
                {
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("directory", out var dirProp) && dirProp.ValueKind == JsonValueKind.String)
                    {
                        string savedDir = Path.GetFullPath(dirProp.GetString() ?? string.Empty)
                            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                        if (!string.Equals(savedDir, normalizedBase, StringComparison.OrdinalIgnoreCase))
                            return null;
                    }

                    if (root.TryGetProperty("algorithm", out var algProp) && algProp.ValueKind == JsonValueKind.String)
                    {
                        if (!string.Equals(algProp.GetString(), expectedHashType, StringComparison.OrdinalIgnoreCase))
                            return null;
                    }

                    if (root.TryGetProperty("files", out var filesProp) && filesProp.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var item in filesProp.EnumerateArray())
                        {
                            string? rel = item.TryGetProperty("filename", out var fn) ? fn.GetString() : null;
                            string? hash = item.TryGetProperty("hash", out var h) ? h.GetString() : null;
                            string? alg = item.TryGetProperty("algorithm", out var a) ? a.GetString() : expectedHashType;

                            if (string.IsNullOrWhiteSpace(rel) || string.IsNullOrWhiteSpace(hash))
                                continue;
                            if (!string.Equals(alg, expectedHashType, StringComparison.OrdinalIgnoreCase))
                                return null;

                            string fullPath = Path.GetFullPath(Path.Combine(normalizedBase, rel));
                            loaded[fullPath] = hash.ToLowerInvariant();
                        }
                    }

                    return loaded.Count > 0 ? loaded : null;
                }

                // CSV format
                string[] lines = content.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                if (lines.Length >= 3 && lines[0].StartsWith("Timestamp,", StringComparison.OrdinalIgnoreCase))
                {
                    for (int i = 2; i < lines.Length; i++)
                    {
                        var cols = ParseCsvLine(lines[i]);
                        if (cols.Count < 2) continue;

                        if (cols.Count >= 3 && !string.Equals(cols[2], expectedHashType, StringComparison.OrdinalIgnoreCase))
                            return null;

                        string fullPath = Path.GetFullPath(Path.Combine(normalizedBase, cols[0]));
                        loaded[fullPath] = cols[1].ToLowerInvariant();
                    }
                    return loaded.Count > 0 ? loaded : null;
                }

                // Plaintext format
                if (lines.Length >= 2 && lines[0].StartsWith("Timestamp:", StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var line in lines.Skip(1))
                    {
                        if (line.StartsWith("Algorithm:", StringComparison.OrdinalIgnoreCase))
                        {
                            string alg = line["Algorithm:".Length..].Trim();
                            if (!string.Equals(alg, expectedHashType, StringComparison.OrdinalIgnoreCase))
                                return null;
                            continue;
                        }
                        if (line.StartsWith("Files:", StringComparison.OrdinalIgnoreCase))
                            continue;

                        int sep = line.LastIndexOf(": ", StringComparison.Ordinal);
                        if (sep <= 0) continue;

                        string rel = line[..sep].Trim();
                        string hash = line[(sep + 2)..].Trim();
                        if (string.IsNullOrWhiteSpace(rel) || string.IsNullOrWhiteSpace(hash))
                            continue;

                        string fullPath = Path.GetFullPath(Path.Combine(normalizedBase, rel));
                        loaded[fullPath] = hash.ToLowerInvariant();
                    }
                    return loaded.Count > 0 ? loaded : null;
                }
            }
            catch (Exception ex)
            {
                Globals.Log($"LoadBaselineFromSnapshot skipped: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Writes already-computed hashes atomically to disk without re-hashing every file.
        /// </summary>
        public static void WriteHashesWithTimestamp(
            IReadOnlyDictionary<string, string> hashes,
            string baseDirectory,
            string outputFilename,
            string hashType,
            string outputFormat,
            DateTime timestamp)
        {
            var outputDir = Path.GetDirectoryName(outputFilename);
            if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
                Directory.CreateDirectory(outputDir);

            string tempFile = outputFilename + ".tmp";
            var orderedEntries = hashes
                .OrderBy(kvp => kvp.Key, StringComparer.OrdinalIgnoreCase)
                .Select(kvp => (RelativeName: Path.GetRelativePath(baseDirectory, kvp.Key), Hash: kvp.Value))
                .ToList();

            string normalizedFormat = (outputFormat ?? "JSON").Trim().ToUpperInvariant();

            if (normalizedFormat == "JSON")
            {
                var scanResult = new
                {
                    timestamp = timestamp.ToString("o"),
                    algorithm = hashType,
                    directory = baseDirectory,
                    fileCount = orderedEntries.Count,
                    files = orderedEntries.Select(entry => new HashResult
                    {
                        filename = entry.RelativeName,
                        hash = entry.Hash,
                        algorithm = hashType
                    }).ToList()
                };

                string json = JsonSerializer.Serialize(scanResult, IndentedJsonOptions);
                File.WriteAllText(tempFile, json, Encoding.UTF8);
            }
            else if (normalizedFormat == "CSV")
            {
                using var writer = new StreamWriter(tempFile, false, Encoding.UTF8);
                writer.WriteLine($"Timestamp,{EscapeCsv(timestamp.ToString("O"))}");
                writer.WriteLine("Filename,Hash,Algorithm");
                foreach (var entry in orderedEntries)
                {
                    writer.WriteLine($"{EscapeCsv(entry.RelativeName)},{EscapeCsv(entry.Hash)},{EscapeCsv(hashType)}");
                }
            }
            else // Plaintext
            {
                using var writer = new StreamWriter(tempFile, false, Encoding.UTF8);
                writer.WriteLine($"Timestamp: {timestamp:O}");
                writer.WriteLine($"Algorithm: {hashType}");
                writer.WriteLine($"Files: {orderedEntries.Count}");
                writer.WriteLine();
                foreach (var entry in orderedEntries)
                {
                    writer.WriteLine($"{entry.RelativeName}: {entry.Hash}");
                }
            }

            File.Move(tempFile, outputFilename, overwrite: true);
        }

        /// <summary>
        /// Convenience overload that scans a directory and writes hashes in one pass.
        /// </summary>
        public static void WriteHashesWithTimestamp(
            string directory,
            string outputFilename,
            string hashType,
            string outputFormat,
            DateTime timestamp)
        {
            var (hashes, _, _) = ScanDirectory(directory, hashType, Globals.includeSubdirectories, Globals.excludePatterns, default, Globals.subfolderDepth);
            WriteHashesWithTimestamp(hashes, directory, outputFilename, hashType, outputFormat, timestamp);
        }

        /// <summary>
        /// Computes SHA-1, SHA-256, SHA-384, SHA-512, SHA3-256, SHA3-512, and BLAKE3 simultaneously in a single streaming read pass.
        /// </summary>
        public static async Task<MultiHashResult> ComputeAllHashesAsync(string filePath, CancellationToken cancellationToken = default)
        {
            var fileInfo = new FileInfo(filePath);
            using var sha1 = IncrementalHash.CreateHash(HashAlgorithmName.SHA1);
            using var sha256 = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            using var sha384 = IncrementalHash.CreateHash(HashAlgorithmName.SHA384);
            using var sha512 = IncrementalHash.CreateHash(HashAlgorithmName.SHA512);
            using var sha3_256 = CryptoHashes.CreateSha3_256();
            using var sha3_512 = CryptoHashes.CreateSha3_512();
            using var blake3 = CryptoHashes.CreateBlake3();

            await using var stream = new FileStream(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete,
                bufferSize: 81920,
                useAsync: true
            );

            byte[] buffer = new byte[81920];
            int bytesRead;
            while ((bytesRead = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken).ConfigureAwait(false)) > 0)
            {
                sha1.AppendData(buffer, 0, bytesRead);
                sha256.AppendData(buffer, 0, bytesRead);
                sha384.AppendData(buffer, 0, bytesRead);
                sha512.AppendData(buffer, 0, bytesRead);
                sha3_256.TransformBlock(buffer, 0, bytesRead, null, 0);
                sha3_512.TransformBlock(buffer, 0, bytesRead, null, 0);
                blake3.TransformBlock(buffer, 0, bytesRead, null, 0);
            }

            sha3_256.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
            sha3_512.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
            blake3.TransformFinalBlock(Array.Empty<byte>(), 0, 0);

            return new MultiHashResult
            {
                FilePath = filePath,
                FileSizeBytes = fileInfo.Length,
                Sha1 = Convert.ToHexString(sha1.GetHashAndReset()).ToLowerInvariant(),
                Sha256 = Convert.ToHexString(sha256.GetHashAndReset()).ToLowerInvariant(),
                Sha384 = Convert.ToHexString(sha384.GetHashAndReset()).ToLowerInvariant(),
                Sha512 = Convert.ToHexString(sha512.GetHashAndReset()).ToLowerInvariant(),
                Sha3_256 = Convert.ToHexString(sha3_256.Hash ?? Array.Empty<byte>()).ToLowerInvariant(),
                Sha3_512 = Convert.ToHexString(sha3_512.Hash ?? Array.Empty<byte>()).ToLowerInvariant(),
                Blake3 = Convert.ToHexString(blake3.Hash ?? Array.Empty<byte>()).ToLowerInvariant()
            };
        }

        /// <summary>
        /// Computes the cryptographic hash of a file with retry on transient I/O lock errors and proper algorithm disposal.
        /// </summary>
        public static string? ComputeFileHash(string filePath, string hashType, CancellationToken cancellationToken = default)
        {
            const int maxRetries = 3;
            const int delayMs = 200;

            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    using var stream = new FileStream(
                        filePath,
                        FileMode.Open,
                        FileAccess.Read,
                        FileShare.ReadWrite | FileShare.Delete,
                        bufferSize: 81920
                    );
                    using HashAlgorithm algorithm = CreateAlgorithm(hashType);
                    byte[] hashBytes = algorithm.ComputeHash(stream);
                    return Convert.ToHexString(hashBytes).ToLowerInvariant();
                }
                catch (IOException) when (attempt < maxRetries)
                {
                    if (cancellationToken.WaitHandle.WaitOne(delayMs))
                        throw new OperationCanceledException(cancellationToken);
                }
                catch (IOException)
                {
                    Globals.Log($"File skipped - in use after {maxRetries} attempts: {filePath}");
                    return null;
                }
                catch (UnauthorizedAccessException)
                {
                    Globals.Log($"File skipped - access denied: {filePath}");
                    return null;
                }
            }

            return null;
        }

        public static string NormalizeAlgorithmId(string? hashType) =>
            (string.IsNullOrWhiteSpace(hashType) ? "BLAKE3" : hashType).Trim().ToUpperInvariant() switch
            {
                "SHA1" or "SHA-1" => "SHA1",
                "SHA256" or "SHA-256" => "SHA256",
                "SHA384" or "SHA-384" => "SHA384",
                "SHA512" or "SHA-512" => "SHA512",
                "SHA3-256" or "SHA3_256" or "SHA3256" => "SHA3-256",
                "SHA3-512" or "SHA3_512" or "SHA3512" => "SHA3-512",
                "BLAKE3" => "BLAKE3",
                var other => other
            };

        public static string FormatAlgorithmDisplayName(string? hashType) =>
            NormalizeAlgorithmId(hashType) switch
            {
                "SHA1" => "SHA-1",
                "SHA256" => "SHA-256",
                "SHA384" => "SHA-384",
                "SHA512" => "SHA-512",
                "SHA3-256" => "SHA3-256",
                "SHA3-512" => "SHA3-512",
                "BLAKE3" => "BLAKE3",
                var other => other
            };

        private static HashAlgorithm CreateAlgorithm(string hashType) =>
            NormalizeAlgorithmId(hashType) switch
            {
                "SHA1" => SHA1.Create(),
                "SHA256" => SHA256.Create(),
                "SHA384" => SHA384.Create(),
                "SHA512" => SHA512.Create(),
                "SHA3-256" => CryptoHashes.CreateSha3_256(),
                "SHA3-512" => CryptoHashes.CreateSha3_512(),
                "BLAKE3" => CryptoHashes.CreateBlake3(),
                _ => throw new NotSupportedException($"Hash type {hashType} is not supported.")
            };

        private static string EscapeCsv(string value)
        {
            if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            return value;
        }

        private static List<string> ParseCsvLine(string line)
        {
            var result = new List<string>();
            var current = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQuotes)
                {
                    if (c == '"' && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else if (c == '"')
                    {
                        inQuotes = false;
                    }
                    else
                    {
                        current.Append(c);
                    }
                }
                else
                {
                    if (c == '"')
                    {
                        inQuotes = true;
                    }
                    else if (c == ',')
                    {
                        result.Add(current.ToString());
                        current.Clear();
                    }
                    else
                    {
                        current.Append(c);
                    }
                }
            }

            result.Add(current.ToString());
            return result;
        }

        private sealed class HashResult
        {
            public string filename { get; set; } = string.Empty;
            public string hash { get; set; } = string.Empty;
            public string algorithm { get; set; } = string.Empty;
        }
    }
}