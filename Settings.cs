using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace VeriHash
{
    public partial class Settings : Form
    {
        private NotifyIcon trayIcon;

        public Settings()
        {
            InitializeComponent();
            // read settings from properties
            Globals.LoadSettings();

            lbHashType.SelectedItem = Properties.Settings.Default.HASHTYPE;
            lblScanDir.Text = Globals.directoryToCheck;
            lbHashFrequency.SelectedItem = Globals.HashFrequency.ToString();
            lblHashOutputFile.Text = Globals.hashOutputFilename;
            listBox1.SelectedItem = Globals.hashOutputFormat;
            lblLogfile.Text = Globals.logFilename;
            cbCloseToTray.Checked = Globals.closeToTray;
            cbTrayMin.Checked = Globals.minimizeToTray;

            // Add event handlers for selection changes
            lbHashType.SelectedIndexChanged += ValidateOKButton;
            lbHashFrequency.SelectedIndexChanged += ValidateOKButton;
            listBox1.SelectedIndexChanged += ValidateOKButton;

            // Initial validation
            ValidateOKButton(null, null);

            Application.ApplicationExit += (s, e) => trayIcon?.Dispose();
        }

        private void bOK_Click(object sender, EventArgs e)
        {
            // Prevent user from selecting the same directory for both
            if (!string.IsNullOrEmpty(Globals.directoryToCheck) &&
                !string.IsNullOrEmpty(Globals.hashOutputFilename) &&
                string.Equals(
                    System.IO.Path.GetDirectoryName(Globals.hashOutputFilename)?.TrimEnd(System.IO.Path.DirectorySeparatorChar),
                    Globals.directoryToCheck.TrimEnd(System.IO.Path.DirectorySeparatorChar),
                    StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("The hash output file cannot be saved in the same directory being scanned.", "Invalid Selection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Globals.HASHTYPE = lbHashType.SelectedItem.ToString();
            Globals.hashOutputFormat = listBox1.SelectedItem.ToString();
            Globals.HashFrequency = int.Parse(lbHashFrequency.SelectedItem.ToString());

            Properties.Settings.Default.HashFrequency = Globals.HashFrequency;
            Properties.Settings.Default.hashOutputFilename = Globals.hashOutputFilename;
            Properties.Settings.Default.hashOutputFormat = Globals.hashOutputFormat;
            Properties.Settings.Default.directoryToCheck = Globals.directoryToCheck;
            Properties.Settings.Default.logFilename = Globals.logFilename;
            Properties.Settings.Default.Save();

            this.Close();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            // display folder browser dialog
            FolderBrowserDialog folderBrowserDialog1 = new FolderBrowserDialog();
            if (folderBrowserDialog1.ShowDialog() == DialogResult.OK)
            {
                Globals.directoryToCheck = folderBrowserDialog1.SelectedPath;
                lblScanDir.Text = Globals.directoryToCheck;
            }
        }

        private void bCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void bHashOutputFile_Click(object sender, EventArgs e)
        {
            // display save file dialog            

            SaveFileDialog saveFileDialog1 = new SaveFileDialog();
            saveFileDialog1.Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*";
            saveFileDialog1.Title = "Select Hash Output File";

            if (saveFileDialog1.ShowDialog() == DialogResult.OK)
            {
                Globals.hashOutputFilename = saveFileDialog1.FileName;
                lblHashOutputFile.Text = Globals.hashOutputFilename;
            }
        }



        private void bLogfile_Click(object sender, EventArgs e)
        {
            // display save file dialog
            SaveFileDialog saveFileDialog1 = new SaveFileDialog();
            saveFileDialog1.Filter = "Log files (*.log)|*.log|All files (*.*)|*.*";
            saveFileDialog1.Title = "Select Log File";
            if (saveFileDialog1.ShowDialog() == DialogResult.OK)
            {
                Globals.logFilename = saveFileDialog1.FileName;
                lblLogfile.Text = Globals.logFilename;
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            // Initialize tray icon if not already done
            if (trayIcon == null)
            {
                trayIcon = new NotifyIcon();
                trayIcon.Icon = SystemIcons.Application; // Or your custom icon
                trayIcon.Text = "VeriHash";
                trayIcon.Visible = true;
                // Optionally, add a context menu:
                // trayIcon.ContextMenuStrip = yourContextMenuStrip;
            }

            // read settings from properties
            lbHashType.SelectedItem = Properties.Settings.Default.HASHTYPE;
            lblScanDir.Text = Globals.directoryToCheck;
            lbHashFrequency.SelectedItem = Globals.HashFrequency.ToString();
            lblHashOutputFile.Text = Globals.hashOutputFilename;
            listBox1.SelectedItem = Globals.hashOutputFormat;
            lblLogfile.Text = Globals.logFilename;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Prevent closing if any required global variable is not set
            if (string.IsNullOrWhiteSpace(Globals.HASHTYPE) ||
                Globals.HashFrequency == 0 ||
                string.IsNullOrWhiteSpace(Globals.hashOutputFilename) ||
                string.IsNullOrWhiteSpace(Globals.hashOutputFormat) ||
                string.IsNullOrWhiteSpace(Globals.directoryToCheck) ||
                string.IsNullOrWhiteSpace(Globals.logFilename))
            {
                MessageBox.Show(
                    "All settings must be specified before closing.",
                    "Incomplete Settings",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                e.Cancel = true;
            }
            base.OnFormClosing(e);

            // Dispose tray icon when the app is closing
            trayIcon?.Dispose();
        }



        private void cbTrayMin_CheckedChanged(object sender, EventArgs e)
        {
            Globals.minimizeToTray = cbTrayMin.Checked;
        }

        private void cbTrayMin_CheckedChanged_1(object sender, EventArgs e)
        {
            if (cbTrayMin.Checked)
            {
                Globals.minimizeToTray = true;
            }
            else
            {
                Globals.minimizeToTray = false;
            }
        }

        private void cbCloseToTray_CheckedChanged(object sender, EventArgs e)
        {
            if (cbCloseToTray.Checked)
            {
                Globals.closeToTray = true;
            }
            else
            {
                Globals.closeToTray = false;
            }
        }

        private void ValidateOKButton(object sender, EventArgs e)
        {
            bOK.Enabled =
                lbHashType.SelectedIndex != -1 &&
                lbHashFrequency.SelectedIndex != -1 &&
                listBox1.SelectedIndex != -1;
        }

    }
}
