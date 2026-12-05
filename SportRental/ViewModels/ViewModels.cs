using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using SportRental.Models;
using SportRental.Services;

namespace SportRental.ViewModels
{
    public class InventoryViewModel : ViewModelBase
    {
        private readonly DatabaseService _service;

        private string _newName = "";
        private string _newPriceText = "";
        private string _message = "";
        private InventoryItem _selectedItem;

        public ObservableCollection<InventoryItem> Items { get; } = new ObservableCollection<InventoryItem>();

        public string NewName
        {
            get { return _newName; }
            set { Set(ref _newName, value); }
        }

        public string NewPriceText
        {
            get { return _newPriceText; }
            set { Set(ref _newPriceText, value); }
        }

        public string Message
        {
            get { return _message; }
            set { Set(ref _message, value); }
        }

        public InventoryItem SelectedItem
        {
            get { return _selectedItem; }
            set { Set(ref _selectedItem, value); }
        }

        public RelayCommand AddItemCommand { get; }
        public RelayCommand DeleteItemCommand { get; }
        public RelayCommand EditItemCommand { get; }

        public InventoryViewModel(DatabaseService service)
        {
            _service = service;
            _service.Changed += (s, e) => Load();
            Load();

            AddItemCommand = new RelayCommand(AddItem);
            DeleteItemCommand = new RelayCommand(DeleteItem, () => SelectedItem != null);
            EditItemCommand = new RelayCommand(EditItem, () => SelectedItem != null);
        }

        private void Load()
        {
            Items.Clear();
            foreach (var item in _service.GetItems()) Items.Add(item);
        }

        private void AddItem()
        {
            if (string.IsNullOrWhiteSpace(NewName))
            {
                Message = "Введите название инвентаря.";
                return;
            }

            decimal price;
            if (!decimal.TryParse(NewPriceText, NumberStyles.Number, CultureInfo.CurrentCulture, out price)
                && !decimal.TryParse(NewPriceText, NumberStyles.Number, CultureInfo.InvariantCulture, out price))
            {
                Message = "Введите корректную цену.";
                return;
            }

            try
            {
                _service.AddItem(NewName, price);
                NewName = "";
                NewPriceText = "";
                Message = "Инвентарь добавлен.";
            }
            catch (Exception ex)
            {
                Message = ex.Message;
            }
        }

        private void DeleteItem()
        {
            if (SelectedItem == null) return;

            if (SelectedItem.Status == ItemStatus.Rented)
            {
                Message = "Нельзя удалить инвентарь, пока он в аренде!";
                return;
            }

            try
            {
                _service.DeleteItem(SelectedItem.Id);
                Message = "Инвентарь удален.";
            }
            catch (Exception ex)
            {
                Message = ex.Message;
            }
        }

        private void EditItem()
        {
            if (SelectedItem == null) return;

            if (string.IsNullOrWhiteSpace(NewName))
            {
                Message = "Введите новое название в поле 'Название'.";
                return;
            }

            decimal price;
            if (!decimal.TryParse(NewPriceText, NumberStyles.Number, CultureInfo.CurrentCulture, out price)
                && !decimal.TryParse(NewPriceText, NumberStyles.Number, CultureInfo.InvariantCulture, out price))
            {
                Message = "Введите корректную цену.";
                return;
            }

            try
            {
                _service.UpdateItem(SelectedItem.Id, NewName, price);
                NewName = "";
                NewPriceText = "";
                Message = "Данные инвентаря обновлены.";
            }
            catch (Exception ex)
            {
                Message = ex.Message;
            }
        }
    }

    public class ClientsViewModel : ViewModelBase
    {
        private readonly DatabaseService _service;

        private string _newFullName = "";
        private string _newPhone = "";
        private string _message = "";

        public ObservableCollection<Client> Items { get; } = new ObservableCollection<Client>();

        public string NewFullName
        {
            get { return _newFullName; }
            set { Set(ref _newFullName, value); }
        }

        public string NewPhone
        {
            get { return _newPhone; }
            set { Set(ref _newPhone, value); }
        }

        public string Message
        {
            get { return _message; }
            set { Set(ref _message, value); }
        }

        public RelayCommand AddClientCommand { get; }

        public ClientsViewModel(DatabaseService service)
        {
            _service = service;
            _service.Changed += (s, e) => Load();
            Load();

            AddClientCommand = new RelayCommand(AddClient);
        }

        private void Load()
        {
            Items.Clear();
            foreach (var client in _service.GetClients()) Items.Add(client);
        }

        private void AddClient()
        {
            if (string.IsNullOrWhiteSpace(NewFullName))
            {
                Message = "Введите ФИО клиента.";
                return;
            }

            try
            {
                _service.AddClient(NewFullName, NewPhone);
                NewFullName = "";
                NewPhone = "";
                Message = "Клиент добавлен.";
            }
            catch (Exception ex)
            {
                Message = ex.Message;
            }
        }
    }

    public class RentalsViewModel : ViewModelBase
    {
        private readonly DatabaseService _service;

        private Client _selectedClient;
        private InventoryItem _selectedItem;
        private Rental _selectedRental;
        private DateTime? _startDate = DateTime.Today;
        private DateTime? _endDate = DateTime.Today;

        private int _startHour = 10;
        private string _startMinute = "00";
        private int _endHour = 18;
        private string _endMinute = "00";

        private string _message = "";

        public ObservableCollection<Client> Clients { get; } = new ObservableCollection<Client>();
        public ObservableCollection<InventoryItem> AvailableItems { get; } = new ObservableCollection<InventoryItem>();
        public ObservableCollection<Rental> Rentals { get; } = new ObservableCollection<Rental>();

        public List<int> HoursList { get; } = Enumerable.Range(0, 24).ToList();
        public List<string> MinutesList { get; } = new List<string> { "00", "15", "30", "45" };

        public Client SelectedClient
        {
            get { return _selectedClient; }
            set { Set(ref _selectedClient, value); }
        }

        public InventoryItem SelectedItem
        {
            get { return _selectedItem; }
            set { if (Set(ref _selectedItem, value)) OnPropertyChanged(nameof(EstimatedCost)); }
        }

        public Rental SelectedRental
        {
            get { return _selectedRental; }
            set { Set(ref _selectedRental, value); }
        }

        public DateTime? StartDate
        {
            get { return _startDate; }
            set { if (Set(ref _startDate, value)) OnPropertyChanged(nameof(EstimatedCost)); }
        }

        public DateTime? EndDate
        {
            get { return _endDate; }
            set { if (Set(ref _endDate, value)) OnPropertyChanged(nameof(EstimatedCost)); }
        }

        public int StartHour
        {
            get { return _startHour; }
            set { if (Set(ref _startHour, value)) { OnPropertyChanged(nameof(StartTime)); OnPropertyChanged(nameof(EstimatedCost)); } }
        }
        public string StartMinute
        {
            get { return _startMinute; }
            set { if (Set(ref _startMinute, value)) { OnPropertyChanged(nameof(StartTime)); OnPropertyChanged(nameof(EstimatedCost)); } }
        }

        public int EndHour
        {
            get { return _endHour; }
            set { if (Set(ref _endHour, value)) { OnPropertyChanged(nameof(EndTime)); OnPropertyChanged(nameof(EstimatedCost)); } }
        }
        public string EndMinute
        {
            get { return _endMinute; }
            set { if (Set(ref _endMinute, value)) { OnPropertyChanged(nameof(EndTime)); OnPropertyChanged(nameof(EstimatedCost)); } }
        }

        public string StartTime { get { return $"{StartHour}:{StartMinute}"; } }
        public string EndTime { get { return $"{EndHour}:{EndMinute}"; } }

        public string Message
        {
            get { return _message; }
            set { Set(ref _message, value); }
        }

        public string EstimatedCost
        {
            get
            {
                if (SelectedItem == null) return "—";
                DateTime start, end;
                if (!TryGetPeriod(out start, out end)) return "—";
                if (end <= start) return "—";
                return string.Format("{0:N2} ₽", CalculateCost(SelectedItem, start, end));
            }
        }

        public RelayCommand CreateRentalCommand { get; }
        public RelayCommand CompleteRentalCommand { get; }

        public RentalsViewModel(DatabaseService service)
        {
            _service = service;
            _service.Changed += (s, e) => Load();

            foreach (var client in _service.GetClients()) Clients.Add(client);
            Load();

            CreateRentalCommand = new RelayCommand(CreateRental);
            CompleteRentalCommand = new RelayCommand(
                CompleteRental,
                () => SelectedRental != null && SelectedRental.Status == RentalStatus.Active);
        }

        private void Load()
        {
            Clients.Clear();
            foreach (var c in _service.GetClients()) Clients.Add(c);

            AvailableItems.Clear();
            foreach (var item in _service.GetAvailableItems()) AvailableItems.Add(item);

            Rentals.Clear();
            foreach (var rental in _service.GetRentals()) Rentals.Add(rental);
        }

        private bool TryGetPeriod(out DateTime start, out DateTime end)
        {
            start = default(DateTime);
            end = default(DateTime);

            if (StartDate == null || EndDate == null) return false;

            TimeSpan startTime, endTime;
            if (!TimeSpan.TryParse(StartTime, CultureInfo.InvariantCulture, out startTime)) return false;
            if (!TimeSpan.TryParse(EndTime, CultureInfo.InvariantCulture, out endTime)) return false;

            start = StartDate.Value.Date + startTime;
            end = EndDate.Value.Date + endTime;
            return true;
        }

        private void CreateRental()
        {
            if (SelectedClient == null) { Message = "Выберите клиента."; return; }
            if (SelectedItem == null) { Message = "Выберите инвентарь."; return; }

            DateTime start, end;
            if (!TryGetPeriod(out start, out end)) { Message = "Укажите даты и время."; return; }

            decimal cost = CalculateCost(SelectedItem, start, end);
            string error = _service.AddRental(SelectedClient, SelectedItem, start, end, cost);

            if (error != null)
            {
                Message = error;
                return;
            }

            SelectedItem = null;
            Message = "Аренда оформлена.";
        }

        private void CompleteRental()
        {
            if (SelectedRental == null) return;
            _service.CompleteRental(SelectedRental);
            Message = "Аренда завершена, инвентарь снова доступен.";
        }

        // Вспомогательный метод для расчета стоимости
        private decimal CalculateCost(InventoryItem item, DateTime start, DateTime end)
        {
            var duration = end - start;
            decimal hours = (decimal)Math.Ceiling(duration.TotalHours);
            if (hours <= 0) hours = 1;
            return hours * item.PricePerHour;
        }
    }
}