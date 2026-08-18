using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace PixelPicker
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            SetProcessDPIAware();

            bool createdNew;
            using (Mutex mutex = new Mutex(true, "PixelPicker_SingleInstance", out createdNew))
            {
                if (!createdNew)
                    return;

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
        }

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();
    }
}
