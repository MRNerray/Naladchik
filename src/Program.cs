using System;
using System.Windows.Forms;

namespace Naladchik
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            string startPage = null;
            bool selfTest = false;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i] == "--selftest") selfTest = true;
                    else if (args[i] == "--page" && i + 1 < args.Length) startPage = args[i + 1];
                }
            }

            if (selfTest)
            {
                SelfTest.Run();
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate (object sender, System.Threading.ThreadExceptionEventArgs e)
            {
                try
                {
                    MessageBox.Show("Произошла ошибка: " + e.Exception.Message, "Наладчик", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch { }
            };
            Application.Run(new MainForm(startPage));
        }
    }
}
