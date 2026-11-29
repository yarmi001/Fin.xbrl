using System;
using System.Windows.Forms;
using Fin.Client.Ui.Presenters;
using Fin.Client.Ui.Services;
using Fin.Client.Ui.Views;

namespace Fin.Client.Ui
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            var gateway = new UiServiceGateway(new WcfClientFactory());
            var main = new MainForm();
            var presenter = new MainPresenter(main, gateway);
            presenter.Init();
            Application.Run(main);
        }
    }
}
