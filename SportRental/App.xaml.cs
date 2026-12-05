using System.Windows;
using SportRental.Services;
using SportRental.ViewModels;

namespace SportRental
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var service = new DatabaseService();
            var window = new MainWindow
            {
                DataContext = new MainViewModel(service)
            };
            window.Show();
        }
    }
}