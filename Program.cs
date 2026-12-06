using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace VeriHash
{
    internal static class Program
    {
        private const int ATTACH_PARENT_PROCESS = -1;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AttachConsole(int dwProcessId);

        [STAThread]
        static int Main(string[] args)
        {
            args ??= Array.Empty<string>();

            if (HasFlag(args, "--service"))
            {
                string? configPath = GetOptionValue(args, "--config");
                return WindowsServiceHost.RunAsWindowsService(configPath);
            }

            if (HasFlag(args, "--console"))
            {
                AttachConsole(ATTACH_PARENT_PROCESS);
                string configPath = GetOptionValue(args, "--config") ?? ServiceConfig.DefaultConfigPath;
                return RunInteractiveConsole(configPath);
            }

            if (HasFlag(args, "--install-service"))
            {
                string? fromCfg = GetOptionValue(args, "--from-config");
                string? targetCfg = GetOptionValue(args, "--config");
                string? resultFile = GetOptionValue(args, "--result-file");
                bool startNow = HasFlag(args, "--start");

                var res = WindowsServiceHost.InstallOrUpdateElevated(fromCfg, targetCfg, startNow);
                WriteResultFile(resultFile, res.Message);
                return res.Success ? 0 : 1;
            }

            if (HasFlag(args, "--start-service"))
            {
                string? resultFile = GetOptionValue(args, "--result-file");
                var res = WindowsServiceHost.StartElevated();
                WriteResultFile(resultFile, res.Message);
                return res.Success ? 0 : 1;
            }

            if (HasFlag(args, "--stop-service"))
            {
                string? resultFile = GetOptionValue(args, "--result-file");
                var res = WindowsServiceHost.StopElevated();
                WriteResultFile(resultFile, res.Message);
                return res.Success ? 0 : 1;
            }

            if (HasFlag(args, "--uninstall-service"))
            {
                string? resultFile = GetOptionValue(args, "--result-file");
                var res = WindowsServiceHost.UninstallElevated();
                WriteResultFile(resultFile, res.Message);
                return res.Success ? 0 : 1;
            }

            if (HasFlag(args, "--export-service-config"))
            {
                string targetCfg = GetOptionValue(args, "--config") ?? ServiceConfig.DefaultConfigPath;
                Globals.LoadSettings();
                ServiceConfig.FromGlobals().SaveToFile(targetCfg);
                return 0;
            }

            // Standard Desktop WinForms UI mode
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool startMinimized = HasFlag(args, "--minimized");
            Globals.startMinimizedArg = startMinimized;

            if (startMinimized)
            {
                Globals.LoadSettings();
            }
            else
            {
                using var splash = new SplashScreen();
                splash.ShowDialog();
            }

            Application.Run(new Form1());
            return 0;
        }

        private static int RunInteractiveConsole(string configPath)
        {
            using var cts = new CancellationTokenSource();
            Console.CancelKeyPress += (_, e) =>
            {
                e.Cancel = true;
                cts.Cancel();
            };

            Console.WriteLine($"VeriHash v{Globals.APP_VERSION} — Headless Console Mode (Press Ctrl+C to stop)");
            Console.WriteLine($"Config: {configPath}");

            try
            {
                using var runner = new HeadlessMonitorRunner(configPath, Console.WriteLine);
                runner.RunAsync(cts.Token).GetAwaiter().GetResult();
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error: {ex.Message}");
                return 1;
            }
        }

        private static bool HasFlag(string[] args, string flag) =>
            Array.Exists(args, a => string.Equals(a, flag, StringComparison.OrdinalIgnoreCase));

        private static string? GetOptionValue(string[] args, string optionName)
        {
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], optionName, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            }
            return null;
        }

        private static void WriteResultFile(string? path, string message)
        {
            if (string.IsNullOrWhiteSpace(path))
                return;
            try
            {
                File.WriteAllText(path, message ?? string.Empty, Encoding.UTF8);
            }
            catch
            {
                // Ignore temp result file write failures
            }
        }
    }
}