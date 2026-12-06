using System.Drawing; // Add this at the top if not present
using System.Text;
using System.Text.Json;
using System.Timers;
using System.Threading.Tasks;
using System.Runtime.InteropServices; // Add this at the top

namespace VeriHash
{
    public partial class Form1 : Form
    {
        private System.Timers.Timer? scanTimer;
        private Dictionary<string, string> previousHashes = new();
        private bool isFirstScan = true; // Add this field

        // Add these Win32 API declarations
        [DllImport("user32.dll")]
        private static extern IntPtr GetSystemMenu(IntPtr hWnd, bool bRevert);

        [DllImport("user32.dll")]
        private static extern bool EnableMenuItem(IntPtr hMenu, uint uIDEnableItem, uint uEnable);

        private const uint SC_CLOSE = 0xF060;
        private const uint MF_BYCOMMAND = 0x00000000;
        private const uint MF_ENABLED = 0x00000000;
        private const uint MF_GRAYED = 0x00000001;

        private NotifyIcon? trayIcon;
        private ContextMenuStrip? trayMenu; // Add context menu field

        public Form1()
        {
            InitializeComponent();
            InitializeTrayIcon();
            
        }

        private void exitToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // exit application
            Application.Exit();
        }

        private void settingsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // open settings form
            Settings settingsForm = new Settings();
            settingsForm.ShowDialog(this);

        }

        private void bStart_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(Globals.directoryToCheck) || string.IsNullOrWhiteSpace(Globals.hashOutputFilename))
            {
                MessageBox.Show("Please specify directory to scan, hash output file, log file and hash algorithm from Settings.", "Missing Information", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (scanTimer == null)
            {
                scanTimer = new System.Timers.Timer(Globals.HashFrequency * 1000);
                scanTimer.Elapsed += ScanTimer_Elapsed;
                scanTimer.AutoReset = true;
            }
            scanTimer.Start();
            bStart.BackColor = Color.LimeGreen; // Change Start button color to green
            bStart.Text = "Running";
            bStop.Enabled = true; // Enable Stop button when scan starts
            SetCloseButtonEnabled(false); // Disable close button when scan starts
            ScanAndWrite(); // Run immediately on Start
            toolStripStatusLabel1.Text = "Scanning active...";
            statusStrip1.Refresh();
            statusStrip1.Visible = true;
            if (trayIcon != null)
                trayIcon.Text = "VeriHash - Scanning"; // Set tooltip
            UpdateTrayScanMenuItem();
        }

        

        private void ScanTimer_Elapsed(object? sender, ElapsedEventArgs e)
        {
            ScanAndWrite();
        }

        private async void ScanAndWrite()
        {
            try
            {
                var currentHashes = new Dictionary<string, string>();
                var files = Array.Empty<string>();

                // Ensure Globals.directoryToCheck is not null or empty before calling GetFiles
                if (!string.IsNullOrWhiteSpace(Globals.directoryToCheck))
                {
                    files = System.IO.Directory.GetFiles(Globals.directoryToCheck);
                }
                else
                {
                    // Optionally handle the error or return early
                    LogError("Directory to check is not specified.");
                    return;
                }

                int fileCount = files.Length; // Count files to be processed

                await Task.Run(() =>
                {
                    var errorList = new List<string>();

                    foreach (var file in files)
                    {
                        try
                        {
                            string hash = GenerateHash.ComputeFileHash(file, Globals.HASHTYPE);
                            lock (currentHashes)
                            {
                                currentHashes[file] = hash;
                            }
                        }
                        catch (Exception ex)
                        {
                            errorList.Add($"{file}: {ex.Message}");
                            LogError($"{file}: {ex.Message}");
                        }
                    }

                    // Ensure outputFormat is not null or empty
                    var outputFormat = string.IsNullOrWhiteSpace(Globals.hashOutputFormat) ? "json" : Globals.hashOutputFormat;

                    // FIX: Ensure hashOutputFilename is not null or empty before calling WriteHashesWithTimestamp
                    if (!string.IsNullOrWhiteSpace(Globals.hashOutputFilename))
                    {
                        GenerateHash.WriteHashesWithTimestamp(
                            Globals.directoryToCheck,
                            Globals.hashOutputFilename,
                            Globals.HASHTYPE,
                            outputFormat,
                            DateTime.Now
                        );
                    }
                    else
                    {
                        LogError("Hash output filename is not specified.");
                    }
                });

                // Log the number of files processed
                LogError($"Scan completed. Number of files processed: {fileCount}");

                // Detect new/changed files
                var changedFiles = currentHashes
                    .Where(kvp => !previousHashes.TryGetValue(kvp.Key, out var prevHash) || prevHash != kvp.Value)
                    .Select(kvp => System.IO.Path.GetFileName(kvp.Key))
                    .ToList();

                // Detect deleted files
                var deletedFiles = previousHashes.Keys
                    .Except(currentHashes.Keys)
                    .Select(System.IO.Path.GetFileName)
                    .ToList();

                previousHashes = new Dictionary<string, string>(currentHashes);

                this.Invoke(() =>
                {
                    string alertMessage;
                    if (isFirstScan)
                    {
                        alertMessage = "Scan Started";
                        txtAlert.Text = alertMessage;
                        isFirstScan = false;
                    }
                    else
                    {
                        var alertBuilder = new StringBuilder();
                        if (changedFiles.Count > 0)
                            alertBuilder.AppendLine($"Changed files detected:\r\n{string.Join("\r\n", changedFiles)}");
                        if (deletedFiles.Count > 0)
                            alertBuilder.AppendLine($"Deleted files detected:\r\n{string.Join("\r\n", deletedFiles)}");
                        if (alertBuilder.Length == 0)
                            alertBuilder.Append("No file changes detected.");

                        alertMessage = alertBuilder.ToString();
                        txtAlert.Text = alertMessage;

                        // send webhook if there are changes and not the first scan
                        if (changedFiles.Count > 0 || deletedFiles.Count > 0)
                        {
                            string alertType = deletedFiles.Count > 0 ? "FileDeleted" : "FileChangeAlert";
                            _ = Globals.SendWebhookIfFilesChangedAsync(
                                changedFiles.Concat(deletedFiles).ToList(),
                                alertType
                            );
                        }
                    }
                    LogError(alertMessage); // Log every txtAlert message
                });
            }
            catch (Exception ex)
            {
                this.Invoke(() =>
                    MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                );
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            bStop.Enabled = false;

            if (string.IsNullOrWhiteSpace(Globals.hashOutputFilename) || string.IsNullOrWhiteSpace(Globals.directoryToCheck))
            {
                bStart.Enabled = false;
                var settingsForm = new Settings();
                var result = settingsForm.ShowDialog(this);
                // After closing Settings, re-check values and enable Start if valid
                if (!string.IsNullOrWhiteSpace(Globals.hashOutputFilename) && !string.IsNullOrWhiteSpace(Globals.directoryToCheck))
                {
                    bStart.Enabled = true;
                }
            }
            else
            {
                bStart.Enabled = true;
            }

            // Update the labels to show the monitored folder and filename
            // lblMonFolder.Text = Globals.directoryToCheck;
            txtMonFolder.Text = Globals.directoryToCheck;
            txtOutputFile.Text = Globals.hashOutputFilename;
            lblScanFreq.Text = Globals.HashFrequency.ToString();
            txtLogfile.Text = Globals.logFilename;
            txtHashType.Text = Globals.HASHTYPE;
            




        }

        private void bStop_Click_1(object sender, EventArgs e)
        {
            // stop the scheduled scan
            scanTimer?.Stop();
            bStart.BackColor = SystemColors.Control; // Reset Start button color
            bStart.Text = "Start";
            bStop.Enabled = false; // Disable Stop button when scan stops
            SetCloseButtonEnabled(true); // Enable close button when scan stops
            // MessageBox.Show("Scheduled scan stopped.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
            toolStripStatusLabel1.Text = "Idle";
            statusStrip1.Refresh();
            txtAlert.Text = "Scan Stopped";
            LogError("Scan Stopped");
            isFirstScan = true; // Reset for next start

            if (trayIcon != null)
                trayIcon.Text = "VeriHash - Idle"; // Set tooltip
            UpdateTrayScanMenuItem(); // Update tray menu
        }

        public static void LogError(string message)
        {
            Globals.Log(message); // Log to the file specified in Globals.logFilename
        }

        private void aboutToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // show about box
            AboutBox aboutBox = new AboutBox();
            aboutBox.ShowDialog(this);

        }

        private void SetCloseButtonEnabled(bool enabled)
        {
            IntPtr hMenu = GetSystemMenu(this.Handle, false);
            EnableMenuItem(hMenu, SC_CLOSE, MF_BYCOMMAND | (enabled ? MF_ENABLED : MF_GRAYED));
        }

        private void notificationsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // display notification settings form
            NotificationSettings notificationSettingsForm = new NotificationSettings();
            notificationSettingsForm.ShowDialog(this);

        }

        // 1. Handle cbTrayMin CheckedChanged event to set Globals.minimizeToTray
        

        // 2. Add NotifyIcon to the form (in designer or code)
        private void InitializeTrayIcon()
        {
            trayMenu = new ContextMenuStrip();

            // "Show" item
            trayMenu.Items.Add("Show", null, (s, e) => {
                this.Show();
                this.WindowState = FormWindowState.Normal;
                this.BringToFront();
                trayIcon.Visible = false;
            });

            trayMenu.Items.Add(new ToolStripSeparator());

            // Start/Stop Scan item
            UpdateTrayScanMenuItem();

            // "Log..." item
            trayMenu.Items.Add("Log...", null, (s, e) => {
                if (!string.IsNullOrWhiteSpace(Globals.logFilename) && File.Exists(Globals.logFilename))
                {
                    System.Diagnostics.Process.Start("notepad.exe", Globals.logFilename);
                }
                else
                {
                    MessageBox.Show("Log file not found.", "Log", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            });

            // "Clear Log" item
            trayMenu.Items.Add("Clear Log", null, (s, e) => {
                var result = MessageBox.Show("Are you sure you want to clear the log file?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (result == DialogResult.Yes)
                {
                    Globals.ClearLog();
                    MessageBox.Show("Log file cleared.", "Log", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            });

            trayMenu.Items.Add(new ToolStripSeparator());

            // "Exit" item
            trayMenu.Items.Add("Exit", null, (s, e) => {
                if (trayIcon != null)
                {
                    trayIcon.Visible = false;
                    trayIcon.Dispose();
                }
                Application.Exit();
            });

            trayIcon = new NotifyIcon
            {
                Icon = this.Icon,
                Visible = false,
                Text = "VeriHash - Idle", // Initial tooltip
                ContextMenuStrip = trayMenu
            };

            trayIcon.DoubleClick += (s, e) =>
            {
                this.Show();
                this.WindowState = FormWindowState.Normal;
                this.BringToFront();
                trayIcon.Visible = false;
            };
        }

        // Helper to update the Start/Stop Scan menu item
        private void UpdateTrayScanMenuItem()
        {
            // Remove existing scan menu item if present (always at index 2)
            if (trayMenu.Items.Count > 2 && trayMenu.Items[2] is ToolStripMenuItem)
                trayMenu.Items.RemoveAt(2);

            if (scanTimer != null && scanTimer.Enabled)
            {
                // Add "Stop Scan"
                trayMenu.Items.Insert(2, new ToolStripMenuItem("Stop Scan", null, (s, e) => {
                    bStop_Click_1(this, EventArgs.Empty);
                    UpdateTrayScanMenuItem();
                }));
            }
            else
            {
                // Add "Start Scan"
                trayMenu.Items.Insert(2, new ToolStripMenuItem("Start Scan", null, (s, e) => {
                    bStart_Click(this, EventArgs.Empty);
                    UpdateTrayScanMenuItem();
                }));
            }
        }

        // 4. Override OnFormClosing to minimize to tray if enabled
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Only minimize to tray if user is closing the window, not if exiting via Application.Exit
            if ((Globals.minimizeToTray || Globals.closeToTray) && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                this.Hide();
                if (trayIcon != null)
                    trayIcon.Visible = true;
            }
            else
            {
                if (trayIcon != null)
                {
                    trayIcon.Visible = false;
                    trayIcon.Dispose();
                }
                base.OnFormClosing(e);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (trayIcon == null) return; // Prevent NullReferenceException
            if (Globals.minimizeToTray && this.WindowState == FormWindowState.Minimized)
            {
                this.Hide();
                trayIcon.Visible = true;
            }
            else if (this.WindowState == FormWindowState.Normal)
            {
                if (trayIcon != null)
{
    trayIcon.Visible = false;
}
            }
        }
    }
}
