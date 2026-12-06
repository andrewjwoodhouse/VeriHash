using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;

namespace VeriHash
{
    public static class GenerateHash
    {
        private static readonly JsonSerializerOptions IndentedJsonOptions = new()
        {
            WriteIndented = true
        };

        /// <summary>
        /// Computes hashes for a directory (with optional subdirectory recursion) in a single pass.
        /// </summary>
        public static (Dictionary<string, string> Hashes, List<string> Errors) ScanDirectory(
            string directory,
            string hashType,
            bool includeSubdirectories,
            CancellationToken cancellationToken = default)
        {
            var searchOption = includeSubdirectories ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            var hashes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var errors = new List<string>();

            var enumerationOptions = new EnumerationOptions
            {
                RecurseSubdirectories = includeSubdirectories,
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
                return (hashes, errors);
            }

            foreach (var file in files)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    string? hash = ComputeFileHash(file, hashType, cancellationToken);
                    if (hash != null)
                    {
                        hashes[file] = hash;
                    }
                    else
                    {
                        errors.Add($"Skipped (locked/in use): {Path.GetRelativePath(directory, file)}");
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    errors.Add($"{Path.GetRelativePath(directory, file)}: {ex.Message}");
                    Globals.Log($"{file}: {ex.Message}");
                }
            }

            return (hashes, errors);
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
            var (hashes, _) = ScanDirectory(directory, hashType, Globals.includeSubdirectories);
            WriteHashesWithTimestamp(hashes, directory, outputFilename, hashType, outputFormat, timestamp);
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

        private static HashAlgorithm CreateAlgorithm(string hashType) =>
            (hashType ?? "SHA512").Trim().ToUpperInvariant() switch
            {
                "SHA256" => SHA256.Create(),
                "SHA512" => SHA512.Create(),
                "SHA1" => SHA1.Create(),
                _ => throw new NotSupportedException($"Hash type {hashType} is not supported.")
            };

        private static string EscapeCsv(string value)
        {
            if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            return value;
        }

        private sealed class HashResult
        {
            public string filename { get; set; } = string.Empty;
            public string hash { get; set; } = string.Empty;
            public string algorithm { get; set; } = string.Empty;
        }
    }
}