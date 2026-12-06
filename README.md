<div align="center">
  <img src="Resources/verihash.png" alt="VeriHash Logo" width="160" />
  <h1>VeriHash</h1>
  <p><strong>Cryptographic file integrity monitoring &amp; real-time change alerts for Windows 11</strong></p>

  <p>
    <img alt="Platform" src="https://img.shields.io/badge/platform-Windows%2011-0067C0?style=flat-square&logo=windows11" />
    <img alt=".NET 8" src="https://img.shields.io/badge/.NET-8.0-512BD4?style=flat-square&logo=dotnet" />
    <img alt="License" src="https://img.shields.io/badge/license-MIT-0F7B0F?style=flat-square" />
  </p>
</div>

---

## Overview

**VeriHash** is a lightweight Windows 11 desktop application built with C# and .NET 8 that continuously monitors a chosen directory for unauthorized or unexpected file changes. On each scan, VeriHash computes cryptographic hashes (`SHA-1`, `SHA-256`, or `SHA-512`) for every monitored file, compares them against the previous baseline, writes an atomic hash snapshot to disk, logs activity, and optionally delivers real-time Windows tray alerts and HTTP JSON webhooks when files are **added**, **modified**, or **deleted**.

---

## Key Features

- **Cryptographic Integrity Hashing**
  - Supports **SHA-1**, **SHA-256**, and **SHA-512** algorithms.
  - Single-pass hashing with retry handling for transiently locked files and proper stream sharing (`FileShare.ReadWrite`).
  - Optional **recursive subfolder monitoring** using relative file paths and customizable **wildcard exclusion filters** (e.g., `*.tmp, ~$*, Thumbs.db, .git`).
- **Accurate & Persistent Change Detection**
  - Automatically restores your previous baseline from the existing hash snapshot on startup so changes made while VeriHash was closed are detected immediately.
  - Separately detects and reports **added**, **modified**, and **deleted** files.
  - Supports **scheduled scanning** (`10 sec`, `10 min`, `12 hrs`, or `24 hrs`) with live countdown, optional **Real-time Watch** (debounced `FileSystemWatcher` for instant alerts), and on-demand **Scan Now** (`F5`).
- **Single-File Checksum Verifier (`Verify File`)**
  - Browse or drag-and-drop any file to compute **SHA-1, SHA-256, and SHA-512** simultaneously in a single streaming pass.
  - One-click copy buttons and instant expected-checksum comparison with automatic algorithm match detection.
- **Flexible Hash Snapshots, Reports & Persistent Logging**
  - Exports timestamped hash snapshots atomically in **JSON**, **CSV**, or **Plaintext** formats.
  - Maintains a persistent timestamped activity log plus one-click **Export Report** for the live session console.
- **Notifications, Startup & Webhook Integrations**
  - Optional **Start with Windows** (minimized to tray via `--minimized`) and **Auto-start Monitoring** on launch.
  - Native Windows **system tray balloon alerts** when minimized to the tray.
  - Customizable **HTTP/HTTPS JSON webhook** delivery using `{timestamp}` and `{files}` template tokens, plus a built-in **Test Webhook** validator with live response preview.
- **Modern Windows 11 Fluent UI**
  - Native Windows 11 rounded corners and DWM title bar chrome, automatic **Light/Dark** system theme detection with manual toggle, high-DPI (`PerMonitorV2`) scaling, and background **Minimize/Close to System Tray** support.

---

## Requirements

- **OS:** Windows 10 / Windows 11 (recommended for full Fluent DWM styling)
- **Runtime / SDK:** [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (Windows Desktop)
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

---

## Configuration & Usage

1. **Initial Setup (`Settings` or `Ctrl+,`)**
   - **Scan Directory:** Choose the folder you want VeriHash to monitor.
   - **Include Subfolders:** Toggle on to recursively monitor nested directories.
   - **Hash Output File:** Choose where to save the generated hash snapshot (must be outside the monitored folder).
   - **Log File:** Choose where to write scan and alert history (must be outside the monitored folder).
   - **Hash Algorithm / Output Format / Scan Frequency:** Select your preferred algorithm (`SHA-1`, `SHA-256`, `SHA-512`), export format (`Plaintext`, `CSV`, `JSON`), and interval (`10 sec`, `10 min`, `12 hrs`, `24 hrs`).
   - **Window & System Tray:** Configure **Minimize to Tray** and **Close to Tray** preferences.

2. **Notifications & Webhooks (`Notifications`)**
   - Toggle **Send Notifications** to enable Windows tray alerts.
   - Toggle **Webhook Alerts**, enter your `http://` or `https://` endpoint URL, customize the JSON payload template, and click **Test Webhook** to verify connectivity before saving.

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
     "deleted": ["old-backup.zip"]
   }
   ```

3. **Monitoring**
   - Click **Start Monitoring** to capture a baseline and start the scheduled integrity checks.
   - Click **Scan Now** (or press `F5`) at any time to run an immediate check.
   - Click **Stop** to pause monitoring and re-enable configuration changes.

---

## Example Hash Output (JSON)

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

---

## Project Structure

```text
VeriHash/
├── Form1.cs                    # Main monitoring dashboard, scheduler, FileSystemWatcher & tray
├── Settings.cs                 # Locations, exclusions, hashing, real-time watch & startup settings
├── NotificationSettings.cs     # Notifications & webhook configuration/testing dialog
├── VerifyFileDialog.cs         # Drag-and-drop single-file SHA-1/256/512 checksum verifier
├── AboutBox.cs                 # Theme-aware WebView2 About dialog
├── SplashScreen.cs             # Startup splash card
├── GenerateHash.cs             # Single-pass directory scanner, hashing & atomic snapshot writer
├── Globals.cs                  # Persisted application state, logging & webhook client
├── Program.cs                  # Entry point with PerMonitorV2 DPI initialization
├── Program2.cs                 # Headless batch scan helper
├── UI/
│   ├── Windows11Theme.cs       # Light/Dark palettes, typography & Windows 11 DWM chrome
│   └── FluentControls.cs       # Custom WinUI 3–styled cards, buttons, toggles, badges & inputs
└── Resources/
    └── verihash.png            # Application logo
```

---

## License

Copyright &copy; 2025 Andrew Woodhouse. Licensed under the **MIT License**.

