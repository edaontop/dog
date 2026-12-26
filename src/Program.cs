using System;
using System.IO;
using System.Windows.Forms;

namespace DesktopDog
{
    static class Program
    {
        static void LogError(object e)
        {
            try
            {
                string f = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "error.txt");
                File.AppendAllText(f, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" + e + "\r\n\r\n");
            }
            catch { }
        }

        [STAThread]
        static void Main()
        {
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs a) { LogError(a.ExceptionObject); };
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object s, System.Threading.ThreadExceptionEventArgs a) { LogError(a.Exception); };
            try { Run(); }
            catch (Exception ex) { LogError(ex); MessageBox.Show("Dog crashed. Details are in error.txt:\n\n" + ex.Message, "Dog"); }
        }
        static void Run()
        {
            bool created;
            using (System.Threading.Mutex m = new System.Threading.Mutex(true, "DesktopDog_single_instance", out created))
            {
                if (!created)
                {
                    try { created = m.WaitOne(5000); } catch (System.Threading.AbandonedMutexException) { created = true; }
                }
                if (!created) { MessageBox.Show("Dog is already running. Look for his icon by the clock.", "Dog"); return; }
                try { Native.SetProcessDPIAware(); } catch { }
                Application.EnableVisualStyles();
                string dir = Path.GetDirectoryName(Application.ExecutablePath);
                if (!Directory.Exists(Path.Combine(dir, "Sprites")))
                { MessageBox.Show("The Sprites folder is missing next to Dog.exe.", "Dog"); return; }
                Application.Run(new Dog(dir));
            }
        }
    }
}
