using SportRental.Services;

namespace SportRental.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        private int _currentTab;

        public InventoryViewModel Inventory { get; }
        public ClientsViewModel Clients { get; }
        public RentalsViewModel Rentals { get; }

        public int CurrentTab
        {
            get => _currentTab;
            set => Set(ref _currentTab, value);
        }

        public MainViewModel(DatabaseService service, IDialogService dialog)
        {
            Inventory = new InventoryViewModel(service, dialog);
            Clients = new ClientsViewModel(service, dialog);
            Rentals = new RentalsViewModel(service, dialog);
        }
    }
}