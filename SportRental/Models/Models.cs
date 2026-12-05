namespace SportRental.Models
{
    public enum ItemStatus { Available, Rented }

    public enum RentalStatus { Active, Completed }

    public class InventoryItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public decimal PricePerHour { get; set; }
        public ItemStatus Status { get; set; } = ItemStatus.Available;

        public string StatusText
        {
            get { return Status == ItemStatus.Available ? "Доступен" : "Выдан"; }
        }
    }

    public class Client
    {
        public int Id { get; set; }
        public string FullName { get; set; } = "";
        public string Phone { get; set; } = "";
    }

    public class Rental
    {
        public int Id { get; set; }
        public Client Client { get; set; }
        public InventoryItem Item { get; set; }
        public System.DateTime Start { get; set; }
        public System.DateTime End { get; set; }
        public decimal Cost { get; set; }
        public RentalStatus Status { get; set; } = RentalStatus.Active;

        public string ClientName
        {
            get { return Client.FullName; }
        }

        public string ItemName
        {
            get { return Item.Name; }
        }

        public string StatusText
        {
            get { return Status == RentalStatus.Active ? "Активна" : "Завершена"; }
        }
    }
}