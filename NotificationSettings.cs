using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Text.Json;
using System.Diagnostics; // Add this at the top if not present

namespace VeriHash
{
    public partial class NotificationSettings : Form
    {
        public NotificationSettings()
        {
            InitializeComponent();
            cbUseNotifications.CheckedChanged += cbUseNotifications_CheckedChanged;
            cbWebhook.CheckedChanged += cbWebhook_CheckedChanged;
            bTestWebhook.Click += bTestWebhook_Click;
            grpWebhook.Enabled = cbUseNotifications.Checked;
            cbWebhook_CheckedChanged(cbWebhook, EventArgs.Empty);

            // Set txtWebhookJSON to the value from Globals when loading the form
            txtWebhookJSON.Text = Globals.webhookPayloadTemplate;

            // Populate txtWebhookURL with the value from application settings
            txtWebhookURL.Text = Properties.Settings.Default.webhookUrl;

            // Disable bOK initially if webhook is enabled
            bOK.Enabled = !cbWebhook.Checked;
        }

        private void bOK_Click(object sender, EventArgs e)
        {
            Globals.useNotifications = cbUseNotifications.Checked;
            Globals.useWebhooks = cbWebhook.Checked;
            Globals.webhookURL = txtWebhookURL.Text;
            Globals.webhookPayloadTemplate = txtWebhookJSON.Text;

            // update settings to persist them
            Properties.Settings.Default.useNotifications = Globals.useNotifications;
            Properties.Settings.Default.useWebhooks = Globals.useWebhooks;
            Properties.Settings.Default.webhookUrl = Globals.webhookURL;

            Debug.WriteLine($"Webhook URL saved: {Properties.Settings.Default.webhookUrl}");

            Properties.Settings.Default.webhookPayloadTemplate = Globals.webhookPayloadTemplate;
            Properties.Settings.Default.Save();

            this.Close();

        }

        private void cbUseNotifications_CheckedChanged(object sender, EventArgs e)
        {
            grpWebhook.Enabled = cbUseNotifications.Checked;
        }

        private void cbWebhook_CheckedChanged(object sender, EventArgs e)
        {
            bool enabled = cbWebhook.Checked;
            txtWebhookURL.Enabled = enabled;
            txtWebhookJSON.Enabled = enabled;
            bTestWebhook.Enabled = enabled;

            // Update bOK enabled state based on webhook checkbox
            bOK.Enabled = !cbWebhook.Checked;
        }

        private async void bTestWebhook_Click(object sender, EventArgs e)
        {
            // Example: send a test webhook using the URL and payload from the form
            string url = txtWebhookURL.Text;
            string payload = txtWebhookJSON.Text;

            using var client = new HttpClient();
            try
            {
                var content = new StringContent(payload, Encoding.UTF8, "application/json");
                var response = await client.PostAsync(url, content);
                txtWebhookResponse.Text = await response.Content.ReadAsStringAsync();
                if (response.IsSuccessStatusCode)
                {
                    bOK.Enabled = true; // Enable OK button on success
                }
                else
                {
                    bOK.Enabled = false; // Optionally disable on failure
                }
            }
            catch (Exception ex)
            {
                txtWebhookResponse.Text = ex.Message;
                bOK.Enabled = false; // Optionally disable on failure
            }
        }

        private async void SendWebhookWithFileChanges()
        {
            if (cbWebhook.Checked &&
                !string.IsNullOrWhiteSpace(txtWebhookURL.Text) &&
                !string.IsNullOrWhiteSpace(txtWebhookJSON.Text))
            {
                // Assume you have a method or property that provides these lists:
                // List<string> addedFiles, deletedFiles, changedFiles;
                // Replace these with your actual source of file change data.
                var addedFiles = Globals.AddedFiles ?? new List<string>();
                var deletedFiles = Globals.DeletedFiles ?? new List<string>();
                var changedFiles = Globals.ChangedFiles ?? new List<string>();

                var filesObject = new
                {
                    added = addedFiles,
                    deleted = deletedFiles,
                    changed = changedFiles
                };

                string filesJson = JsonSerializer.Serialize(filesObject);

                string payloadTemplate = txtWebhookJSON.Text;
                string timestamp = DateTime.UtcNow.ToString("o");
                string payload = payloadTemplate
                    .Replace("{timestamp}", timestamp)
                    .Replace("{files}", filesJson);

                try
                {
                    JsonDocument.Parse(payload);
                }
                catch (JsonException ex)
                {
                    txtWebhookResponse.Text = $"Invalid JSON: {ex.Message}";
                    return;
                }

                using var httpClient = new System.Net.Http.HttpClient();
                var content = new System.Net.Http.StringContent(payload, Encoding.UTF8, "application/json");
                try
                {
                    var response = await httpClient.PostAsync(txtWebhookURL.Text, content);
                    var responseBody = await response.Content.ReadAsStringAsync();
                    txtWebhookResponse.Text = $"Status: {response.StatusCode}\r\n{responseBody}";
                }
                catch (Exception ex)
                {
                    txtWebhookResponse.Text = $"Error: {ex.Message}";
                }
            }
            else
            {
                txtWebhookResponse.Text = "Webhook URL and JSON payload are required.";
            }
        }

        private void bCancel_Click(object sender, EventArgs e)
        {
            this.Close();

        }
    }
}
