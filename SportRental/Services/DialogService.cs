using System.Windows;

namespace SportRental.Services
{
    public interface IDialogService
    {
        void ShowError(string text);
        void ShowInfo(string text);
    }

    public class DialogService : IDialogService
    {
        public void ShowError(string text) =>
            MessageBox.Show(text, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);

        public void ShowInfo(string text) =>
            MessageBox.Show(text, "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}