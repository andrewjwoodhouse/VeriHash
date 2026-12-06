using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;
using VeriHash.UI;

namespace VeriHash
{
    public static class Globals
    {
        public const string APP_NAME = "VeriHash";
        public const string APP_VERSION = "1.0.0";
        public static string HASHTYPE = "BLAKE3";
        public static int HashFrequency = 3600;
        public static string? hashOutputFilename;
        public static string? hashOutputFormat = "JSON";
        public static string? directoryToCheck;
        public static string? logFilename;
        public static string webhookURL = "";
        public static bool useNotifications = true;
        public static bool useDesktopNotifications = true;
        public static bool useWebhooks = false;
        public static string webhookPayloadTemplate = "{\"timestamp\":\"{timestamp}\",\"files\":{files}}";
        public static int webhookMaxFiles = DefaultWebhookMaxFiles;
        public static bool useGrpc = false;
        public static string grpcEndpoint = "";
        public static string grpcMethodPath = GrpcAlertClient.DefaultMethodPath;
        public static string grpcAuthToken = "";
        public static int grpcMaxFilesPerBatch = GrpcAlertClient.DefaultMaxFilesPerBatch;

        public const int DefaultWebhookMaxFiles = 50;
        public const int MaxWebhookSummaryLength = 900;
        public static bool minimizeToTray = true;
        public static bool closeToTray = true;
        public static bool includeSubdirectories = false;
        /// <summary>0 = all subfolders (unlimited); X >= 1 = up to X subfolder levels deep.</summary>
        public static int subfolderDepth = 0;
        public static string excludePatterns = "*.tmp, ~$*, Thumbs.db, desktop.ini";
        public static bool enableRealtimeWatch = false;
        public static bool autoStartMonitoring = false;
        public static bool startMinimizedArg = false;

        public static List<string> AddedFiles { get; set; } = new();
        public static List<string> DeletedFiles { get; set; } = new();
        public static List<string> ChangedFiles { get; set; } = new();
        public static List<RenamedFile> RenamedFiles { get; set; } = new();

        public static readonly HttpClient SharedHttpClient = new()
        {
            Timeout = TimeSpan.FromSeconds(15)
        };

        /// <summary>
        /// Load persisted settings from application settings.
        /// </summary>
        public static void LoadSettings()
        {
            HashFrequency = Properties.Settings.Default.HashFrequency > 0 ? Properties.Settings.Default.HashFrequency : 3600;
            hashOutputFilename = Properties.Settings.Default.hashOutputFilename;
            hashOutputFormat = string.IsNullOrWhiteSpace(Properties.Settings.Default.hashOutputFormat)
                ? "JSON"
                : Properties.Settings.Default.hashOutputFormat;
            directoryToCheck = Properties.Settings.Default.directoryToCheck;
            logFilename = Properties.Settings.Default.logFilename;
            HASHTYPE = string.IsNullOrWhiteSpace(Properties.Settings.Default.HASHTYPE)
                ? "BLAKE3"
                : Properties.Settings.Default.HASHTYPE;
            useNotifications = Properties.Settings.Default.useNotifications;
            useDesktopNotifications = Properties.Settings.Default.useDesktopNotifications;
            useWebhooks = Properties.Settings.Default.useWebhooks;
            webhookURL = Properties.Settings.Default.webhookUrl ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(Properties.Settings.Default.webhookPayloadTemplate))
                webhookPayloadTemplate = Properties.Settings.Default.webhookPayloadTemplate;
            webhookMaxFiles = Math.Max(0, Properties.Settings.Default.webhookMaxFiles);

            useGrpc = Properties.Settings.Default.useGrpc;
            grpcEndpoint = Properties.Settings.Default.grpcEndpoint ?? string.Empty;
            grpcMethodPath = string.IsNullOrWhiteSpace(Properties.Settings.Default.grpcMethodPath)
                ? GrpcAlertClient.DefaultMethodPath
                : Properties.Settings.Default.grpcMethodPath;
            grpcAuthToken = Properties.Settings.Default.grpcAuthToken ?? string.Empty;
            grpcMaxFilesPerBatch = Math.Max(0, Properties.Settings.Default.grpcMaxFilesPerBatch);

            minimizeToTray = Properties.Settings.Default.minimizeToTray;
            closeToTray = Properties.Settings.Default.closeToTray;
            includeSubdirectories = Properties.Settings.Default.includeSubdirectories;
            subfolderDepth = Math.Max(0, Properties.Settings.Default.subfolderDepth);
            excludePatterns = Properties.Settings.Default.excludePatterns ?? string.Empty;
            enableRealtimeWatch = Properties.Settings.Default.enableRealtimeWatch;
            autoStartMonitoring = Properties.Settings.Default.autoStartMonitoring;

            if (Enum.TryParse<AppThemeMode>(Properties.Settings.Default.themeMode, true, out var savedTheme))
                Windows11Theme.Mode = savedTheme;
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
            Properties.Settings.Default.HASHTYPE = HASHTYPE;
            Properties.Settings.Default.minimizeToTray = minimizeToTray;
            Properties.Settings.Default.closeToTray = closeToTray;
            Properties.Settings.Default.includeSubdirectories = includeSubdirectories;
            Properties.Settings.Default.subfolderDepth = subfolderDepth;
            Properties.Settings.Default.excludePatterns = excludePatterns;
            Properties.Settings.Default.enableRealtimeWatch = enableRealtimeWatch;
            Properties.Settings.Default.autoStartMonitoring = autoStartMonitoring;
            Properties.Settings.Default.themeMode = Windows11Theme.Mode.ToString();
            Properties.Settings.Default.Save();
        }

        private const string StartupRunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public static bool IsRunAtWindowsStartupEnabled()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(StartupRunKeyPath, false);
                return key?.GetValue(APP_NAME) is string val && !string.IsNullOrWhiteSpace(val);
            }
            catch
            {
                return false;
            }
        }

        public static bool SetRunAtWindowsStartup(bool enabled)
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(StartupRunKeyPath, true);
                if (key == null) return false;

                if (enabled)
                {
                    string? exePath = Environment.ProcessPath;
                    if (string.IsNullOrWhiteSpace(exePath)) return false;
                    key.SetValue(APP_NAME, $"\"{exePath}\" --minimized");
                }
                else
                {
                    key.DeleteValue(APP_NAME, throwOnMissingValue: false);
                }
                return true;
            }
            catch (Exception ex)
            {
                Log($"Failed to update Windows startup setting: {ex.Message}");
                return false;
            }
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
            if (string.IsNullOrWhiteSpace(logFilename))
                return;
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

        /// <summary>
        /// Fairly caps the total number of file entries included in a webhook payload while preserving
        /// representation across deleted, changed, renamed, and added categories.
        /// </summary>
        public static (
            List<string> Added,
            List<string> Changed,
            List<RenamedFile> Renamed,
            List<string> Deleted,
            int TotalChanges,
            bool Truncated,
            int OmittedCount)
            SelectCappedFileLists(
                IReadOnlyList<string> added,
                IReadOnlyList<string> changed,
                IReadOnlyList<RenamedFile> renamed,
                IReadOnlyList<string> deleted,
                int maxFiles)
        {
            int total = added.Count + changed.Count + renamed.Count + deleted.Count;
            if (maxFiles <= 0 || total <= maxFiles)
            {
                return (
                    added.ToList(),
                    changed.ToList(),
                    renamed.ToList(),
                    deleted.ToList(),
                    total,
                    false,
                    0
                );
            }

            // Priority order for distributing slots: deleted, changed, renamed, added
            int[] sizes = { deleted.Count, changed.Count, renamed.Count, added.Count };
            int[] takes = new int[4];
            int remaining = maxFiles;

            while (remaining > 0)
            {
                int active = 0;
                for (int i = 0; i < 4; i++)
                    if (takes[i] < sizes[i]) active++;

                if (active == 0)
                    break;

                int share = Math.Max(1, remaining / active);
                for (int i = 0; i < 4 && remaining > 0; i++)
                {
                    int avail = sizes[i] - takes[i];
                    if (avail <= 0) continue;
                    int give = Math.Min(Math.Min(avail, share), remaining);
                    takes[i] += give;
                    remaining -= give;
                }
            }

            var cappedDeleted = deleted.Take(takes[0]).ToList();
            var cappedChanged = changed.Take(takes[1]).ToList();
            var cappedRenamed = renamed.Take(takes[2]).ToList();
            var cappedAdded = added.Take(takes[3]).ToList();
            int included = cappedDeleted.Count + cappedChanged.Count + cappedRenamed.Count + cappedAdded.Count;

            return (
                cappedAdded,
                cappedChanged,
                cappedRenamed,
                cappedDeleted,
                total,
                true,
                total - included
            );
        }

        /// <summary>
        /// Builds a concise, human-readable alert summary safely capped to <= MaxWebhookSummaryLength (900 chars)
        /// so Discord, PagerDuty, Slack, and Microsoft Teams field limits are never exceeded.
        /// </summary>
        public static string BuildSafeWebhookSummary(
            IReadOnlyList<string> added,
            IReadOnlyList<string> changed,
            IReadOnlyList<RenamedFile> renamed,
            IReadOnlyList<string> deleted,
            int maxLength = MaxWebhookSummaryLength)
        {
            int total = added.Count + changed.Count + renamed.Count + deleted.Count;
            if (total == 0)
                return "No file changes detected.";

            const int previewPerCategory = 5;

            static string FormatCategory(string label, IReadOnlyList<string> items, int maxPreview)
            {
                if (items.Count <= maxPreview)
                    return $"{label} ({items.Count}): {string.Join(", ", items)}";
                int extra = items.Count - maxPreview;
                return $"{label} ({items.Count}): {string.Join(", ", items.Take(maxPreview))}, +{extra} more";
            }

            var parts = new List<string>();
            if (deleted.Count > 0) parts.Add(FormatCategory("Deleted", deleted, previewPerCategory));
            if (changed.Count > 0) parts.Add(FormatCategory("Modified", changed, previewPerCategory));
            if (renamed.Count > 0)
            {
                var renamedStrings = renamed.Select(r => $"{r.From} -> {r.To}").ToList();
                parts.Add(FormatCategory("Renamed", renamedStrings, previewPerCategory));
            }
            if (added.Count > 0) parts.Add(FormatCategory("Added", added, previewPerCategory));

            string summary = string.Join(" | ", parts);

            if (summary.Length <= maxLength)
                return summary;

            // Fall back to compact counts + truncated preview guaranteed within maxLength
            var countParts = new List<string>();
            if (deleted.Count > 0) countParts.Add($"{deleted.Count} deleted");
            if (changed.Count > 0) countParts.Add($"{changed.Count} modified");
            if (renamed.Count > 0) countParts.Add($"{renamed.Count} renamed");
            if (added.Count > 0) countParts.Add($"{added.Count} added");

            string header = $"{total:N0} file change(s) ({string.Join(", ", countParts)})";
            const string suffix = "...";

            if (header.Length + suffix.Length + 3 >= maxLength)
            {
                int cut = Math.Max(0, maxLength - suffix.Length);
                return header[..Math.Min(header.Length, cut)] + suffix;
            }

            int budget = maxLength - header.Length - suffix.Length - 3; // " — "
            string preview = summary.Length > budget ? summary[..budget].TrimEnd(' ', ',', '|') : summary;
            return $"{header} — {preview}{suffix}";
        }

        /// <summary>
        /// Renders a webhook JSON payload template with properly JSON-escaped tokens:
        /// {timestamp}, {directory}, {summary} (safely capped <= 900 chars), and {files} (capped with truncation metadata).
        /// </summary>
        public static string RenderWebhookPayload(
            string? template,
            string? directory,
            IReadOnlyList<string> added,
            IReadOnlyList<string> changed,
            IReadOnlyList<RenamedFile> renamed,
            IReadOnlyList<string> deleted,
            int? maxFilesOverride = null)
        {
            string timestamp = DateTime.UtcNow.ToString("o");
            int effectiveMaxFiles = maxFilesOverride ?? webhookMaxFiles;
            var capped = SelectCappedFileLists(added, changed, renamed, deleted, effectiveMaxFiles);

            var filesSummary = new
            {
                totalChanges = capped.TotalChanges,
                truncated = capped.Truncated,
                omittedCount = capped.OmittedCount,
                counts = new
                {
                    added = added.Count,
                    changed = changed.Count,
                    renamed = renamed.Count,
                    deleted = deleted.Count
                },
                added = capped.Added,
                changed = capped.Changed,
                renamed = capped.Renamed.Select(r => new { from = r.From, to = r.To }).ToList(),
                deleted = capped.Deleted
            };
            string filesJson = JsonSerializer.Serialize(filesSummary);
            string summaryText = BuildSafeWebhookSummary(added, changed, renamed, deleted);

            string encodedTimestamp = JsonEncodedText.Encode(timestamp).ToString();
            string encodedDirectory = JsonEncodedText.Encode(directory ?? string.Empty).ToString();
            string encodedSummary = JsonEncodedText.Encode(summaryText).ToString();

            string effectiveTemplate = string.IsNullOrWhiteSpace(template)
                ? "{\"timestamp\":\"{timestamp}\",\"directory\":\"{directory}\",\"summary\":\"{summary}\",\"files\":{files}}"
                : template;

            return effectiveTemplate
                .Replace("{timestamp}", encodedTimestamp)
                .Replace("{directory}", encodedDirectory)
                .Replace("{summary}", encodedSummary)
                .Replace("{files}", filesJson);
        }

        /// <summary>
        /// Sends a webhook notification using the configured payload template when notifications and webhooks are enabled.
        /// </summary>
        public static async Task<(bool Sent, string StatusMessage)> SendWebhookAlertAsync(
            IReadOnlyList<string> added,
            IReadOnlyList<string> changed,
            IReadOnlyList<RenamedFile> renamed,
            IReadOnlyList<string> deleted,
            CancellationToken ct = default)
        {
            if (!useNotifications || !useWebhooks || string.IsNullOrWhiteSpace(webhookURL))
                return (false, "Webhook disabled");

            string jsonPayload = RenderWebhookPayload(
                webhookPayloadTemplate,
                directoryToCheck,
                added,
                changed,
                renamed,
                deleted
            );

            // Validate rendered JSON; fall back to clean structured JSON if user template produced invalid JSON
            try
            {
                using var _ = JsonDocument.Parse(jsonPayload);
            }
            catch (JsonException)
            {
                var capped = SelectCappedFileLists(added, changed, renamed, deleted, webhookMaxFiles);
                jsonPayload = JsonSerializer.Serialize(new
                {
                    timestamp = DateTime.UtcNow.ToString("o"),
                    directory = directoryToCheck ?? string.Empty,
                    alert = deleted.Count > 0 ? "FileDeleted" : renamed.Count > 0 && changed.Count == 0 && added.Count == 0 ? "FileRenamed" : "FileChangeAlert",
                    summary = BuildSafeWebhookSummary(added, changed, renamed, deleted),
                    files = new
                    {
                        totalChanges = capped.TotalChanges,
                        truncated = capped.Truncated,
                        omittedCount = capped.OmittedCount,
                        counts = new
                        {
                            added = added.Count,
                            changed = changed.Count,
                            renamed = renamed.Count,
                            deleted = deleted.Count
                        },
                        added = capped.Added,
                        changed = capped.Changed,
                        renamed = capped.Renamed.Select(r => new { from = r.From, to = r.To }).ToList(),
                        deleted = capped.Deleted
                    }
                });
            }

            try
            {
                using var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");
                using var response = await SharedHttpClient.PostAsync(webhookURL, content, ct);
                if (response.IsSuccessStatusCode)
                {
                    string msg = $"Webhook delivered (HTTP {(int)response.StatusCode})";
                    Log(msg);
                    return (true, msg);
                }

                string body = await response.Content.ReadAsStringAsync(ct);
                string err = $"Webhook failed (HTTP {(int)response.StatusCode}): {body}";
                Log(err);
                return (false, err);
            }
            catch (Exception ex)
            {
                string err = $"Webhook error: {ex.Message}";
                Log(err);
                return (false, err);
            }
        }

        /// <summary>
        /// Sends a gRPC alert over HTTP/2 + Protobuf when notifications and gRPC alerts are enabled.
        /// </summary>
        public static Task<GrpcAlertResult> SendGrpcAlertAsync(
            string directory,
            string algorithm,
            IReadOnlyList<string> added,
            IReadOnlyList<string> changed,
            IReadOnlyList<RenamedFile> renamed,
            IReadOnlyList<string> deleted,
            CancellationToken ct = default)
        {
            if (!useNotifications || !useGrpc || string.IsNullOrWhiteSpace(grpcEndpoint))
            {
                return Task.FromResult(new GrpcAlertResult
                {
                    Success = false,
                    Summary = "gRPC disabled"
                });
            }

            return GrpcAlertClient.SendAlertAsync(
                grpcEndpoint,
                grpcMethodPath,
                grpcAuthToken,
                directory,
                algorithm,
                added,
                changed,
                renamed,
                deleted,
                isTest: false,
                maxFilesPerBatch: grpcMaxFilesPerBatch,
                ct: ct
            );
        }

        /// <summary>
        /// Legacy helper kept for compatibility; honors notification & webhook flags.
        /// </summary>
        public static async Task SendWebhookIfFilesChangedAsync(IEnumerable<string> files, string alertType)
        {
            if (!useNotifications || !useWebhooks || string.IsNullOrWhiteSpace(webhookURL))
                return;

            var payload = new
            {
                timestamp = DateTime.UtcNow.ToString("o"),
                alert = alertType,
                files = files.ToArray()
            };

            await SendWebhookAsync(payload);
        }

        /// <summary>
        /// Sends a webhook with the given payload to the configured webhook URL.
        /// </summary>
        public static async Task SendWebhookAsync(object payload)
        {
            if (!useNotifications || !useWebhooks || string.IsNullOrWhiteSpace(webhookURL))
                return;

            try
            {
                using var response = await SharedHttpClient.PostAsJsonAsync(webhookURL, payload);
                response.EnsureSuccessStatusCode();
            }
            catch (Exception ex)
            {
                Log($"SendWebhookAsync error: {ex.Message}");
            }
        }

        public static Dictionary<string, string> LoadPreviousHashes(string hashFile)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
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
            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var sha = SHA512.Create();
            var hash = sha.ComputeHash(stream);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }
    }
}
