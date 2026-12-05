using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using System.IO;
using System.Linq;
using SportRental.Models;

namespace SportRental.Services
{
    public class DatabaseService
    {
        private readonly string _connectionString;
        private readonly string _dbPath;

        public event EventHandler Changed;

        public DatabaseService(string dbPath = null)
        {
            // Если путь не передан, кладем базу рядом с exe-файлом
            _dbPath = dbPath ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "sportrental.db");
            _connectionString = $"Data Source={_dbPath};Version=3;Foreign Keys=True;";

            InitializeDatabase();
        }

        // ==========================================================
        // БАЗОВЫЕ МЕТОДЫ (Внутренние)
        // ==========================================================

        private SQLiteConnection OpenConnection()
        {
            var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            return conn;
        }

        private void InitializeDatabase()
        {
            bool isNew = !File.Exists(_dbPath);

            using (var conn = OpenConnection())
            using (var cmd = conn.CreateCommand())
            {
                // Создаем таблицы, если их нет
                cmd.CommandText = @"
                    CREATE TABLE IF NOT EXISTS Clients (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        FullName TEXT NOT NULL,
                        Phone TEXT
                    );
                    CREATE TABLE IF NOT EXISTS InventoryItems (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Name TEXT NOT NULL,
                        PricePerHour REAL NOT NULL,
                        Status INTEGER NOT NULL
                    );
                    CREATE TABLE IF NOT EXISTS Rentals (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        ClientId INTEGER NOT NULL,
                        ItemId INTEGER NOT NULL,
                        Start TEXT NOT NULL,
                        [End] TEXT NOT NULL,
                        Cost REAL NOT NULL,
                        Status INTEGER NOT NULL,
                        FOREIGN KEY(ClientId) REFERENCES Clients(Id),
                        FOREIGN KEY(ItemId) REFERENCES InventoryItems(Id)
                    );";
                cmd.ExecuteNonQuery();
            }

            if (isNew) SeedData();
        }

        private void SeedData()
        {
            // Заполнение тестовыми данными при первом запуске
            AddClient("Иванов Иван Иванович", "+7 999 111-22-33");
            AddClient("Петрова Анна Сергеевна", "+7 999 444-55-66");
            AddClient("Сидоров Петр Алексеевич", "+7 999 777-88-99");

            AddItem("Сноуборд", 300);
            AddItem("Горные лыжи", 500);
            AddItem("Ролики", 200);
            AddItem("Велосипед", 400);
        }

        // ==========================================================
        // ЧТЕНИЕ ДАННЫХ (Get)
        // ==========================================================

        public List<Client> GetClients()
        {
            var list = new List<Client>();
            using (var conn = OpenConnection())
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT Id, FullName, Phone FROM Clients ORDER BY Id";
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) list.Add(MapClient(r));
            }
            return list;
        }

        public List<InventoryItem> GetItems()
        {
            var list = new List<InventoryItem>();
            using (var conn = OpenConnection())
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT Id, Name, PricePerHour, Status FROM InventoryItems ORDER BY Id";
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) list.Add(MapItem(r));
            }
            return list;
        }

        public List<InventoryItem> GetAvailableItems()
        {
            // Берем только те, у которых статус "Доступен"
            return GetItems().Where(i => i.Status == ItemStatus.Available).ToList();
        }

        public List<Rental> GetRentals()
        {
            var list = new List<Rental>();
            using (var conn = OpenConnection())
            using (var cmd = conn.CreateCommand())
            {
                // JOIN-запрос связывает три таблицы в одну строку
                cmd.CommandText = @"
                    SELECT r.Id, r.Start, r.[End], r.Cost, r.Status,
                           c.Id, c.FullName, c.Phone,
                           i.Id, i.Name, i.PricePerHour, i.Status
                    FROM Rentals r
                    JOIN Clients c ON c.Id = r.ClientId
                    JOIN InventoryItems i ON i.Id = r.ItemId
                    ORDER BY r.Id DESC";
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new Rental
                        {
                            Id = r.GetInt32(0),
                            Start = DateTime.Parse(r.GetString(1), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                            End = DateTime.Parse(r.GetString(2), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                            Cost = (decimal)r.GetDouble(3),
                            Status = (RentalStatus)r.GetInt32(4),
                            Client = new Client { Id = r.GetInt32(5), FullName = r.GetString(6), Phone = r.IsDBNull(7) ? "" : r.GetString(7) },
                            Item = new InventoryItem { Id = r.GetInt32(8), Name = r.GetString(9), PricePerHour = (decimal)r.GetDouble(10), Status = (ItemStatus)r.GetInt32(11) }
                        });
                    }
                }
            }
            return list;
        }

        // ==========================================================
        // ДОБАВЛЕНИЕ И ИЗМЕНЕНИЕ (Add / Update)
        // ==========================================================

        public int AddClient(string fullName, string phone)
        {
            if (string.IsNullOrWhiteSpace(fullName)) throw new ArgumentException("ФИО не может быть пустым.");

            using (var conn = OpenConnection())
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "INSERT INTO Clients(FullName, Phone) VALUES(@n, @p); SELECT last_insert_rowid();";
                cmd.Parameters.AddWithValue("@n", fullName.Trim());
                cmd.Parameters.AddWithValue("@p", (phone ?? "").Trim());
                var id = Convert.ToInt32(cmd.ExecuteScalar());
                Changed?.Invoke(this, EventArgs.Empty); // Сообщаем программе, что данные изменились
                return id;
            }
        }

        public int AddItem(string name, decimal pricePerHour)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Название не может быть пустым.");
            if (pricePerHour < 0) throw new ArgumentException("Цена не может быть отрицательной.");

            using (var conn = OpenConnection())
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "INSERT INTO InventoryItems(Name, PricePerHour, Status) VALUES(@n, @p, @s); SELECT last_insert_rowid();";
                cmd.Parameters.AddWithValue("@n", name.Trim());
                cmd.Parameters.AddWithValue("@p", (double)pricePerHour);
                cmd.Parameters.AddWithValue("@s", (int)ItemStatus.Available);
                var id = Convert.ToInt32(cmd.ExecuteScalar());
                Changed?.Invoke(this, EventArgs.Empty);
                return id;
            }
        }

        public string AddRental(Client client, InventoryItem item, DateTime start, DateTime end, decimal cost)
        {
            if (item == null || client == null) return "Не выбран клиент или инвентарь.";
            if (end <= start) return "Дата окончания должна быть позже даты начала.";

            using (var conn = OpenConnection())
            using (var tx = conn.BeginTransaction())
            {
                // 1. Проверяем, не выдан ли уже предмет
                using (var check = conn.CreateCommand())
                {
                    check.CommandText = "SELECT Status FROM InventoryItems WHERE Id=@id";
                    check.Parameters.AddWithValue("@id", item.Id);
                    var obj = check.ExecuteScalar();
                    if (obj == null) return "Инвентарь не найден.";
                    if (Convert.ToInt32(obj) != (int)ItemStatus.Available) return "Этот инвентарь уже выдан.";
                }

                // 2. Записываем аренду
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "INSERT INTO Rentals(ClientId, ItemId, Start, [End], Cost, Status) VALUES(@c, @i, @s, @e, @cost, @st)";
                    cmd.Parameters.AddWithValue("@c", client.Id);
                    cmd.Parameters.AddWithValue("@i", item.Id);
                    cmd.Parameters.AddWithValue("@s", start.ToString("o", CultureInfo.InvariantCulture));
                    cmd.Parameters.AddWithValue("@e", end.ToString("o", CultureInfo.InvariantCulture));
                    cmd.Parameters.AddWithValue("@cost", (double)cost);
                    cmd.Parameters.AddWithValue("@st", (int)RentalStatus.Active);
                    cmd.ExecuteNonQuery();
                }

                // 3. Меняем статус предмета на "Выдан"
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE InventoryItems SET Status=@s WHERE Id=@id";
                    cmd.Parameters.AddWithValue("@s", (int)ItemStatus.Rented);
                    cmd.Parameters.AddWithValue("@id", item.Id);
                    cmd.ExecuteNonQuery();
                }

                tx.Commit(); // Фиксируем изменения
            }

            Changed?.Invoke(this, EventArgs.Empty);
            return null;
        }

        public void CompleteRental(Rental rental)
        {
            if (rental == null) return;

            using (var conn = OpenConnection())
            using (var tx = conn.BeginTransaction())
            {
                // 1. Закрываем аренду
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE Rentals SET Status=@s WHERE Id=@id";
                    cmd.Parameters.AddWithValue("@s", (int)RentalStatus.Completed);
                    cmd.Parameters.AddWithValue("@id", rental.Id);
                    cmd.ExecuteNonQuery();
                }

                // 2. Возвращаем предмет (делаем его "Доступным")
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE InventoryItems SET Status=@s WHERE Id=@id";
                    cmd.Parameters.AddWithValue("@s", (int)ItemStatus.Available);
                    cmd.Parameters.AddWithValue("@id", rental.Item.Id);
                    cmd.ExecuteNonQuery();
                }

                tx.Commit();
            }

            Changed?.Invoke(this, EventArgs.Empty);
        }

        // ==========================================================
        // ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ (Маппинг)
        // ==========================================================

        // Превращает строку из БД в объект Client
        private Client MapClient(SQLiteDataReader r)
        {
            return new Client
            {
                Id = r.GetInt32(0),
                FullName = r.GetString(1),
                Phone = r.IsDBNull(2) ? "" : r.GetString(2)
            };
        }

        // Превращает строку из БД в объект InventoryItem
        private InventoryItem MapItem(SQLiteDataReader r)
        {
            return new InventoryItem
            {
                Id = r.GetInt32(0),
                Name = r.GetString(1),
                PricePerHour = (decimal)r.GetDouble(2),
                Status = (ItemStatus)r.GetInt32(3)
            };
        }
        public void UpdateItem(int id, string name, decimal pricePerHour)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Название не может быть пустым.");
            if (pricePerHour < 0)
                throw new ArgumentException("Цена не может быть отрицательной.");

            using (var conn = OpenConnection())
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "UPDATE InventoryItems SET Name=@n, PricePerHour=@p WHERE Id=@id";
                cmd.Parameters.AddWithValue("@n", name.Trim());
                cmd.Parameters.AddWithValue("@p", (double)pricePerHour);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }

            Changed?.Invoke(this, EventArgs.Empty);
        }

        public void DeleteItem(int id)
        {
            using (var conn = OpenConnection())
            {
                // Проверяем, есть ли активные аренды этого инвентаря
                using (var check = conn.CreateCommand())
                {
                    check.CommandText = "SELECT COUNT(*) FROM Rentals WHERE ItemId=@id AND Status=0"; // 0 = Active
                    check.Parameters.AddWithValue("@id", id);
                    long activeRentals = (long)check.ExecuteScalar();
                    if (activeRentals > 0)
                        throw new InvalidOperationException("Нельзя удалить инвентарь, так как он сейчас находится в аренде.");
                }

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "DELETE FROM InventoryItems WHERE Id=@id";
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
            }

            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}