<div align="center">
  <img src="Resources/verihash.png" alt="VeriHash Logo" width="160" />
  <h1>VeriHash</h1>
  <p><strong>Cryptographic file integrity monitoring, checksum verification &amp; real-time alerts for Windows 11</strong></p>

  <p>
    <img alt="Platform" src="https://img.shields.io/badge/platform-Windows%2011-0067C0?style=flat-square&logo=windows11" />
    <img alt=".NET 10 LTS" src="https://img.shields.io/badge/.NET-10.0%20LTS-512BD4?style=flat-square&logo=dotnet" />
    <img alt="License" src="https://img.shields.io/badge/license-MIT-0F7B0F?style=flat-square" />
  </p>
</div>

---

## Overview

**VeriHash** is a native Windows 11 desktop File Integrity Monitoring (FIM) application built with C# and .NET 10 LTS. It protects directories against unauthorized or unexpected changes by computing cryptographic hashes (**BLAKE3**, **SHA3-512**, **SHA3-256**, **SHA-512**, **SHA-384**, **SHA-256**, or **SHA-1**), maintaining persistent baselines across restarts, detecting **added**, **modified**, **renamed**, and **deleted** files, exporting atomic snapshots, and dispatching alerts via **Windows 11 Desktop Notifications**, **HTTP JSON Webhooks**, and **gRPC (HTTP/2 + Protobuf)**.

It also includes a built-in **Verify File** checksum tool for quickly hashing and validating individual files via drag-and-drop.

---

## Security Considerations

VeriHash is designed to detect unauthorized or unexpected file changes. It does not prevent modifications from occurring. For maximum protection, store baseline snapshots and logs in locations with restricted permissions and use HTTPS-secured webhook or gRPC endpoints. Administrators with sufficient privileges may be able to modify both monitored files and baseline data, so VeriHash should be used as part of a broader security monitoring strategy.


---

## Key Features

### Cryptographic Monitoring & Persistent Baselines
- **Multi-Algorithm Support:** Hash files with **BLAKE3**, **SHA3-512**, **SHA3-256**, **SHA-512**, **SHA-384**, **SHA-256**, or **SHA-1** in a single streaming pass with retry handling for transiently locked files (`FileShare.ReadWrite`). SHA-3 automatically uses native OS CNG support on Windows 11 24H2+ with a built-in FIPS 202 fallback for older Windows builds.
- **Persistent Baseline Across Restarts:** Automatically reloads the previous hash snapshot (`JSON`, `CSV`, or `Plaintext`) on launch so changes made while VeriHash was closed or during a reboot are caught on the next scan.
- **Granular Change Detection:** Separately tracks and color-codes **added**, **modified**, **renamed** (1-to-1 matched by identical cryptographic hash), and **deleted** files using relative paths.
- **Recursive Subfolder Scanning with Depth Control:** Optionally monitor nested subdirectories with configurable **Subfolder Depth** (**All Subfolders** or a custom depth of `1`–`999` levels deep) enforced by both directory scans and real-time watch, plus automatic path validation preventing placing the hash snapshot or log file inside the monitored tree.
- **Wildcard Exclusion Filters:** Ignore noisy temporary or metadata files and folders (e.g., `*.tmp, ~$*, Thumbs.db, desktop.ini, .git, node_modules`).

### Two Clean Monitoring Modes
- **Scheduled Scans:** Run thread-safe background scans on a fixed interval (`15 min`, `1 hour`, `6 hours`, or `24 hours`) with a live next-scan countdown — recommended for network shares (SMB/NAS), cloud-synced folders, or busy directories.
- **Real-Time Watch:** Uses a debounced Windows `FileSystemWatcher` (1.5s settle window) for near-instant change alerts with minimal idle CPU and disk usage — ideal for local NTFS folders.
- **On-Demand Scanning:** Trigger an immediate check anytime via **Scan Now** (`F5`) from the main dashboard or system tray menu.

### Multi-Channel Alerts (Desktop, Webhooks & gRPC)
- **Windows 11 Desktop Notifications:** Non-focus-stealing Fluent toast alerts when minimized or running in the system tray, showing change counts, affected filenames, and quick **Open VeriHash** / **Dismiss** actions, plus a built-in **Test Desktop Notification** button.
- **HTTP JSON Webhooks:** Delivers HTTP/HTTPS `POST` JSON alerts with built-in **Payload Presets** (**Default**, **PagerDuty Change Event v2**, **Microsoft Teams Adaptive Card**, **Slack**, **Discord**, and **Splunk HEC / SIEM**), JSON-safe template tokens, a **Test Webhook** validator, and a live response viewer.
- **gRPC Alerts (HTTP/2 + Protobuf):** Sends strongly-typed `FileAlertRequest` Protobuf v3 messages over native .NET 10 HTTP/2 (`https://` h2 or `http://` h2c) with zero third-party gRPC dependencies, editable Service/Method fields, optional `Authorization: Bearer` metadata, an in-app beginner guide, live **View / Export Schema...** `.proto` exporter, and a built-in **Test gRPC** validator.

### Single-File Checksum Verifier (`Verify File`)
- **Drag & Drop or Browse:** Drop any file onto the **Verify File** dialog to compute **BLAKE3, SHA3-512, SHA3-256, SHA-512, SHA-384, SHA-256, and SHA-1** simultaneously in one streaming read pass.
- **Instant Checksum Matching:** Paste an expected hash to get live **Verified Match** (with auto-detected algorithm) or **Mismatch** feedback, plus one-click **Copy** buttons for each checksum.

### Startup, System Tray & Modern Windows 11 Fluent UI
- **Windows System Tray & Startup:** Supports **Start with Windows** (launches minimized via `--minimized`), **Auto-start Monitoring**, **Minimize to Tray**, **Close to Tray**, live tray status badges (plain icon when idle, **green dot** when monitoring is active, **red dot** on unread change alerts, plus live tooltip & context menu status), and clean **Exit** (`Ctrl+Q` or top bar / tray menu) with confirmation while monitoring.
- **Atomic Snapshots & Session Reports:** Writes hash snapshots atomically in **JSON**, **CSV**, or **Plaintext**, maintains a persistent timestamped log file, and supports one-click **Export Report** from the live activity console.
- **Windows 11 Fluent Design:** Native rounded corners and DWM title bar chrome (`dwmapi.dll`), **System / Light / Dark** theme selector in Settings, high-DPI (`PerMonitorV2`) responsive layouts, and custom WinUI 3–styled controls.

---

## Requirements

- **OS:** Windows 10 / Windows 11 (recommended for full Fluent DWM styling)
- **SDK / Runtime:** [.NET 10.0 LTS SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (Windows Desktop)
- **WebView2 Runtime:** Pre-installed on Windows 11 (used for the About dialog)

---

## Getting Started

### Build and Run from Source

```powershell
git clone https://github.com/andrewjwoodhouse/VeriHash.git
cd VeriHash
dotnet build VeriHash.csproj
dotnet run --project VeriHash.csproj
```

Or open `VeriHash.sln` in **Visual Studio 2022+** and press **F5**.

### Package as a Single Executable (`VeriHash.exe`)

VeriHash includes a publish profile ([SingleFile-win-x64.pubxml](Properties/PublishProfiles/SingleFile-win-x64.pubxml)) that builds a self-contained, compressed Windows x64 single-file executable (bundles the .NET 10 LTS Windows Desktop runtime and `WebView2Loader.dll` — no .NET runtime installation required on target PCs):

```powershell
dotnet publish VeriHash.csproj -c Release -p:PublishProfile=SingleFile-win-x64
```

Output: `publish\win-x64\VeriHash.exe` (a single standalone `.exe`).

To produce a smaller executable for PCs that already have the .NET 10 Windows Desktop Runtime installed, override `SelfContained`:

```powershell
dotnet publish VeriHash.csproj -c Release -p:PublishProfile=SingleFile-win-x64 -p:SelfContained=false
```

### Command-Line Arguments

| Flag | Description |
| :--- | :--- |
| `--minimized` | Skips the splash screen and starts VeriHash hidden in the Windows system tray (used automatically when **Start with Windows** is enabled). |
| `--service [--config "<path>"]` | Runs VeriHash headlessly as a native Windows Service under the Windows Service Control Manager (default config: `C:\ProgramData\VeriHash\service-config.json`). |
| `--console [--config "<path>"]` | Runs the exact same headless service monitor interactively in the terminal (press `Ctrl+C` to stop) — useful for validating server configs before starting the service. |
| `--install-service [--config "<path>"] [--start]` | Registers (or updates) `VeriHashService` with automatic startup and failure recovery (requires Administrator privileges). |
| `--start-service` / `--stop-service` | Starts or stops `VeriHashService` (requires Administrator privileges). |
| `--uninstall-service` | Stops and removes `VeriHashService` (requires Administrator privileges). |
| `--export-service-config [--config "<path>"]` | Exports your current desktop Settings and Notification settings to a machine-wide `service-config.json` file. |

---

## Configuration & Usage

### 1. Settings (`Settings` or `Ctrl+,`)
- **Locations**
  - **Scan Directory:** Folder to monitor for integrity changes.
  - **Hash Output File:** Destination for atomic hash snapshots (must be outside the monitored tree).
  - **Log File:** Persistent scan & alert log path (must be outside the monitored tree).
  - **Include Subfolders & Subfolder Depth:** Toggle recursive monitoring of nested subdirectories, and choose **All Subfolders** or a **Custom Depth** (`1`–`999` levels deep; e.g., `1` monitors the root folder and its immediate child folders only).
  - **Exclude Patterns:** Comma-separated wildcard patterns or folder names to skip (default: `*.tmp, ~$*, Thumbs.db, desktop.ini`).
- **Hashing & Schedule**
  - **Hash Algorithm:** Defaults to **BLAKE3 (Recommended)**, with **SHA3-512**, **SHA3-256**, **SHA-512**, **SHA-384**, **SHA-256**, and **SHA-1** also available (see [Supported Hash Algorithms](#supported-hash-algorithms) below).
  - **Output Format:** `Plaintext`, `CSV`, or `JSON`.
  - **Monitoring Mode:** Choose either **Scheduled Scans** (checks on a fixed interval — recommended for network shares, cloud-synced folders, or high-churn directories) or **Real-time Watch** (instant ~1.5s alerts via Windows `FileSystemWatcher` — ideal for local NTFS folders).
  - **Scan Frequency:** `15 min`, `1 hour`, `6 hours`, or `24 hours` (applies when **Scheduled Scans** is selected).
- **Appearance, Startup & System Tray**
  - **App Theme:** Choose **System**, **Light**, or **Dark** (live-previewed and persisted across restarts).
  - **Start with Windows:** Registers/removes VeriHash in `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` with `--minimized`.
  - **Auto-start Monitoring:** Starts monitoring immediately upon launch when configuration is complete.
  - **Minimize to Tray / Close to Tray:** Keep VeriHash running quietly in the notification area. When either option is enabled, the system tray icon stays visible for quick access.

Click **OK** to validate and persist all changes.

---

### 2. Notifications (`Notifications`)

Toggle **Enable Notifications** at the top of the **Notifications** dialog to enable or disable all notification channels at once. Desktop, Webhook, and gRPC channels can be used individually or together — when file changes occur, all enabled channels are dispatched concurrently.

#### Desktop Notifications
- Toggle **Desktop Notifications** on to display a Windows 11 Fluent alert toast whenever file changes are detected while VeriHash is minimized or hidden in the system tray.
- Click **Test Desktop Notification** to preview how an alert looks immediately.

#### Webhook Alerts (HTTP / HTTPS JSON)
- Toggle **Webhook Alerts** on and enter a valid `http://` or `https://` endpoint URL.
- Choose a template from the **Payload Preset** dropdown to automatically populate the **JSON Payload Template**:
  - **Default (Generic JSON)** — standard VeriHash event JSON
  - **PagerDuty (Change Event v2)** — ready for `https://events.pagerduty.com/v2/change/enqueue` (replace `YOUR_PAGERDUTY_ROUTING_KEY`)
  - **Microsoft Teams (Adaptive Card)** — Adaptive Card 1.4 message payload for Teams Workflows / Incoming Webhooks
  - **Slack (Incoming Webhook)** — Block Kit header, summary, and metadata layout
  - **Discord (Webhook Embed)** — formatted embed card with directory, summary, and timestamp
  - **Splunk HEC / SIEM Event** — Splunk HTTP Event Collector JSON envelope (`sourcetype: "verihash:fim"`)
- Choose a **Max Files in Payload** cap (default **50 files**, configurable from 25–500 or Unlimited) to keep `{files}` compact during large change bursts while `{summary}` is always safely capped under **900 characters** for Discord, PagerDuty, Slack, and Microsoft Teams compatibility. Activity alerts and log entries are also capped to concise previews (up to 20 items per change category) so large folder trees never flood the UI or log file.
- Click **Test Webhook** to send a sample payload and inspect the HTTP status code and response body.

> **Tip — Free Webhook Testing:** You can test VeriHash webhooks for free without setting up your own server by visiting **[https://webhook.site/](https://webhook.site/)**. Copy the unique URL it generates, paste it into **Webhook URL** in VeriHash, pick a **Payload Preset**, and click **Test Webhook** — the full JSON request headers and body will appear live in your browser.

**Supported Template Tokens:**
| Token | Description |
| :--- | :--- |
| `{timestamp}` | ISO-8601 UTC timestamp of the alert (JSON-escaped) |
| `{directory}` | Monitored directory path (JSON-escaped for Windows backslashes) |
| `{summary}` | Human-readable summary of change counts and sample filenames (always safely capped ≤ 900 chars, JSON-escaped) |
| `{files}` | Raw JSON object with `totalChanges`, `truncated`, `omittedCount`, `counts`, and capped `added`, `changed`, `renamed`, and `deleted` arrays |

**Default Webhook Payload Template:**
```json
{
  "timestamp": "{timestamp}",
  "files": {files}
}
```

When changes are detected, `{files}` expands to:
```json
{
  "timestamp": "2026-01-15T14:30:00.0000000Z",
  "files": {
    "totalChanges": 4,
    "truncated": false,
    "omittedCount": 0,
    "counts": { "added": 1, "changed": 1, "renamed": 1, "deleted": 1 },
    "added": ["new-report.docx"],
    "changed": ["config/app.json"],
    "renamed": [{ "from": "draft.txt", "to": "final.txt" }],
    "deleted": ["old-backup.zip"]
  }
}
```

---

#### gRPC Alerts (HTTP/2 + Protobuf)

VeriHash includes a built-in, zero-dependency .NET 10 **gRPC** alert client (`GrpcAlertClient.cs`) that sends structured **Protocol Buffers (proto3)** messages over **HTTP/2**. This is ideal for integrating VeriHash with internal security collectors, SIEM ingestion microservices, SOC pipelines, or custom Go / .NET / Python / Rust alert receivers where low-overhead, strongly-typed RPC calls are preferred over JSON webhooks.

> **New to gRPC?** Click the circular **`i`** info button next to the **gRPC Alerts** toggle inside VeriHash's **Notifications** dialog for an in-app step-by-step configuration guide.

**Configuring gRPC Alerts in VeriHash:**
1. Open **Notifications** and enable both **Enable Notifications** and **gRPC Alerts**.
2. **gRPC Server Endpoint:** Enter your gRPC server base URL:
   - `https://alerts.example.com:5001` — encrypted TLS over HTTP/2 (`h2`, recommended for production)
   - `http://localhost:5000` — unencrypted cleartext HTTP/2 (`h2c`, convenient for local development/testing)
   - The **Test gRPC** button stays disabled until a valid `http://` or `https://` endpoint URL is entered.
3. **Package & Service Name** (default: `verihash.v1.AlertService`) and **RPC Method Name** (default: `SendFileAlert`):
   - Customize these directly in the UI if your receiver uses a different Protobuf package, service, or method name (combined automatically into `/<Package.Service>/<Method>`).
4. **Bearer Token (Optional):** If your server requires authentication, enter a token here — VeriHash sends it as `Authorization: Bearer <token>` in HTTP/2 gRPC metadata.
5. **Large Alert Batching:** Defaults to **500 files per batch** (configurable 250–2,500 or unbatched). When a scan detects thousands of changes, VeriHash automatically splits the alert into sequential HTTP/2 batches carrying shared `batch_id`, `batch_index`, `batch_total`, and `total_changes` fields so messages stay well below the 4 MB gRPC frame limit while still delivering every affected path.
6. **View / Export Schema...:** Click this button in the gRPC section to inspect the live `.proto` contract reflecting your configured Package/Service/Method names, copy it to the clipboard, or save it as a `.proto` file to generate server stubs in any gRPC-supported language.
7. **Test gRPC:** Sends a sample `FileAlertRequest` with `is_test = true` and displays the returned `grpc-status`, `grpc-message`, and decoded `FileAlertResponse` (`accepted` and `message`) right in the response viewer.

**gRPC Protobuf Contract ([Protos/verihash_alerts.proto](Protos/verihash_alerts.proto)):**
```protobuf
syntax = "proto3";

package verihash.v1;

option csharp_namespace = "VeriHash.Grpc.V1";

service AlertService {
  rpc SendFileAlert (FileAlertRequest) returns (FileAlertResponse);
}

message RenamedFileEntry {
  string from = 1;
  string to = 2;
}

message FileAlertRequest {
  string timestamp = 1;
  string directory = 2;
  string algorithm = 3;
  string alert_type = 4;
  repeated string added = 5;
  repeated string modified = 6;
  repeated RenamedFileEntry renamed = 7;
  repeated string deleted = 8;
  bool is_test = 9;
  string batch_id = 10;
  int32 batch_index = 11;
  int32 batch_total = 12;
  int32 total_changes = 13;
}

message FileAlertResponse {
  bool accepted = 1;
  string message = 2;
}
```

**`FileAlertRequest` Field Reference:**
| Field | Type | Description |
| :--- | :--- | :--- |
| `timestamp` | `string` | ISO-8601 UTC timestamp (`O` format) |
| `directory` | `string` | Monitored directory path |
| `algorithm` | `string` | Hash algorithm used (`BLAKE3`, `SHA3-512`, `SHA3-256`, `SHA512`, `SHA384`, `SHA256`, or `SHA1`) |
| `alert_type` | `string` | Event type (e.g. `file_integrity_alert` or `test`) |
| `added` | `repeated string` | Relative paths of newly added files |
| `modified` | `repeated string` | Relative paths of files whose hash changed |
| `renamed` | `repeated RenamedFileEntry` | `from` / `to` relative path pairs matched by identical hash |
| `deleted` | `repeated string` | Relative paths of removed files |
| `is_test` | `bool` | `true` when triggered by the **Test gRPC** button; `false` for real alerts |
| `batch_id` | `string` | Shared correlation ID across batches when an alert is split (`""` for single-batch alerts) |
| `batch_index` | `int32` | 1-based index of the current batch (`1..batch_total`) |
| `batch_total` | `int32` | Total number of batches in this alert (`1` when not split) |
| `total_changes` | `int32` | Total number of file changes across all batches in the scan |

---

### 3. Single-File Verification (`Verify File`)
- Click **Verify File** in the top command bar.
- Drag and drop any file onto the window (or click **Browse...**) to compute **BLAKE3**, **SHA3-512**, **SHA3-256**, **SHA-512**, **SHA-384**, **SHA-256**, and **SHA-1** in a single pass.
- Paste a published checksum into **Compare with Expected Checksum** to verify integrity immediately (algorithm is detected automatically).

### Supported Hash Algorithms

| Algorithm | Digest | Construction | Best For |
| :--- | :---: | :--- | :--- |
| **BLAKE3 *(Recommended / Default)*** | 256-bit | Merkle tree (ChaCha-based) | **Fastest modern choice** — ideal for large directories and high-throughput FIM; immune to length-extension attacks |
| **SHA3-512** | 512-bit | NIST FIPS 202 (Keccak sponge) | Maximum NIST security margin with a design independent of SHA-2 |
| **SHA3-256** | 256-bit | NIST FIPS 202 (Keccak sponge) | Modern NIST standard; immune to length-extension attacks |
| **SHA-512** | 512-bit | NIST FIPS 180-4 (SHA-2) | Strong traditional security; often faster than SHA-256 on 64-bit CPUs |
| **SHA-384** | 384-bit | NIST FIPS 180-4 / CNSA 2.0 | Truncated SHA-512; compliant with CNSA 2.0 and immune to length-extension attacks |
| **SHA-256** | 256-bit | NIST FIPS 180-4 (SHA-2) | Universal compatibility with external tools and published checksums |
| **SHA-1** | 160-bit | Legacy | Legacy compatibility only (not recommended for new security baselines) |

### 4. Keyboard Shortcuts & Quick Actions
| Shortcut / Action | Description |
| :--- | :--- |
| `F5` / **Scan Now** | Run an immediate integrity check |
| `Ctrl+,` / **Settings** | Open the Settings dialog |
| `Ctrl+Q` / **Exit** | Exit VeriHash cleanly (prompts for confirmation if monitoring is active) |
| **Open Folder** | Open the monitored folder in File Explorer |
| **Export Report** | Save the current Activity & Alerts feed with scan metadata to a `.txt` report |
| **Open Log File** | Open the persistent log file in Notepad |

---

## Output Snapshot Formats

### JSON
```json
{
  "timestamp": "2026-01-15T14:30:00.0000000Z",
  "algorithm": "SHA512",
  "directory": "C:\\MonitoredFolder",
  "fileCount": 2,
  "files": [
    {
      "filename": "document.pdf",
      "hash": "cf83e1357eefb8bdf1542850d66d8007...",
      "algorithm": "SHA512"
    },
    {
      "filename": "subdir\\config.json",
      "hash": "a69f73cca23a9ac5c8b567dc185a756e...",
      "algorithm": "SHA512"
    }
  ]
}
```

### CSV
```csv
Timestamp,2026-01-15T14:30:00.0000000Z
Filename,Hash,Algorithm
document.pdf,cf83e1357eefb8bdf1542850d66d8007...,SHA512
subdir\config.json,a69f73cca23a9ac5c8b567dc185a756e...,SHA512
```

### Plaintext
```text
Timestamp: 2026-01-15T14:30:00.0000000Z
Algorithm: SHA512
Files: 2

document.pdf: cf83e1357eefb8bdf1542850d66d8007...
subdir\config.json: a69f73cca23a9ac5c8b567dc185a756e...
```

---

## Running as a Windows Service (Server Mode)

On Windows Server (or unattended workstations), the same single `VeriHash.exe` can run natively as a **Windows Service** (`VeriHashService`) with **no user sign-in required**.

Because Windows Services run headlessly in Session 0 under `LocalSystem` (or a dedicated service account), service mode reads a machine-wide configuration file at `C:\ProgramData\VeriHash\service-config.json` instead of a per-user `%LocalAppData%` profile, and dispatches alerts via **Webhooks**, **gRPC**, hash snapshots, and log files (desktop toast popups are automatically disabled in service mode).

### Option A: One-Click Setup from the UI
1. Copy `VeriHash.exe` to a permanent location on the server (for example, `C:\Program Files\VeriHash\VeriHash.exe`).
2. Configure your monitored folder, subfolder depth, hash algorithm, monitoring mode, and **Webhook / gRPC Notifications**.
3. Open **Settings → Windows Service (Server Mode)** and click **Install & Start Service** (accept the Administrator UAC prompt).
   - VeriHash automatically exports your settings to `C:\ProgramData\VeriHash\service-config.json`, registers `VeriHashService` with automatic startup and failure recovery, and starts monitoring immediately.
   - Whenever you change Settings or Notifications later, click **Sync Config & Restart** to push the updated configuration to the service.

### Option B: Command-Line / PowerShell Deployment (Server Core & Automation)
Run an **elevated PowerShell** prompt:

```powershell
# 1. Create or copy C:\ProgramData\VeriHash\service-config.json (sample below)
# 2. Install and start VeriHashService (sets automatic startup & crash recovery)
& "C:\Program Files\VeriHash\VeriHash.exe" --install-service --config "C:\ProgramData\VeriHash\service-config.json" --start

# Check status
Get-Service VeriHashService

# Stop / start / uninstall anytime
& "C:\Program Files\VeriHash\VeriHash.exe" --stop-service
& "C:\Program Files\VeriHash\VeriHash.exe" --start-service
& "C:\Program Files\VeriHash\VeriHash.exe" --uninstall-service
```

To test your `service-config.json` interactively before starting the Windows Service:
```powershell
& "C:\Program Files\VeriHash\VeriHash.exe" --console --config "C:\ProgramData\VeriHash\service-config.json"
```

**Sample `C:\ProgramData\VeriHash\service-config.json`:**
```json
{
  "DirectoryToCheck": "D:\\CriticalApp\\Config",
  "HashOutputFilename": "C:\\ProgramData\\VeriHash\\baseline.json",
  "HashOutputFormat": "JSON",
  "LogFilename": "C:\\ProgramData\\VeriHash\\verihash.log",
  "HashType": "BLAKE3",
  "IncludeSubdirectories": true,
  "SubfolderDepth": 2,
  "ExcludePatterns": "*.tmp, ~$*, Thumbs.db, desktop.ini",
  "EnableRealtimeWatch": true,
  "HashFrequencySeconds": 3600,
  "UseNotifications": true,
  "UseWebhooks": true,
  "WebhookUrl": "https://hooks.example.com/verihash",
  "WebhookPayloadTemplate": "{\"timestamp\":\"{timestamp}\",\"directory\":\"{directory}\",\"summary\":\"{summary}\",\"files\":{files}}",
  "WebhookMaxFiles": 50,
  "UseGrpc": false,
  "GrpcEndpoint": "",
  "GrpcMethodPath": "/verihash.v1.AlertService/SendFileAlert",
  "GrpcAuthToken": "",
  "GrpcMaxFilesPerBatch": 500
}
```

> **Security Tip:** If `service-config.json` contains a webhook secret, PagerDuty routing key, or gRPC Bearer token, restrict NTFS permissions on `C:\ProgramData\VeriHash\service-config.json` so only `SYSTEM` and `Administrators` can read it.

---

## Project Structure

```text
VeriHash/
├── Form1.cs                    # Main dashboard, scheduler, FileSystemWatcher, tray & report export
├── Settings.cs                 # Locations, subfolder depth, hashing, tray & Windows Service manager
├── NotificationSettings.cs     # Desktop, Webhook (with presets) & gRPC configuration/testing dialog
├── VerifyFileDialog.cs         # Drag-and-drop single-file BLAKE3/SHA-3/SHA-2/SHA-1 checksum verifier
├── AboutBox.cs                 # Theme-aware WebView2 About dialog
├── SplashScreen.cs             # Startup splash card
├── GenerateHash.cs             # Single-pass scanner, baseline loader, rename/diff engine & atomic writer
├── CryptoHashes.cs             # Native/managed SHA3-256, SHA3-512 (FIPS 202) & BLAKE3 hash implementations
├── GrpcAlertClient.cs          # Native .NET 10 HTTP/2 + Protobuf v3 gRPC alert client with batching
├── WindowsServiceHost.cs       # Native Windows SCM service host, ServiceConfig & headless runner
├── Globals.cs                  # Persisted settings, Windows startup helper, logging & alert dispatch
├── Program.cs                  # Entry point (Desktop UI, --minimized, --service, --console & SCM verbs)
├── Program2.cs                 # Headless batch scan helper
├── Protos/
│   └── verihash_alerts.proto   # Protobuf v3 contract for gRPC AlertService receivers
├── UI/
│   ├── Windows11Theme.cs       # Light/Dark palettes, typography & Windows 11 DWM chrome
│   ├── FluentControls.cs       # Custom WinUI 3–styled cards, buttons, toggles, dropdowns & inputs
│   └── DesktopToastNotification.cs # Windows 11 desktop alert popup when minimized/in tray
└── Resources/
    └── verihash.png            # Application logo
```

---

## License

Copyright &copy; 2026 Andrew Woodhouse. Licensed under the **[MIT License](LICENSE.txt)**.
