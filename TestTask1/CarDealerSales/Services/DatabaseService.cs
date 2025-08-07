using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;

namespace CarDealerSales.Services
{
    public class DatabaseService
    {
        private readonly string _dbPath = "CarDealerSales.db";
        private readonly string _connectionString;

        public DatabaseService()
        {
            _connectionString = $"Data Source={_dbPath};Version=3;";
            if (!File.Exists(_dbPath))
            {
                SQLiteConnection.CreateFile(_dbPath);
                InitializeDatabase();
                GenerateTestData();
            }
        }

        private void InitializeDatabase()
        {
            using (var conn = new SQLiteConnection(_connectionString))
            {
                conn.Open();
                var cmd = conn.CreateCommand();
                cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS Brand (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS Model (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    BrandId INTEGER,
    FOREIGN KEY (BrandId) REFERENCES Brand(Id)
);
CREATE TABLE IF NOT EXISTS Color (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS Configuration (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS Car (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ModelId INTEGER,
    ColorId INTEGER,
    ConfigurationId INTEGER,
    Price REAL NOT NULL,
    FOREIGN KEY (ModelId) REFERENCES Model(Id),
    FOREIGN KEY (ColorId) REFERENCES Color(Id),
    FOREIGN KEY (ConfigurationId) REFERENCES Configuration(Id)
);
CREATE TABLE IF NOT EXISTS [Order] (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CarId INTEGER,
    OrderDate DATE,
    FOREIGN KEY (CarId) REFERENCES Car(Id)
);
";
                cmd.ExecuteNonQuery();
            }
        }

        private void GenerateTestData()
        {
            var brands = new[] { "Toyota", "BMW", "Audi", "Ford", "Kia" };
            var models = new[] { "Corolla", "Camry", "X5", "A4", "Rio", "Focus", "Q7", "Ceed" };
            var colors = new[] { "Белый", "Черный", "Серый", "Красный", "Синий" };
            var configs = new[] { "Базовая", "Комфорт", "Люкс" };
            var rand = new Random();
            var startDate = DateTime.Now.AddYears(-5);

            using (var conn = new SQLiteConnection(_connectionString))
            {
                conn.Open();
                var tx = conn.BeginTransaction();
                var cmd = conn.CreateCommand();

                // Insert Brands
                foreach (var brand in brands)
                {
                    cmd.CommandText = $"INSERT INTO Brand (Name) VALUES ('{brand}')";
                    cmd.ExecuteNonQuery();
                }
                // Insert Colors
                foreach (var color in colors)
                {
                    cmd.CommandText = $"INSERT INTO Color (Name) VALUES ('{color}')";
                    cmd.ExecuteNonQuery();
                }
                // Insert Configurations
                foreach (var cfg in configs)
                {
                    cmd.CommandText = $"INSERT INTO Configuration (Name) VALUES ('{cfg}')";
                    cmd.ExecuteNonQuery();
                }
                // Insert Models
                for (int i = 0; i < models.Length; i++)
                {
                    int brandId = (i % brands.Length) + 1;
                    cmd.CommandText = $"INSERT INTO Model (Name, BrandId) VALUES ('{models[i]}', {brandId})";
                    cmd.ExecuteNonQuery();
                }
                // Insert Cars
                for (int i = 1; i <= models.Length; i++)
                {
                    for (int j = 1; j <= colors.Length; j++)
                    {
                        for (int k = 1; k <= configs.Length; k++)
                        {
                            double price = rand.Next(800000, 4000000);
                            cmd.CommandText = $"INSERT INTO Car (ModelId, ColorId, ConfigurationId, Price) VALUES ({i}, {j}, {k}, {price})";
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
                // Insert Orders (1000+)
                int carCount = models.Length * colors.Length * configs.Length;
                for (int i = 0; i < 1200; i++)
                {
                    int carId = rand.Next(1, carCount + 1);
                    DateTime orderDate = startDate.AddDays(rand.Next(0, 5 * 365));
                    cmd.CommandText = $"INSERT INTO [Order] (CarId, OrderDate) VALUES ({carId}, '{orderDate:yyyy-MM-dd}')";
                    cmd.ExecuteNonQuery();
                }
                tx.Commit();
            }
        }

        public List<string> GetModels()
        {
            var result = new List<string>();
            using (var conn = new SQLiteConnection(_connectionString))
            {
                conn.Open();
                var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT DISTINCT Name FROM Model ORDER BY Name";
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                        result.Add(reader.GetString(0));
                }
            }
            return result;
        }

        public List<int> GetYears()
        {
            var result = new List<int>();
            using (var conn = new SQLiteConnection(_connectionString))
            {
                conn.Open();
                var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT DISTINCT strftime('%Y', OrderDate) as Year FROM [Order] ORDER BY Year";
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                        result.Add(int.Parse(reader.GetString(0)));
                }
            }
            return result;
        }

        public List<(string ModelName, double TotalSales)> GetSalesByYear(int year, string model = null)
        {
            var result = new List<(string, double)>();
            using (var conn = new SQLiteConnection(_connectionString))
            {
                conn.Open();
                var cmd = conn.CreateCommand();
                cmd.CommandText = @"SELECT m.Name, SUM(c.Price) as TotalSales
FROM [Order] o
JOIN Car c ON o.CarId = c.Id
JOIN Model m ON c.ModelId = m.Id
WHERE strftime('%Y', o.OrderDate) = @year" + (model != null ? " AND m.Name = @model" : "") + @"
GROUP BY m.Name";
                cmd.Parameters.AddWithValue("@year", year.ToString());
                if (model != null)
                    cmd.Parameters.AddWithValue("@model", model);
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                        result.Add((reader.GetString(0), reader.GetDouble(1)));
                }
            }
            return result;
        }
    }
} 