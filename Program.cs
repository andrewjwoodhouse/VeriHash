namespace VeriHash
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            using (var splash = new SplashScreen())
            {
                splash.Show();
                // Force the splash screen to paint
                Application.DoEvents();
                // Simulate loading (replace with real initialization if needed)
                System.Threading.Thread.Sleep(2000);
            }

            Application.Run(new Form1());
        }
    }
}