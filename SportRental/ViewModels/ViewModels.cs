using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using SportRental.Services;

namespace SportRental.ViewModels
{
    // управляет вкладкой инвентаря (добавление, удаление, редактирование)
    public class InventoryViewModel : ViewModelBase
    {
        private readonly DatabaseService _service;
        private readonly IDialogService _dialog;
        private string _newName = "", _newPriceText = "";
        private InventoryItem _selectedItem;

        public ObservableCollection<InventoryItem> Items { get; } = new ObservableCollection<InventoryItem>();
        public string NewName { get => _newName; set => Set(ref _newName, value); }
        public string NewPriceText { get => _newPriceText; set => Set(ref _newPriceText, value); }
        public InventoryItem SelectedItem { get => _selectedItem; set => Set(ref _selectedItem, value); }

        public RelayCommand AddItemCommand { get; }
        public RelayCommand DeleteItemCommand { get; }
        public RelayCommand EditItemCommand { get; }

        public InventoryViewModel(DatabaseService service, IDialogService dialog)
        {
            _service = service;
            _dialog = dialog;
            _service.Changed += (s, e) => Load();
            Load();

            AddItemCommand = new RelayCommand(AddItem);
            DeleteItemCommand = new RelayCommand(DeleteItem, () => SelectedItem != null);
            EditItemCommand = new RelayCommand(EditItem, () => SelectedItem != null);
        }

        // подгружает список предметов из базы
        private void Load() { Items.Clear(); foreach (var i in _service.GetItems()) Items.Add(i); }

        // проверяет, является ли введенный текст корректной ценой
        private bool TryReadPrice(out decimal price) =>
            decimal.TryParse(NewPriceText, NumberStyles.Number, CultureInfo.CurrentCulture, out price) ||
            decimal.TryParse(NewPriceText, NumberStyles.Number, CultureInfo.InvariantCulture, out price);

        // добавляет новый предмет
        private void AddItem()
        {
            if (string.IsNullOrWhiteSpace(NewName)) { _dialog.ShowError("Введите название инвентаря."); return; }
            if (!TryReadPrice(out var price)) { _dialog.ShowError("Введите корректную цену."); return; }

            try
            {
                _service.AddItem(NewName, price);
                NewName = ""; NewPriceText = "";
                _dialog.ShowInfo("Инвентарь добавлен.");
            }
            catch (Exception ex) { _dialog.ShowError(ex.Message); }
        }

        // удаляет выбранный предмет (если он не в аренде)
        private void DeleteItem()
        {
            if (SelectedItem == null) return;
            if (SelectedItem.Status == ItemStatus.Rented) { _dialog.ShowError("Нельзя удалить инвентарь, пока он в аренде!"); return; }

            try
            {
                _service.DeleteItem(SelectedItem.Id);
                _dialog.ShowInfo("Инвентарь удален.");
            }
            catch (Exception ex) { _dialog.ShowError(ex.Message); }
        }

        // обновляет название и цену выбранного предмета
        private void EditItem()
        {
            if (SelectedItem == null) return;
            if (string.IsNullOrWhiteSpace(NewName)) { _dialog.ShowError("Введите новое название в поле 'Название'."); return; }
            if (!TryReadPrice(out var price)) { _dialog.ShowError("Введите корректную цену."); return; }

            try
            {
                _service.UpdateItem(SelectedItem.Id, NewName, price);
                NewName = ""; NewPriceText = "";
                _dialog.ShowInfo("Данные инвентаря обновлены.");
            }
            catch (Exception ex) { _dialog.ShowError(ex.Message); }
        }
    }

    // управляет вкладкой клиентов (только добавление)
    public class ClientsViewModel : ViewModelBase
    {
        private readonly DatabaseService _service;
        private readonly IDialogService _dialog;
        private string _newFullName = "", _newPhone = "";

        public ObservableCollection<Client> Items { get; } = new ObservableCollection<Client>();
        public string NewFullName { get => _newFullName; set => Set(ref _newFullName, value); }
        public string NewPhone { get => _newPhone; set => Set(ref _newPhone, value); }

        public RelayCommand AddClientCommand { get; }

        public ClientsViewModel(DatabaseService service, IDialogService dialog)
        {
            _service = service;
            _dialog = dialog;
            _service.Changed += (s, e) => Load();
            Load();
            AddClientCommand = new RelayCommand(AddClient);
        }

        // подгружает список клиентов из базы
        private void Load() { Items.Clear(); foreach (var c in _service.GetClients()) Items.Add(c); }

        // добавляет нового клиента
        private void AddClient()
        {
            if (string.IsNullOrWhiteSpace(NewFullName)) { _dialog.ShowError("Введите ФИО клиента."); return; }

            try
            {
                _service.AddClient(NewFullName, NewPhone);
                NewFullName = ""; NewPhone = "";
                _dialog.ShowInfo("Клиент добавлен.");
            }
            catch (Exception ex) { _dialog.ShowError(ex.Message); }
        }
    }

    // управляет вкладкой аренд (оформление, расчет стоимости, завершение)
    public class RentalsViewModel : ViewModelBase
    {
        private readonly DatabaseService _service;
        private readonly IDialogService _dialog;

        private Client _selectedClient;
        private InventoryItem _selectedItem;
        private Rental _selectedRental;
        private DateTime? _startDate = DateTime.Today, _endDate = DateTime.Today;
        private int _startHour = 10, _endHour = 18;
        private string _startMinute = "00", _endMinute = "00";

        public ObservableCollection<Client> Clients { get; } = new ObservableCollection<Client>();
        public ObservableCollection<InventoryItem> AvailableItems { get; } = new ObservableCollection<InventoryItem>();
        public ObservableCollection<Rental> Rentals { get; } = new ObservableCollection<Rental>();
        public List<int> HoursList { get; } = Enumerable.Range(0, 24).ToList();
        public List<string> MinutesList { get; } = new List<string> { "00", "15", "30", "45" };

        public Client SelectedClient { get => _selectedClient; set => Set(ref _selectedClient, value); }
        public Rental SelectedRental { get => _selectedRental; set => Set(ref _selectedRental, value); }

        // при изменении любого из этих полей пересчитывается стоимость
        public InventoryItem SelectedItem
        {
            get { return _selectedItem; }
            set
            {
                if (Set(ref _selectedItem, value))
                    OnPropertyChanged(nameof(EstimatedCost));
            }
        }

        public DateTime? StartDate
        {
            get { return _startDate; }
            set
            {
                if (Set(ref _startDate, value))
                    OnPropertyChanged(nameof(EstimatedCost));
            }
        }

        public DateTime? EndDate
        {
            get { return _endDate; }
            set
            {
                if (Set(ref _endDate, value))
                    OnPropertyChanged(nameof(EstimatedCost));
            }
        }

        public int StartHour
        {
            get { return _startHour; }
            set
            {
                if (Set(ref _startHour, value))
                    OnPropertyChanged(nameof(EstimatedCost));
            }
        }

        public string StartMinute
        {
            get { return _startMinute; }
            set
            {
                if (Set(ref _startMinute, value))
                    OnPropertyChanged(nameof(EstimatedCost));
            }
        }

        public int EndHour
        {
            get { return _endHour; }
            set
            {
                if (Set(ref _endHour, value))
                    OnPropertyChanged(nameof(EstimatedCost));
            }
        }

        public string EndMinute
        {
            get { return _endMinute; }
            set
            {
                if (Set(ref _endMinute, value))
                    OnPropertyChanged(nameof(EstimatedCost));
            }
        }

        // вычисляемая стоимость для отображения в интерфейсе
        public decimal? EstimatedCost
        {
            get
            {
                if (SelectedItem == null) return null;
                if (!TryGetPeriod(out var start, out var end) || end <= start) return null;
                return CalculateCost(SelectedItem, start, end);
            }
        }

        public RelayCommand CreateRentalCommand { get; }
        public RelayCommand CompleteRentalCommand { get; }

        public RentalsViewModel(DatabaseService service, IDialogService dialog)
        {
            _service = service;
            _dialog = dialog;
            _service.Changed += (s, e) => Load();
            Load();

            CreateRentalCommand = new RelayCommand(CreateRental);
            CompleteRentalCommand = new RelayCommand(CompleteRental, () => SelectedRental != null && SelectedRental.Status == RentalStatus.Active);
        }

        // обновляет списки клиентов, доступных предметов и аренд
        private void Load()
        {
            Clients.Clear(); foreach (var c in _service.GetClients()) Clients.Add(c);
            AvailableItems.Clear(); foreach (var i in _service.GetAvailableItems()) AvailableItems.Add(i);
            Rentals.Clear(); foreach (var r in _service.GetRentals()) Rentals.Add(r);
        }

        // собирает дату и время начала/конца из полей интерфейса
        private bool TryGetPeriod(out DateTime start, out DateTime end)
        {
            start = default; end = default;
            if (StartDate == null || EndDate == null) return false;

            start = StartDate.Value.Date + new TimeSpan(StartHour, int.Parse(StartMinute), 0);
            end = EndDate.Value.Date + new TimeSpan(EndHour, int.Parse(EndMinute), 0);
            return true;
        }

        // оформляет новую аренду
        private void CreateRental()
        {
            if (SelectedClient == null) { _dialog.ShowError("Выберите клиента."); return; }
            if (SelectedItem == null) { _dialog.ShowError("Выберите инвентарь."); return; }
            if (!TryGetPeriod(out var start, out var end)) { _dialog.ShowError("Укажите даты и время."); return; }

            string error = _service.AddRental(SelectedClient, SelectedItem, start, end, CalculateCost(SelectedItem, start, end));
            if (error != null) { _dialog.ShowError(error); return; }

            SelectedItem = null;
            _dialog.ShowInfo("Аренда оформлена.");
        }

        // завершает выбранную аренду
        private void CompleteRental()
        {
            if (SelectedRental == null) return;
            _service.CompleteRental(SelectedRental);
            _dialog.ShowInfo("Аренда завершена, инвентарь снова доступен.");
        }

        // считает стоимость: округляет время в большую сторону и умножает на цену за час
        private decimal CalculateCost(InventoryItem item, DateTime start, DateTime end)
        {
            decimal hours = (decimal)Math.Ceiling((end - start).TotalHours);
            return (hours <= 0 ? 1 : hours) * item.PricePerHour;
        }
    }
}