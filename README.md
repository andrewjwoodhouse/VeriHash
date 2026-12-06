<div align="center">
  <img src="Resources/verihash.png" alt="VeriHash Logo" width="160" />
  <h1>VeriHash</h1>
  <p><strong>Cryptographic file integrity monitoring, checksum verification &amp; real-time alerts for Windows 11</strong></p>

  <p>
    <img alt="Platform" src="https://img.shields.io/badge/platform-Windows%2011-0067C0?style=flat-square&logo=windows11" />
    <img alt=".NET 8" src="https://img.shields.io/badge/.NET-8.0-512BD4?style=flat-square&logo=dotnet" />
    <img alt="License" src="https://img.shields.io/badge/license-MIT-0F7B0F?style=flat-square" />
  </p>
</div>

---

## Overview

**VeriHash** is a native Windows 11 desktop File Integrity Monitoring (FIM) application built with C# and .NET 8. It protects directories against unauthorized or unexpected changes by computing cryptographic hashes (`SHA-1`, `SHA-256`, or `SHA-512`), maintaining persistent baselines across restarts, detecting **added**, **modified**, and **deleted** files, exporting atomic snapshots, and sending instant Windows tray notifications and HTTP JSON webhook alerts.

It also includes a built-in **Verify File** checksum tool for quickly hashing and validating individual files via drag-and-drop.

---

## Key Features

### Cryptographic Monitoring & Persistent Baselines
- **Multi-Algorithm Support:** Hash files with **SHA-1**, **SHA-256**, or **SHA-512** in a single streaming pass with retry handling for transiently locked files (`FileShare.ReadWrite`).
- **Persistent Baseline Across Restarts:** Automatically reloads the previous hash snapshot (`JSON`, `CSV`, or `Plaintext`) on launch so changes made while VeriHash was closed or during a reboot are caught on the next scan.
- **Granular Change Detection:** Separately tracks and color-codes **added**, **modified**, **renamed** (matched by identical cryptographic hash), and **deleted** files using relative paths.
- **Recursive Subfolder Scanning:** Optionally monitor nested subdirectories with automatic path validation that prevents placing the hash snapshot or log file inside the monitored directory tree.
- **Wildcard Exclusion Filters:** Ignore noisy temporary or metadata files and folders (e.g., `*.tmp, ~$*, Thumbs.db, desktop.ini, .git, node_modules`).

### Two Clean Monitoring Modes
- **Scheduled Scans:** Run thread-safe background scans on a fixed interval (`15 min`, `1 hour`, `6 hours`, or `24 hours`) with a live next-scan countdown — recommended for network shares (SMB/NAS), cloud-synced folders, or busy directories.
- **Real-Time Watch:** Uses a debounced Windows `FileSystemWatcher` (1.5s settle window) for near-instant change alerts with minimal idle CPU and disk usage — ideal for local NTFS folders.
- **On-Demand Scanning:** Trigger an immediate check anytime via **Scan Now** (`F5`) from the main dashboard or system tray menu.

### Single-File Checksum Verifier (`Verify File`)
- **Drag & Drop or Browse:** Drop any file onto the **Verify File** dialog to compute **SHA-1, SHA-256, and SHA-512** simultaneously in one streaming read pass.
- **Instant Checksum Matching:** Paste an expected hash to get live **Verified Match** (with auto-detected algorithm) or **Mismatch** feedback, plus one-click **Copy** buttons for each checksum.

### Alerts, Startup & Reporting
- **Windows System Tray & Startup:** Supports **Start with Windows** (launches minimized via `--minimized`), **Auto-start Monitoring**, **Minimize to Tray**, **Close to Tray**, and non-focus-stealing Windows 11 desktop toast alerts (with a built-in **Test Desktop Notification** button).
- **HTTP JSON Webhooks:** Delivers HTTP/HTTPS `POST` JSON alerts using customizable `{timestamp}` and `{files}` payload templates, with a built-in **Test Webhook** validator and live response viewer.
- **gRPC Alerts (HTTP/2 + Protobuf):** Sends strongly-typed `FileAlertRequest` Protobuf messages over native HTTP/2 (`https://` h2 or `http://` h2c) with optional `Authorization: Bearer` metadata and a built-in **Test gRPC** validator. See [Protos/verihash_alerts.proto](Protos/verihash_alerts.proto).
- **Atomic Snapshots & Session Reports:** Writes hash snapshots atomically in **JSON**, **CSV**, or **Plaintext**, maintains a persistent timestamped log file, and supports one-click **Export Report** from the live activity console.

### Modern Windows 11 Fluent UI
- Native Windows 11 rounded corners and DWM title bar chrome (`dwmapi.dll`), automatic **Light/Dark** system theme detection with manual toggle, high-DPI (`PerMonitorV2`) responsive layouts, and custom WinUI 3–styled controls.

---

## Requirements

- **OS:** Windows 10 / Windows 11 (recommended for full Fluent DWM styling)
- **SDK / Runtime:** [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (Windows Desktop)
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

### Command-Line Arguments

| Flag | Description |
| :--- | :--- |
| `--minimized` | Skips the splash screen and starts VeriHash hidden in the Windows system tray (used automatically when **Start with Windows** is enabled). |

---

## Configuration & Usage

### 1. Settings (`Settings` or `Ctrl+,`)
- **Locations**
  - **Scan Directory:** Folder to monitor for integrity changes.
  - **Hash Output File:** Destination for atomic hash snapshots (must be outside the monitored tree).
  - **Log File:** Persistent scan & alert log path (must be outside the monitored tree).
  - **Include Subfolders:** Toggle recursive monitoring of nested subdirectories.
  - **Exclude Patterns:** Comma-separated wildcard patterns or folder names to skip (default: `*.tmp, ~$*, Thumbs.db, desktop.ini`).
- **Hashing & Schedule**
  - **Hash Algorithm:** `SHA-1`, `SHA-256`, or `SHA-512`.
  - **Output Format:** `Plaintext`, `CSV`, or `JSON`.
  - **Monitoring Mode:** Choose either **Scheduled Scans** (checks on a fixed interval — recommended for network shares, cloud-synced folders, or high-churn directories) or **Real-time Watch** (instant ~1.5s alerts via Windows `FileSystemWatcher` — ideal for local NTFS folders).
  - **Scan Frequency:** `15 min`, `1 hour`, `6 hours`, or `24 hours` (applies when **Scheduled Scans** is selected).
- **Appearance, Startup & System Tray**
  - **App Theme:** Choose **System**, **Light**, or **Dark** (live-previewed and persisted across restarts).
  - **Start with Windows:** Registers/removes VeriHash in `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` with `--minimized`.
  - **Auto-start Monitoring:** Starts monitoring immediately upon launch when configuration is complete.
  - **Minimize to Tray / Close to Tray:** Keep VeriHash running quietly in the notification area.

Click **OK** to validate and persist all changes.

### 2. Notifications, Webhooks & gRPC (`Notifications`)
- **Enable Notifications:** Turns all notification channels on or off.
- **Desktop Notifications:** Toggle Windows 11 desktop popup alerts when minimized or in the system tray, and click **Test Desktop Notification** to preview an alert immediately.
- **Webhook Alerts:** Toggle webhooks, enter a valid `http://` or `https://` endpoint URL, pick a built-in **Payload Preset** (**Default**, **PagerDuty Change Event v2**, **Microsoft Teams Adaptive Card**, **Slack**, **Discord**, or **Splunk HEC / SIEM**) or customize the JSON template (`{timestamp}`, `{directory}`, `{summary}`, `{files}`), and click **Test Webhook** to verify connectivity.
- **gRPC Alerts (HTTP/2 + Protobuf):** Toggle gRPC alerts, enter your gRPC server endpoint (`https://host:5001` or `http://localhost:5000` for cleartext h2c), service method path (default `/verihash.v1.AlertService/SendFileAlert`), and optional Bearer token, then click **Test gRPC** to send a sample `FileAlertRequest` and inspect `grpc-status` and the decoded `FileAlertResponse`.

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
  "added": ["new-report.docx"],
  "changed": ["config/app.json"],
  "renamed": [{ "from": "draft.txt", "to": "final.txt" }],
  "deleted": ["old-backup.zip"]
}
```

### 3. Single-File Verification (`Verify File`)
- Click **Verify File** in the top command bar.
- Drag and drop any file onto the window (or click **Browse...**) to compute `SHA-1`, `SHA-256`, and `SHA-512`.
- Paste a published checksum into **Compare with Expected Checksum** to verify integrity immediately.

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

## Project Structure

```text
VeriHash/
├── Form1.cs                    # Main dashboard, scheduler, FileSystemWatcher, tray & report export
├── Settings.cs                 # Locations, exclusions, hashing, real-time watch & startup settings
├── NotificationSettings.cs     # Notifications & webhook configuration/testing dialog
├── VerifyFileDialog.cs         # Drag-and-drop single-file SHA-1/256/512 checksum verifier
├── AboutBox.cs                 # Theme-aware WebView2 About dialog
├── SplashScreen.cs             # Startup splash card
├── GenerateHash.cs             # Single-pass scanner, baseline loader, exclusions & atomic writer
├── GrpcAlertClient.cs          # Native .NET 8 HTTP/2 + Protobuf v3 gRPC alert client
├── Globals.cs                  # Persisted settings, Windows startup helper, logging & alert dispatch
├── Program.cs                  # Entry point with PerMonitorV2 DPI & --minimized support
├── Program2.cs                 # Headless batch scan helper
├── Protos/
│   └── verihash_alerts.proto   # Protobuf v3 contract for gRPC AlertService receivers
├── UI/
│   ├── Windows11Theme.cs       # Light/Dark palettes, typography & Windows 11 DWM chrome
│   ├── FluentControls.cs       # Custom WinUI 3–styled cards, buttons, toggles, badges & inputs
│   └── DesktopToastNotification.cs # Windows 11 desktop alert popup when minimized/in tray
└── Resources/
    └── verihash.png            # Application logo
```

---

## License

Copyright &copy; 2025 Andrew Woodhouse. Licensed under the **MIT License**.
