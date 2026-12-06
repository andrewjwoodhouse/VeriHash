using System;
using System.Windows.Forms;

namespace VeriHash
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool startMinimized = args != null && Array.Exists(
                args,
                a => string.Equals(a, "--minimized", StringComparison.OrdinalIgnoreCase)
            );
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
        }
    }
}