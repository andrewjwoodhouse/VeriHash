using System;
using System.Windows.Forms;
// Make sure you have installed the Microsoft.Web.WebView2 NuGet package
using Microsoft.Web.WebView2.WinForms;

namespace VeriHash
{
    public partial class AboutBox : Form
    {
        private Microsoft.Web.WebView2.WinForms.WebView2 webView;

        public AboutBox()
        {
            InitializeComponent();

            // Remove any existing controls if needed
            this.Controls.Clear();

            // Initialize WebView2
            webView = new Microsoft.Web.WebView2.WinForms.WebView2
            {
                Dock = DockStyle.Fill
            };
            this.Controls.Add(webView);

            // Load HTML content (can be a string or a file)
            string htmlContent = @"
                <html>
                <head>
                    <title>About VeriHash</title>
                    <style>
                        body { font-family: Segoe UI, Arial, sans-serif; margin: 20px; }
                        h1 { color: #0078D7; }
                        ul { margin-top: 10px; }
                        .footer { margin-top: 30px; font-size: 0.9em; color: #666; }
                    </style>
                </head>
                <body>
                    <h1>VeriHash</h1>
                    <p><b>Version:</b> 1.0.0</p>
                    <p>
                        VeriHash helps you monitor files and receive alerts when changes are detected.<br>
                        <b>Key Features:</b>
                        <ul>
                            <li>Monitor selected files or folders for changes</li>
                            <li>Receive notifications on file modifications</li>
                            <li>View hash values to verify file integrity</li>
                            <li>Customizable notification settings</li>
                        </ul>
                    </p>
                    <p>
                        <b>How to use:</b>
                        <ul>
                            <li>Add files or folders to monitor from the main window</li>
                            <li>Configure notification preferences in Settings</li>
                            <li>Check the log for a history of detected changes</li>
                        </ul>
                    </p>
                    <div class='footer'>
                        &copy 2025 Andrew Woodhouse<p>Licensed under the MIT license<br>                        
                    </div>
                </body>
                </html>
            ";

            // Ensure WebView2 is initialized before loading content
            webView.CoreWebView2InitializationCompleted += (s, e) =>
            {
                webView.NavigateToString(htmlContent);
            };
            webView.EnsureCoreWebView2Async();
        }
    }
}
