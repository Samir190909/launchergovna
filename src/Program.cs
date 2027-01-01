using System;
using System.Windows.Forms;

namespace CnfLauncher
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs e) { ReportFatal(e.Exception); };
            try
            {
                Application.Run(new LauncherForm());
            }
            catch (Exception ex)
            {
                ReportFatal(ex);
            }
        }

        private static void ReportFatal(Exception ex)
        {
            try { ErrorLog.Write(AppPaths.Resolve(), "fatal", ex); } catch { }
            MessageBox.Show("Лаунчер столкнулся с непредвиденной ошибкой:\r\n\r\n" + ex.Message,
                "CNF 2.0 Launcher", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
