using Microsoft.Data.Sqlite;

namespace MarketWatch_API.Data
{
    public class DatabaseService
    {
        private readonly string _connectionString = "Data Source=marketwatch.db";

        public DatabaseService()
        {
            InitializeDatabase();
        }

        private void InitializeDatabase()
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            // 1. Create all tables FIRST
            var command = connection.CreateCommand();
            command.CommandText = @"
                CREATE TABLE IF NOT EXISTS Users (
                    UserId INTEGER PRIMARY KEY AUTOINCREMENT,
                    FullName TEXT NOT NULL,
                    Email TEXT NOT NULL UNIQUE,
                    Password TEXT NOT NULL,
                    Role TEXT NOT NULL
                );

                CREATE TABLE IF NOT EXISTS Stalls (
                    StallId INTEGER PRIMARY KEY AUTOINCREMENT,
                    VendorId INTEGER NOT NULL,
                    StallNumber TEXT NOT NULL UNIQUE,
                    StallName TEXT NOT NULL,
                    Section TEXT NOT NULL,
                    FOREIGN KEY (VendorId) REFERENCES Users(UserId)
                );

                CREATE TABLE IF NOT EXISTS Categories (
                    CategoryId INTEGER PRIMARY KEY AUTOINCREMENT,
                    CategoryName TEXT NOT NULL UNIQUE
                );

                CREATE TABLE IF NOT EXISTS Products (
                    ProductId INTEGER PRIMARY KEY AUTOINCREMENT,
                    CategoryId INTEGER NOT NULL,
                    ProductName TEXT NOT NULL,
                    Unit TEXT NOT NULL,
                    PriceCeiling REAL DEFAULT 0,
                    ImageUrl TEXT DEFAULT 'images/default-product.png',
                    FOREIGN KEY (CategoryId) REFERENCES Categories(CategoryId)
                );

                CREATE TABLE IF NOT EXISTS PriceRecords (
                    PriceRecordId INTEGER PRIMARY KEY AUTOINCREMENT,
                    StallId INTEGER NOT NULL,
                    ProductId INTEGER NOT NULL,
                    Price REAL NOT NULL,
                    Status TEXT DEFAULT 'PendingStaff',
                    DateSubmitted TEXT NOT NULL,
                    FOREIGN KEY (StallId) REFERENCES Stalls(StallId),
                    FOREIGN KEY (ProductId) REFERENCES Products(ProductId)
                );

                CREATE TABLE IF NOT EXISTS PriceReports (
                    ReportId INTEGER PRIMARY KEY AUTOINCREMENT,
                    ProductName TEXT NOT NULL,
                    StallName TEXT NOT NULL,
                    DisplayedPrice REAL DEFAULT 0,
                    ObservedPrice REAL NOT NULL,
                    DateObserved TEXT,
                    TimeObserved TEXT,
                    ReportType TEXT NOT NULL,
                    Evidence TEXT DEFAULT 'No attachment',
                    Status TEXT DEFAULT 'Open'
                );
            ";
            command.ExecuteNonQuery();

            // 2. Insert default users and stalls AFTER tables exist
            var seedCommand = connection.CreateCommand();
            seedCommand.CommandText = @"
                INSERT OR IGNORE INTO Users (UserId, FullName, Email, Password, Role) VALUES 
                    (1, 'Admin User', 'admin@marketwatch.ph', 'admin123', 'Admin'),
                    (2, 'Staff User', 'staff@marketwatch.ph', 'staff123', 'Staff'),
                    (3, 'Vendor One', 'vendor1@marketwatch.ph', 'vendor123', 'Vendor'),
                    (4, 'Vendor Two', 'vendor2@marketwatch.ph', 'vendor456', 'Vendor');

                INSERT OR IGNORE INTO Stalls (StallId, VendorId, StallNumber, StallName, Section) VALUES
                    (1, 3, 'A-101', 'Stall One', 'Vegetables'),
                    (2, 4, 'B-102', 'Stall Two', 'Fruits');
            ";
            seedCommand.ExecuteNonQuery();
        }

        public SqliteConnection GetConnection()
        {
            var connection = new SqliteConnection(_connectionString);
            connection.Open();
            return connection;
        }
    }
}
