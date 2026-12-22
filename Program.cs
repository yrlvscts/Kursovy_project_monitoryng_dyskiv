using System;
using System.Windows.Forms;
namespace DiskSpaceMonitor
{
    internal static class Program
    {
        //функція для запуску програми
        [STAThread]
        private static void Main()
        {
            //увімкнення стандартного оформлення
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm()); // запуск головного вікна
        }
    }
}
