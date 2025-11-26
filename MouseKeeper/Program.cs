using System;
using System.Windows.Forms;

namespace MouseKeeper
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Run our tray-only application context
            Application.Run(new MouseKeeperTrayContext());
        }
    }
}