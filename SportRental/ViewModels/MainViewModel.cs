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
            get { return _currentTab; }
            set { Set(ref _currentTab, value); }
        }

        public MainViewModel(DatabaseService service)
        {
            Inventory = new InventoryViewModel(service);
            Clients = new ClientsViewModel(service);
            Rentals = new RentalsViewModel(service);
        }
    }
}