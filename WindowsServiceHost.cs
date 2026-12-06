using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace VeriHash
{
    public enum WindowsServiceState
    {
        NotInstalled = 0,
        Stopped = 1,
        StartPending = 2,
        StopPending = 3,
        Running = 4,
        ContinuePending = 5,
        PausePending = 6,
        Paused = 7,
        Unknown = 99
    }

    /// <summary>
    /// Machine-wide JSON configuration stored under C:\ProgramData\VeriHash\service-config.json
    /// so the Windows Service (running in Session 0 under LocalSystem or a service account)
    /// can read settings independently of any interactive user's %LocalAppData% profile.
    /// </summary>
    public sealed class ServiceConfig
    {
        public static string DefaultConfigPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "VeriHash",
            "service-config.json"
        );

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        public string DirectoryToCheck { get; set; } = string.Empty;
        public string HashOutputFilename { get; set; } = string.Empty;
        public string HashOutputFormat { get; set; } = "JSON";
        public string LogFilename { get; set; } = string.Empty;
        public string HashType { get; set; } = "BLAKE3";
        public bool IncludeSubdirectories { get; set; }
        public int SubfolderDepth { get; set; }
        public string ExcludePatterns { get; set; } = "*.tmp, ~$*, Thumbs.db, desktop.ini";
        public bool EnableRealtimeWatch { get; set; }
        public int HashFrequencySeconds { get; set; } = 3600;

        public bool UseNotifications { get; set; } = true;
        public bool UseWebhooks { get; set; }
        public string WebhookUrl { get; set; } = string.Empty;
        public string WebhookPayloadTemplate { get; set; } = "{\"timestamp\":\"{timestamp}\",\"directory\":\"{directory}\",\"summary\":\"{summary}\",\"files\":{files}}";
        public int WebhookMaxFiles { get; set; } = Globals.DefaultWebhookMaxFiles;

        public bool UseGrpc { get; set; }
        public string GrpcEndpoint { get; set; } = string.Empty;
        public string GrpcMethodPath { get; set; } = GrpcAlertClient.DefaultMethodPath;
        public string GrpcAuthToken { get; set; } = string.Empty;
        public int GrpcMaxFilesPerBatch { get; set; } = GrpcAlertClient.DefaultMaxFilesPerBatch;

        public static ServiceConfig FromGlobals() => new()
        {
            DirectoryToCheck = Globals.directoryToCheck ?? string.Empty,
            HashOutputFilename = Globals.hashOutputFilename ?? string.Empty,
            HashOutputFormat = string.IsNullOrWhiteSpace(Globals.hashOutputFormat) ? "JSON" : Globals.hashOutputFormat,
            LogFilename = Globals.logFilename ?? string.Empty,
            HashType = GenerateHash.NormalizeAlgorithmId(Globals.HASHTYPE),
            IncludeSubdirectories = Globals.includeSubdirectories,
            SubfolderDepth = Math.Max(0, Globals.subfolderDepth),
            ExcludePatterns = Globals.excludePatterns ?? string.Empty,
            EnableRealtimeWatch = Globals.enableRealtimeWatch,
            HashFrequencySeconds = Math.Max(1, Globals.HashFrequency),
            UseNotifications = Globals.useNotifications,
            UseWebhooks = Globals.useWebhooks,
            WebhookUrl = Globals.webhookURL ?? string.Empty,
            WebhookPayloadTemplate = Globals.webhookPayloadTemplate ?? string.Empty,
            WebhookMaxFiles = Math.Max(0, Globals.webhookMaxFiles),
            UseGrpc = Globals.useGrpc,
            GrpcEndpoint = Globals.grpcEndpoint ?? string.Empty,
            GrpcMethodPath = string.IsNullOrWhiteSpace(Globals.grpcMethodPath) ? GrpcAlertClient.DefaultMethodPath : Globals.grpcMethodPath,
            GrpcAuthToken = Globals.grpcAuthToken ?? string.Empty,
            GrpcMaxFilesPerBatch = Math.Max(0, Globals.grpcMaxFilesPerBatch)
        };

        public void ApplyToGlobals()
        {
            Globals.directoryToCheck = DirectoryToCheck;
            Globals.hashOutputFilename = HashOutputFilename;
            Globals.hashOutputFormat = string.IsNullOrWhiteSpace(HashOutputFormat) ? "JSON" : HashOutputFormat;
            Globals.logFilename = LogFilename;
            Globals.HASHTYPE = GenerateHash.NormalizeAlgorithmId(HashType);
            Globals.includeSubdirectories = IncludeSubdirectories;
            Globals.subfolderDepth = Math.Max(0, SubfolderDepth);
            Globals.excludePatterns = ExcludePatterns ?? string.Empty;
            Globals.enableRealtimeWatch = EnableRealtimeWatch;
            Globals.HashFrequency = Math.Max(1, HashFrequencySeconds);
            Globals.useNotifications = UseNotifications;
            Globals.useDesktopNotifications = false; // Session 0 services have no interactive desktop
            Globals.useWebhooks = UseWebhooks;
            Globals.webhookURL = WebhookUrl ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(WebhookPayloadTemplate))
                Globals.webhookPayloadTemplate = WebhookPayloadTemplate;
            Globals.webhookMaxFiles = Math.Max(0, WebhookMaxFiles);
            Globals.useGrpc = UseGrpc;
            Globals.grpcEndpoint = GrpcEndpoint ?? string.Empty;
            Globals.grpcMethodPath = string.IsNullOrWhiteSpace(GrpcMethodPath) ? GrpcAlertClient.DefaultMethodPath : GrpcMethodPath;
            Globals.grpcAuthToken = GrpcAuthToken ?? string.Empty;
            Globals.grpcMaxFilesPerBatch = Math.Max(0, GrpcMaxFilesPerBatch);
        }

        public void SaveToFile(string path)
        {
            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            string tempPath = path + ".tmp";
            string json = JsonSerializer.Serialize(this, JsonOptions);
            File.WriteAllText(tempPath, json, Encoding.UTF8);
            File.Move(tempPath, path, overwrite: true);
        }

        public static ServiceConfig LoadFromFile(string path)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException($"Service configuration file not found: {path}", path);

            string json = File.ReadAllText(path, Encoding.UTF8);
            var cfg = JsonSerializer.Deserialize<ServiceConfig>(json, JsonOptions);
            return cfg ?? throw new InvalidDataException($"Invalid service configuration JSON in '{path}'.");
        }
    }

    /// <summary>
    /// Headless file integrity monitoring engine shared by Windows Service mode (--service)
    /// and interactive console server mode (--console). Zero WinForms or Session 0 UI dependencies.
    /// </summary>
    public sealed class HeadlessMonitorRunner : IDisposable
    {
        private readonly string _configPath;
        private readonly Action<string>? _consoleOut;
        private readonly SemaphoreSlim _scanLock = new(1, 1);
        private Dictionary<string, string> _previousHashes = new(StringComparer.OrdinalIgnoreCase);
        private bool _isFirstScan = true;
        private System.Timers.Timer? _scanTimer;
        private System.Timers.Timer? _realtimeDebounceTimer;
        private FileSystemWatcher? _fileWatcher;
        private CancellationToken _stopToken;

        public HeadlessMonitorRunner(string configPath, Action<string>? consoleOut = null)
        {
            _configPath = configPath;
            _consoleOut = consoleOut;
        }

        private void WriteInfo(string message)
        {
            Globals.Log($"[Service] {message}");
            _consoleOut?.Invoke($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}");
        }

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            _stopToken = cancellationToken;

            ServiceConfig config;
            try
            {
                config = ServiceConfig.LoadFromFile(_configPath);
                config.ApplyToGlobals();
            }
            catch (Exception ex)
            {
                WriteInfo($"Failed to load service configuration '{_configPath}': {ex.Message}");
                throw;
            }

            if (string.IsNullOrWhiteSpace(Globals.directoryToCheck) || !Directory.Exists(Globals.directoryToCheck))
            {
                string err = $"Monitored directory is missing or does not exist: '{Globals.directoryToCheck}'.";
                WriteInfo(err);
                throw new DirectoryNotFoundException(err);
            }

            if (string.IsNullOrWhiteSpace(Globals.hashOutputFilename))
            {
                string err = "Hash output filename is not configured in service-config.json.";
                WriteInfo(err);
                throw new InvalidOperationException(err);
            }

            WriteInfo($"VeriHash service starting. Folder='{Globals.directoryToCheck}', Algorithm={Globals.HASHTYPE}, Scope={GenerateHash.FormatSubfolderScope(Globals.includeSubdirectories, Globals.subfolderDepth)}, Mode={(Globals.enableRealtimeWatch ? "Real-time Watch" : $"Scheduled ({Globals.HashFrequency}s)")}.");

            var restored = GenerateHash.LoadBaselineFromSnapshot(
                Globals.hashOutputFilename,
                Globals.directoryToCheck,
                Globals.HASHTYPE
            );
            if (restored != null && restored.Count > 0)
            {
                _previousHashes = restored;
                _isFirstScan = false;
                WriteInfo($"Restored previous baseline ({restored.Count:N0} file(s)) from snapshot.");
            }

            // Start watcher or interval timer
            if (Globals.enableRealtimeWatch)
            {
                StartRealtimeWatcher();
            }
            else
            {
                int intervalSec = Math.Max(1, Globals.HashFrequency);
                _scanTimer = new System.Timers.Timer(intervalSec * 1000.0) { AutoReset = true };
                _scanTimer.Elapsed += (_, _) => _ = ExecuteScanAsync(isRealtime: false);
                _scanTimer.Start();
            }

            // Run initial baseline/verification scan immediately
            await ExecuteScanAsync(isRealtime: false).ConfigureAwait(false);

            // Wait until SCM Stop/Shutdown or Ctrl+C
            try
            {
                await Task.Delay(Timeout.Infinite, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Expected on clean shutdown
            }
            finally
            {
                StopWatchers();
                WriteInfo("VeriHash service stopped cleanly.");
            }
        }

        private void StartRealtimeWatcher()
        {
            _realtimeDebounceTimer = new System.Timers.Timer(1500) { AutoReset = false };
            _realtimeDebounceTimer.Elapsed += (_, _) => _ = ExecuteScanAsync(isRealtime: true);

            _fileWatcher = new FileSystemWatcher(Globals.directoryToCheck!)
            {
                IncludeSubdirectories = Globals.includeSubdirectories,
                InternalBufferSize = 65536,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.CreationTime
            };

            FileSystemEventHandler onFs = (_, e) => OnFsEvent(e.FullPath);
            RenamedEventHandler onRename = (_, e) => OnFsEvent(e.FullPath);

            _fileWatcher.Created += onFs;
            _fileWatcher.Changed += onFs;
            _fileWatcher.Deleted += onFs;
            _fileWatcher.Renamed += onRename;
            _fileWatcher.Error += (_, errArgs) =>
            {
                WriteInfo($"Real-time watcher warning: {errArgs.GetException()?.Message ?? "unknown error"} — running fallback scan.");
                _ = ExecuteScanAsync(isRealtime: true);
            };
            _fileWatcher.EnableRaisingEvents = true;
            WriteInfo("Real-time filesystem watcher active (1.5s debounce).");
        }

        private void OnFsEvent(string fullPath)
        {
            if (string.IsNullOrWhiteSpace(Globals.directoryToCheck)) return;
            string rel = Path.GetRelativePath(Globals.directoryToCheck, fullPath);
            if (!GenerateHash.IsWithinSubfolderDepth(rel, Globals.includeSubdirectories, Globals.subfolderDepth))
                return;
            var patterns = GenerateHash.ParseExcludePatterns(Globals.excludePatterns);
            if (GenerateHash.IsExcluded(rel, patterns))
                return;

            if (_realtimeDebounceTimer != null)
            {
                _realtimeDebounceTimer.Stop();
                _realtimeDebounceTimer.Start();
            }
        }

        private async Task ExecuteScanAsync(bool isRealtime)
        {
            if (_stopToken.IsCancellationRequested)
                return;

            bool acquired = false;
            try
            {
                acquired = await _scanLock.WaitAsync(0, _stopToken).ConfigureAwait(false);
                if (!acquired)
                    return;

                string directory = Globals.directoryToCheck!;
                string outputFile = Globals.hashOutputFilename!;
                string hashType = Globals.HASHTYPE;
                string outputFormat = string.IsNullOrWhiteSpace(Globals.hashOutputFormat) ? "JSON" : Globals.hashOutputFormat;

                var sw = Stopwatch.StartNew();
                var (currentHashes, scanErrors, _) = GenerateHash.ScanDirectory(
                    directory,
                    hashType,
                    Globals.includeSubdirectories,
                    Globals.excludePatterns,
                    _stopToken,
                    Globals.subfolderDepth
                );
                _stopToken.ThrowIfCancellationRequested();

                GenerateHash.WriteHashesWithTimestamp(currentHashes, directory, outputFile, hashType, outputFormat, DateTime.Now);
                sw.Stop();

                var diff = GenerateHash.DiffHashes(_previousHashes, currentHashes, directory);
                if (!_isFirstScan && isRealtime && diff.TotalChanges == 0 && scanErrors.Count == 0)
                    return;

                _previousHashes = currentHashes;
                bool captureBaseline = _isFirstScan;
                if (_isFirstScan)
                    _isFirstScan = false;

                if (captureBaseline)
                {
                    WriteInfo($"Baseline captured — {currentHashes.Count:N0} file(s) indexed with {hashType} ({sw.ElapsedMilliseconds}ms).");
                    return;
                }

                if (diff.TotalChanges > 0)
                {
                    const int maxLogPerCategory = 20;
                    static string Fmt(string label, IReadOnlyList<string> items) =>
                        items.Count <= maxLogPerCategory
                            ? $"{label} ({items.Count}): {string.Join(", ", items)}"
                            : $"{label} ({items.Count:N0}): {string.Join(", ", items.Take(maxLogPerCategory))} (+{items.Count - maxLogPerCategory:N0} more)";

                    var lines = new List<string>();
                    if (diff.Added.Count > 0) lines.Add(Fmt("Added", diff.Added));
                    if (diff.Modified.Count > 0) lines.Add(Fmt("Modified", diff.Modified));
                    if (diff.Renamed.Count > 0)
                    {
                        var renPreview = diff.Renamed.Take(maxLogPerCategory).Select(r => $"{r.From} -> {r.To}").ToList();
                        lines.Add(diff.Renamed.Count <= maxLogPerCategory
                            ? $"Renamed ({diff.Renamed.Count}): {string.Join(", ", renPreview)}"
                            : $"Renamed ({diff.Renamed.Count:N0}): {string.Join(", ", renPreview)} (+{diff.Renamed.Count - maxLogPerCategory:N0} more)");
                    }
                    if (diff.Deleted.Count > 0) lines.Add(Fmt("Deleted", diff.Deleted));

                    WriteInfo($"Integrity changes detected ({diff.TotalChanges:N0} total, {sw.ElapsedMilliseconds}ms): {string.Join(" | ", lines)}");

                    if (Globals.useNotifications)
                    {
                        var tasks = new List<Task>();
                        if (Globals.useWebhooks && !string.IsNullOrWhiteSpace(Globals.webhookURL))
                        {
                            tasks.Add(Task.Run(async () =>
                            {
                                var r = await Globals.SendWebhookAlertAsync(diff.Added, diff.Modified, diff.Renamed, diff.Deleted, _stopToken).ConfigureAwait(false);
                                _consoleOut?.Invoke($"  Webhook: {r.StatusMessage}");
                            }, _stopToken));
                        }
                        if (Globals.useGrpc && !string.IsNullOrWhiteSpace(Globals.grpcEndpoint))
                        {
                            tasks.Add(Task.Run(async () =>
                            {
                                var r = await Globals.SendGrpcAlertAsync(directory, hashType, diff.Added, diff.Modified, diff.Renamed, diff.Deleted, _stopToken).ConfigureAwait(false);
                                _consoleOut?.Invoke($"  gRPC: {r.Summary}");
                            }, _stopToken));
                        }
                        if (tasks.Count > 0)
                            await Task.WhenAll(tasks).ConfigureAwait(false);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Stopping cleanly
            }
            catch (Exception ex)
            {
                WriteInfo($"Scan error: {ex.Message}");
            }
            finally
            {
                if (acquired)
                    _scanLock.Release();
            }
        }

        private void StopWatchers()
        {
            if (_scanTimer != null)
            {
                _scanTimer.Stop();
                _scanTimer.Dispose();
                _scanTimer = null;
            }
            if (_fileWatcher != null)
            {
                _fileWatcher.EnableRaisingEvents = false;
                _fileWatcher.Dispose();
                _fileWatcher = null;
            }
            if (_realtimeDebounceTimer != null)
            {
                _realtimeDebounceTimer.Stop();
                _realtimeDebounceTimer.Dispose();
                _realtimeDebounceTimer = null;
            }
        }

        public void Dispose()
        {
            StopWatchers();
            _scanLock.Dispose();
        }
    }

    /// <summary>
    /// Native Windows Service Control Manager (SCM) host and installer/controller using advapi32.dll
    /// and sc.exe with zero external NuGet dependencies.
    /// </summary>
    public static class WindowsServiceHost
    {
        public const string ServiceName = "VeriHashService";
        public const string DisplayName = "VeriHash File Integrity Monitor";
        public const string Description = "Monitors configured folders for unauthorized file additions, modifications, renames, and deletions using cryptographic hashes and dispatches Webhook/gRPC alerts.";

        private const uint SERVICE_WIN32_OWN_PROCESS = 0x00000010;
        private const uint SERVICE_ACCEPT_STOP = 0x00000001;
        private const uint SERVICE_ACCEPT_SHUTDOWN = 0x00000004;

        private const uint SERVICE_STOPPED = 0x00000001;
        private const uint SERVICE_START_PENDING = 0x00000002;
        private const uint SERVICE_STOP_PENDING = 0x00000003;
        private const uint SERVICE_RUNNING = 0x00000004;

        private const uint SERVICE_CONTROL_STOP = 0x00000001;
        private const uint SERVICE_CONTROL_INTERROGATE = 0x00000004;
        private const uint SERVICE_CONTROL_SHUTDOWN = 0x00000005;

        private const uint SC_MANAGER_CONNECT = 0x0001;
        private const uint SERVICE_QUERY_STATUS = 0x0004;

        [StructLayout(LayoutKind.Sequential)]
        private struct SERVICE_STATUS
        {
            public uint dwServiceType;
            public uint dwCurrentState;
            public uint dwControlsAccepted;
            public uint dwWin32ExitCode;
            public uint dwServiceSpecificExitCode;
            public uint dwCheckPoint;
            public uint dwWaitHint;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SERVICE_TABLE_ENTRY
        {
            public string? lpServiceName;
            public ServiceMainCallback? lpServiceProc;
        }

        private delegate void ServiceMainCallback(uint dwNumServicesArgs, IntPtr lpServiceArgVectors);
        private delegate uint ServiceControlHandlerEx(uint dwControl, uint dwEventType, IntPtr lpEventData, IntPtr lpContext);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool StartServiceCtrlDispatcherW([In] SERVICE_TABLE_ENTRY[] lpServiceStartTable);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr RegisterServiceCtrlHandlerExW(string lpServiceName, ServiceControlHandlerEx lpHandlerProc, IntPtr lpContext);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool SetServiceStatus(IntPtr hServiceStatus, ref SERVICE_STATUS lpServiceStatus);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr OpenSCManagerW(string? lpMachineName, string? lpDatabaseName, uint dwDesiredAccess);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr OpenServiceW(IntPtr hSCManager, string lpServiceName, uint dwDesiredAccess);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool QueryServiceStatus(IntPtr hService, out SERVICE_STATUS lpServiceStatus);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool CloseServiceHandle(IntPtr hSCObject);

        // Keep delegates alive for the entire lifetime of the Windows Service
        private static ServiceMainCallback? _serviceMainDelegate;
        private static ServiceControlHandlerEx? _controlHandlerDelegate;
        private static IntPtr _statusHandle = IntPtr.Zero;
        private static SERVICE_STATUS _serviceStatus;
        private static CancellationTokenSource? _serviceCts;
        private static string _activeConfigPath = ServiceConfig.DefaultConfigPath;

        /// <summary>
        /// Entry point when VeriHash.exe is launched by Windows SCM with --service.
        /// </summary>
        public static int RunAsWindowsService(string? configPath)
        {
            _activeConfigPath = string.IsNullOrWhiteSpace(configPath) ? ServiceConfig.DefaultConfigPath : configPath;
            _serviceMainDelegate = ServiceMain;

            var table = new SERVICE_TABLE_ENTRY[]
            {
                new() { lpServiceName = ServiceName, lpServiceProc = _serviceMainDelegate },
                new() { lpServiceName = null, lpServiceProc = null }
            };

            if (!StartServiceCtrlDispatcherW(table))
            {
                int err = Marshal.GetLastWin32Error();
                Globals.Log($"StartServiceCtrlDispatcher failed (Win32 error {err}). Use --console to run interactively outside SCM.");
                return err != 0 ? err : 1;
            }

            return 0;
        }

        private static void ServiceMain(uint dwNumServicesArgs, IntPtr lpServiceArgVectors)
        {
            _controlHandlerDelegate = ControlHandler;
            _statusHandle = RegisterServiceCtrlHandlerExW(ServiceName, _controlHandlerDelegate, IntPtr.Zero);
            if (_statusHandle == IntPtr.Zero)
                return;

            _serviceStatus = new SERVICE_STATUS
            {
                dwServiceType = SERVICE_WIN32_OWN_PROCESS,
                dwCurrentState = SERVICE_START_PENDING,
                dwControlsAccepted = 0,
                dwWin32ExitCode = 0,
                dwServiceSpecificExitCode = 0,
                dwCheckPoint = 1,
                dwWaitHint = 10000
            };
            SetServiceStatus(_statusHandle, ref _serviceStatus);

            _serviceCts = new CancellationTokenSource();
            uint exitCode = 0;

            try
            {
                _serviceStatus.dwCurrentState = SERVICE_RUNNING;
                _serviceStatus.dwControlsAccepted = SERVICE_ACCEPT_STOP | SERVICE_ACCEPT_SHUTDOWN;
                _serviceStatus.dwCheckPoint = 0;
                _serviceStatus.dwWaitHint = 0;
                SetServiceStatus(_statusHandle, ref _serviceStatus);

                using var runner = new HeadlessMonitorRunner(_activeConfigPath);
                runner.RunAsync(_serviceCts.Token).GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                Globals.Log($"[Service] Fatal error: {ex.Message}");
                exitCode = 1;
            }
            finally
            {
                _serviceStatus.dwCurrentState = SERVICE_STOPPED;
                _serviceStatus.dwControlsAccepted = 0;
                _serviceStatus.dwWin32ExitCode = exitCode;
                _serviceStatus.dwCheckPoint = 0;
                _serviceStatus.dwWaitHint = 0;
                SetServiceStatus(_statusHandle, ref _serviceStatus);
                _serviceCts?.Dispose();
                _serviceCts = null;
            }
        }

        private static uint ControlHandler(uint dwControl, uint dwEventType, IntPtr lpEventData, IntPtr lpContext)
        {
            switch (dwControl)
            {
                case SERVICE_CONTROL_STOP:
                case SERVICE_CONTROL_SHUTDOWN:
                    _serviceStatus.dwCurrentState = SERVICE_STOP_PENDING;
                    _serviceStatus.dwWaitHint = 10000;
                    _serviceStatus.dwCheckPoint = 1;
                    SetServiceStatus(_statusHandle, ref _serviceStatus);
                    try { _serviceCts?.Cancel(); } catch (ObjectDisposedException) { }
                    return 0;

                case SERVICE_CONTROL_INTERROGATE:
                    SetServiceStatus(_statusHandle, ref _serviceStatus);
                    return 0;

                default:
                    return 120; // ERROR_CALL_NOT_IMPLEMENTED
            }
        }

        /// <summary>
        /// Queries the live Windows Service status without requiring administrator privileges.
        /// </summary>
        public static WindowsServiceState QueryState()
        {
            IntPtr scm = OpenSCManagerW(null, null, SC_MANAGER_CONNECT);
            if (scm == IntPtr.Zero)
                return WindowsServiceState.Unknown;

            try
            {
                IntPtr svc = OpenServiceW(scm, ServiceName, SERVICE_QUERY_STATUS);
                if (svc == IntPtr.Zero)
                    return WindowsServiceState.NotInstalled;

                try
                {
                    if (QueryServiceStatus(svc, out var status))
                    {
                        return status.dwCurrentState switch
                        {
                            SERVICE_STOPPED => WindowsServiceState.Stopped,
                            SERVICE_START_PENDING => WindowsServiceState.StartPending,
                            SERVICE_STOP_PENDING => WindowsServiceState.StopPending,
                            SERVICE_RUNNING => WindowsServiceState.Running,
                            5 => WindowsServiceState.ContinuePending,
                            6 => WindowsServiceState.PausePending,
                            7 => WindowsServiceState.Paused,
                            _ => WindowsServiceState.Unknown
                        };
                    }
                    return WindowsServiceState.Unknown;
                }
                finally
                {
                    CloseServiceHandle(svc);
                }
            }
            finally
            {
                CloseServiceHandle(scm);
            }
        }

        /// <summary>
        /// Installs or updates the Windows Service (must be executed in an elevated administrator process).
        /// </summary>
        public static (bool Success, string Message) InstallOrUpdateElevated(string? sourceConfigPath, string? targetConfigPath, bool startAfterInstall)
        {
            try
            {
                string targetCfg = string.IsNullOrWhiteSpace(targetConfigPath) ? ServiceConfig.DefaultConfigPath : targetConfigPath;
                if (!string.IsNullOrWhiteSpace(sourceConfigPath) && File.Exists(sourceConfigPath))
                {
                    var cfg = ServiceConfig.LoadFromFile(sourceConfigPath);
                    cfg.SaveToFile(targetCfg);
                }
                else if (!File.Exists(targetCfg))
                {
                    Globals.LoadSettings();
                    ServiceConfig.FromGlobals().SaveToFile(targetCfg);
                }

                string? exePath = Environment.ProcessPath;
                if (string.IsNullOrWhiteSpace(exePath))
                    return (false, "Unable to determine VeriHash executable path.");

                string binPathArg = $"\\\"{exePath}\\\" --service --config \\\"{targetCfg}\\\"";
                var state = QueryState();

                if (state == WindowsServiceState.NotInstalled)
                {
                    var createRes = RunSc($"create {ServiceName} binPath= \"{binPathArg}\" start= auto DisplayName= \"{DisplayName}\"");
                    if (!createRes.Success)
                        return (false, $"sc create failed: {createRes.Output}");
                }
                else
                {
                    var cfgRes = RunSc($"config {ServiceName} binPath= \"{binPathArg}\" start= auto DisplayName= \"{DisplayName}\"");
                    if (!cfgRes.Success)
                        return (false, $"sc config failed: {cfgRes.Output}");
                }

                RunSc($"description {ServiceName} \"{Description}\"");
                RunSc($"failure {ServiceName} reset= 86400 actions= restart/5000/restart/15000/restart/30000");

                if (startAfterInstall)
                {
                    if (QueryState() == WindowsServiceState.Running)
                    {
                        var stopRes = StopElevated();
                        if (!stopRes.Success)
                            return stopRes;
                    }
                    return StartElevated();
                }

                return (true, "VeriHash Windows Service installed and configured.");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        public static (bool Success, string Message) StartElevated()
        {
            if (QueryState() == WindowsServiceState.Running)
                return (true, "Service is already running.");

            var res = RunSc($"start {ServiceName}");
            if (!res.Success)
                return (false, $"Failed to start service: {res.Output}");

            WaitForState(WindowsServiceState.Running, TimeSpan.FromSeconds(15));
            return (QueryState() == WindowsServiceState.Running, "VeriHash service started.");
        }

        public static (bool Success, string Message) StopElevated()
        {
            var state = QueryState();
            if (state == WindowsServiceState.NotInstalled || state == WindowsServiceState.Stopped)
                return (true, "Service is already stopped.");

            var res = RunSc($"stop {ServiceName}");
            if (!res.Success)
                return (false, $"Failed to stop service: {res.Output}");

            WaitForState(WindowsServiceState.Stopped, TimeSpan.FromSeconds(15));
            return (QueryState() == WindowsServiceState.Stopped, "VeriHash service stopped.");
        }

        public static (bool Success, string Message) UninstallElevated()
        {
            var state = QueryState();
            if (state == WindowsServiceState.NotInstalled)
                return (true, "Service is not installed.");

            if (state == WindowsServiceState.Running || state == WindowsServiceState.StartPending)
            {
                StopElevated();
            }

            var res = RunSc($"delete {ServiceName}");
            if (!res.Success)
                return (false, $"Failed to delete service: {res.Output}");

            WaitForState(WindowsServiceState.NotInstalled, TimeSpan.FromSeconds(10));
            return (true, "VeriHash Windows Service uninstalled.");
        }

        /// <summary>
        /// Launches VeriHash.exe elevated (UAC prompt) to run a service administration command.
        /// </summary>
        public static (bool Success, string Message) RunElevatedSelfCommand(string arguments)
        {
            string? exePath = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(exePath))
                return (false, "Unable to locate VeriHash executable.");

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = exePath,
                    Arguments = arguments,
                    UseShellExecute = true,
                    Verb = "runas"
                };

                using var proc = Process.Start(psi);
                if (proc == null)
                    return (false, "Failed to launch elevated helper process.");

                proc.WaitForExit();
                return proc.ExitCode == 0
                    ? (true, "Service command completed successfully.")
                    : (false, $"Service command failed (exit code {proc.ExitCode}). Check log or Event Viewer for details.");
            }
            catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
            {
                return (false, "Administrator permission (UAC) was cancelled.");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        private static void WaitForState(WindowsServiceState desired, TimeSpan timeout)
        {
            var sw = Stopwatch.StartNew();
            while (sw.Elapsed < timeout)
            {
                if (QueryState() == desired)
                    return;
                Thread.Sleep(250);
            }
        }

        private static (bool Success, string Output) RunSc(string args)
        {
            var psi = new ProcessStartInfo
            {
                FileName = "sc.exe",
                Arguments = args,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using var proc = Process.Start(psi)!;
            string stdout = proc.StandardOutput.ReadToEnd();
            string stderr = proc.StandardError.ReadToEnd();
            proc.WaitForExit();

            string combined = (stdout + "\n" + stderr).Trim();
            return (proc.ExitCode == 0, combined);
        }
    }
}

