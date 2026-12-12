using System.Windows;
using SportRental.Services;
using SportRental.ViewModels;

namespace SportRental
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            var db = new DatabaseService();
            var dialog = new DialogService();

            DataContext = new MainViewModel(db, dialog);
        }
    }
}