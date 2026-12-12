using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using System.IO;

namespace SportRental.Services
{
    // сервис для работы с базой данных sqlite (клиенты, инвентарь, аренды)
    public class DatabaseService
    {
        private readonly string _connectionString;
        private readonly string _dbPath;

        // событие, которое сообщает вьюмоделям, что данные изменились и надо перезагрузить таблицы
        public event EventHandler Changed;

        public DatabaseService(string dbPath = null)
        {
            // если путь не передан, кладем базу рядом с exe-файлом
            _dbPath = dbPath ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "sportrental.db");
            _connectionString = $"Data Source={_dbPath};Version=3;Foreign Keys=True;";
            InitializeDatabase();
        }

        // БАЗА 

        // открывает новое соединение с базой
        private SQLiteConnection OpenConnection()
        {
            var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            return conn;
        }

        // создает таблицы при первом запуске и заполняет тестовыми данными, если база новая
        private void InitializeDatabase()
        {
            bool isNew = !File.Exists(_dbPath);

            Exec(@"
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
                );");

            if (isNew) SeedData();
        }

        // закидывает тестовых клиентов и инвентарь при создании новой базы
        private void SeedData()
        {
            AddClient("Иванов Иван Иванович", "+7 999 111-22-33");
            AddClient("Петрова Анна Сергеевна", "+7 999 444-55-66");
            AddClient("Сидоров Петр Алексеевич", "+7 999 777-88-99");
            AddItem("Сноуборд", 300);
            AddItem("Горные лыжи", 500);
            AddItem("Ролики", 200);
            AddItem("Велосипед", 400);
        }

        //ХЕЛПЕРЫ 

        // выполняет запрос без возврата данных (insert, update, delete)
        private void Exec(string sql, params object[] args)
        {
            using (var conn = OpenConnection())
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = sql;
                // параметры передаются парами: сначала имя (@n), потом значение
                for (int i = 0; i < args.Length; i += 2)
                    cmd.Parameters.AddWithValue(args[i].ToString(), args[i + 1]);
                cmd.ExecuteNonQuery();
            }
        }

        // выполняет select и превращает каждую строку в объект через лямбду map
        private List<T> Query<T>(string sql, Func<SQLiteDataReader, T> map, params object[] args)
        {
            using (var conn = OpenConnection())
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = sql;
                for (int i = 0; i < args.Length; i += 2)
                    cmd.Parameters.AddWithValue(args[i].ToString(), args[i + 1]);

                using (var r = cmd.ExecuteReader())
                {
                    var list = new List<T>();
                    while (r.Read()) list.Add(map(r));
                    return list;
                }
            }
        }

        // выполняет запрос и возвращает одно значение (например, count или last_insert_rowid)
        private T Scalar<T>(string sql, params object[] args)
        {
            using (var conn = OpenConnection())
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = sql;
                for (int i = 0; i < args.Length; i += 2)
                    cmd.Parameters.AddWithValue(args[i].ToString(), args[i + 1]);
                return (T)Convert.ChangeType(cmd.ExecuteScalar(), typeof(T));
            }
        }

        // ЧТЕНИЕ 

        // получает всех клиентов из базы
        public List<Client> GetClients()
        {
            return Query("SELECT Id, FullName, Phone FROM Clients ORDER BY Id",
                r => new Client
                {
                    Id = r.GetInt32(0),
                    FullName = r.GetString(1),
                    Phone = r.IsDBNull(2) ? "" : r.GetString(2)
                });
        }

        // получает весь инвентарь из базы
        public List<InventoryItem> GetItems()
        {
            return Query("SELECT Id, Name, PricePerHour, Status FROM InventoryItems ORDER BY Id",
                r => new InventoryItem
                {
                    Id = r.GetInt32(0),
                    Name = r.GetString(1),
                    PricePerHour = (decimal)r.GetDouble(2),
                    Status = (ItemStatus)r.GetInt32(3)
                });
        }

        // получает только доступный инвентарь (не выданный в аренду)
        public List<InventoryItem> GetAvailableItems()
        {
            return Query("SELECT Id, Name, PricePerHour, Status FROM InventoryItems WHERE Status=@s ORDER BY Id",
                r => new InventoryItem
                {
                    Id = r.GetInt32(0),
                    Name = r.GetString(1),
                    PricePerHour = (decimal)r.GetDouble(2),
                    Status = (ItemStatus)r.GetInt32(3)
                },
                "@s", (int)ItemStatus.Available);
        }

        // получает все аренды (сразу подтягивает данные клиента и предмета через join)
        public List<Rental> GetRentals()
        {
            return Query(@"
                SELECT r.Id, r.Start, r.[End], r.Cost, r.Status,
                       c.Id, c.FullName, c.Phone,
                       i.Id, i.Name, i.PricePerHour, i.Status
                FROM Rentals r
                JOIN Clients c ON c.Id = r.ClientId
                JOIN InventoryItems i ON i.Id = r.ItemId
                ORDER BY r.Id DESC",
                r => new Rental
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


        // добавляет нового клиента и возвращает его id
        public int AddClient(string fullName, string phone)
        {
            if (string.IsNullOrWhiteSpace(fullName)) throw new ArgumentException("ФИО не может быть пустым.");
            int id = Scalar<int>("INSERT INTO Clients(FullName, Phone) VALUES(@n, @p); SELECT last_insert_rowid();",
                "@n", fullName.Trim(), "@p", (phone ?? "").Trim());
            Changed?.Invoke(this, EventArgs.Empty); // оповещаем вьюмодели
            return id;
        }

        // добавляет новый предмет инвентаря и возвращает его id
        public int AddItem(string name, decimal pricePerHour)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Название не может быть пустым.");
            if (pricePerHour < 0) throw new ArgumentException("Цена не может быть отрицательной.");
            int id = Scalar<int>("INSERT INTO InventoryItems(Name, PricePerHour, Status) VALUES(@n, @p, @s); SELECT last_insert_rowid();",
                "@n", name.Trim(), "@p", (double)pricePerHour, "@s", (int)ItemStatus.Available);
            Changed?.Invoke(this, EventArgs.Empty);
            return id;
        }

        // обновляет название и цену предмета
        public void UpdateItem(int id, string name, decimal pricePerHour)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Название не может быть пустым.");
            if (pricePerHour < 0) throw new ArgumentException("Цена не может быть отрицательной.");
            Exec("UPDATE InventoryItems SET Name=@n, PricePerHour=@p WHERE Id=@id",
                "@n", name.Trim(), "@p", (double)pricePerHour, "@id", id);
            Changed?.Invoke(this, EventArgs.Empty);
        }

        // удаляет предмет, но только если он не в аренде
        public void DeleteItem(int id)
        {
            int active = Scalar<int>("SELECT COUNT(*) FROM Rentals WHERE ItemId=@id AND Status=0", "@id", id);
            if (active > 0) throw new InvalidOperationException("Нельзя удалить инвентарь, так как он сейчас находится в аренде.");
            Exec("DELETE FROM InventoryItems WHERE Id=@id", "@id", id);
            Changed?.Invoke(this, EventArgs.Empty);
        }

        // оформляет новую аренду и меняет статус предмета на "выдан" (все в одной транзакции)
        public string AddRental(Client client, InventoryItem item, DateTime start, DateTime end, decimal cost)
        {
            if (item == null || client == null) return "Не выбран клиент или инвентарь.";
            if (end <= start) return "Дата окончания должна быть позже даты начала.";

            using (var conn = OpenConnection())
            using (var tx = conn.BeginTransaction())
            {
                // проверяем, что предмет все еще доступен
                using (var check = conn.CreateCommand())
                {
                    check.CommandText = "SELECT Status FROM InventoryItems WHERE Id=@id";
                    check.Parameters.AddWithValue("@id", item.Id);
                    var obj = check.ExecuteScalar();
                    if (obj == null) return "Инвентарь не найден.";
                    if (Convert.ToInt32(obj) != (int)ItemStatus.Available) return "Этот инвентарь уже выдан.";
                }

                // записываем саму аренду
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

                // меняем статус предмета
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE InventoryItems SET Status=@s WHERE Id=@id";
                    cmd.Parameters.AddWithValue("@s", (int)ItemStatus.Rented);
                    cmd.Parameters.AddWithValue("@id", item.Id);
                    cmd.ExecuteNonQuery();
                }

                tx.Commit();
            }

            Changed?.Invoke(this, EventArgs.Empty);
            return null; // null означает успех, иначе вернется текст ошибки
        }

        // завершает аренду и возвращает предмет обратно в доступные
        public void CompleteRental(Rental rental)
        {
            if (rental == null) return;

            using (var conn = OpenConnection())
            using (var tx = conn.BeginTransaction())
            {
                // ставим аренде статус "завершена"
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE Rentals SET Status=@s WHERE Id=@id";
                    cmd.Parameters.AddWithValue("@s", (int)RentalStatus.Completed);
                    cmd.Parameters.AddWithValue("@id", rental.Id);
                    cmd.ExecuteNonQuery();
                }

                // делаем предмет снова доступным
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
    }
}