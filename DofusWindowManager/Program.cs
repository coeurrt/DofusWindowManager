using System;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Markup;
using DofusWindowManager.Native;
using DofusWindowManager.Services;
using DofusWindowManager.UI;

namespace DofusWindowManager
{
    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            bool created;
            using (var mutex = new Mutex(true, "Local\\DofusWindowManager.v1", out created))
            {
                if (!created)
                {
                    uint message = Win32.RegisterWindowMessage("DofusWindowManager.Show.v1");
                    Win32.PostMessage(new IntPtr(0xFFFF), message, IntPtr.Zero, IntPtr.Zero);
                    return 0;
                }
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                app.DispatcherUnhandledException += delegate(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
                {
                    var store = new SettingsStore(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DofusWindowManager"));
                    store.Log(e.Exception);
                    MessageBox.Show("L’application doit se fermer après une erreur. Les détails sont dans errors.log.\n" + e.Exception.Message, "Dofus Window Manager");
                    e.Handled = true; app.Shutdown(1);
                };
                try
                {
                    using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Theme.xaml"))
                        app.Resources = (ResourceDictionary)XamlReader.Load(stream);
                    string dataDirectory = null;
                    if (args.Length == 2 && args[0] == "--data-dir") dataDirectory = System.IO.Path.GetFullPath(args[1]);
                    var main = new MainWindow(dataDirectory); app.MainWindow = main; main.Show();
                    app.Run();
                    return 0;
                }
                catch (Exception ex)
                {
                    var store = new SettingsStore(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DofusWindowManager"));
                    store.Log(ex); MessageBox.Show(ex.Message, "Dofus Window Manager"); return 1;
                }
                finally { mutex.ReleaseMutex(); }
            }
        }
    }
}
