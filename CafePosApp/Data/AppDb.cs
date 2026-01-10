using CafePosApp.Models;
using Microsoft.Data.Sqlite;

namespace CafePosApp.Data;

public static class AppDb
{
    private const string DatabaseFileName = "cafepos.db";

    public static string GetDatabasePath()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "data");
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, DatabaseFileName);
    }

    public static SqliteConnection OpenConnection()
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = GetDatabasePath(),
            Mode = SqliteOpenMode.ReadWriteCreate
        }.ToString();

        var connection = new SqliteConnection(connectionString);
        connection.Open();
        return connection;
    }

    public static void EnsureSchema()
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS Products (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Price REAL NOT NULL,
                ImagePath TEXT NULL,
                IsActive INTEGER NOT NULL DEFAULT 1
            );

            CREATE TABLE IF NOT EXISTS Sales (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CreatedAt TEXT NOT NULL,
                TableNo INTEGER NOT NULL,
                PaymentType TEXT NOT NULL,
                Total REAL NOT NULL,
                IsCancelled INTEGER NOT NULL DEFAULT 0,
                CancelledAt TEXT NULL,
                CancelReason TEXT NULL
            );

            CREATE TABLE IF NOT EXISTS SaleItems (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                SaleId INTEGER NOT NULL,
                ProductId INTEGER NOT NULL,
                ProductNameSnapshot TEXT NOT NULL,
                UnitPriceSnapshot REAL NOT NULL,
                Qty INTEGER NOT NULL,
                LineTotal REAL NOT NULL,
                FOREIGN KEY(SaleId) REFERENCES Sales(Id)
            );
        """;
        command.ExecuteNonQuery();
        transaction.Commit();

        if (GetProducts(includeInactive: true).Count == 0)
        {
            SeedProducts();
        }
    }

    public static List<Product> GetActiveProducts(string? search = null)
    {
        return GetProducts(search, includeInactive: false);
    }

    public static List<Product> GetProducts(string? search = null, bool includeInactive = true)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        var filter = includeInactive ? string.Empty : " AND IsActive = 1";
        command.CommandText = $"""
            SELECT Id, Name, Price, ImagePath, IsActive
            FROM Products
            WHERE 1=1 {filter}
        """;

        if (!string.IsNullOrWhiteSpace(search))
        {
            command.CommandText += " AND Name LIKE $search";
            command.Parameters.AddWithValue("$search", $"%{search.Trim()}%");
        }

        command.CommandText += " ORDER BY Name ASC";

        using var reader = command.ExecuteReader();
        var items = new List<Product>();
        while (reader.Read())
        {
            items.Add(new Product
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1),
                Price = reader.GetDecimal(2),
                ImagePath = reader.IsDBNull(3) ? null : reader.GetString(3),
                IsActive = reader.GetInt32(4) == 1
            });
        }

        return items;
    }

    public static Product UpsertProduct(Product product)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        if (product.Id == 0)
        {
            command.CommandText = """
                INSERT INTO Products (Name, Price, ImagePath, IsActive)
                VALUES ($name, $price, $imagePath, $isActive);
                SELECT last_insert_rowid();
            """;
            command.Parameters.AddWithValue("$name", product.Name);
            command.Parameters.AddWithValue("$price", product.Price);
            command.Parameters.AddWithValue("$imagePath", (object?)product.ImagePath ?? DBNull.Value);
            command.Parameters.AddWithValue("$isActive", product.IsActive ? 1 : 0);
            var id = (long)command.ExecuteScalar()!;
            product.Id = (int)id;
            return product;
        }

        command.CommandText = """
            UPDATE Products
            SET Name = $name,
                Price = $price,
                ImagePath = $imagePath,
                IsActive = $isActive
            WHERE Id = $id;
        """;
        command.Parameters.AddWithValue("$name", product.Name);
        command.Parameters.AddWithValue("$price", product.Price);
        command.Parameters.AddWithValue("$imagePath", (object?)product.ImagePath ?? DBNull.Value);
        command.Parameters.AddWithValue("$isActive", product.IsActive ? 1 : 0);
        command.Parameters.AddWithValue("$id", product.Id);
        command.ExecuteNonQuery();
        return product;
    }

    public static void SetProductActive(int productId, bool isActive)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE Products SET IsActive = $active WHERE Id = $id";
        command.Parameters.AddWithValue("$active", isActive ? 1 : 0);
        command.Parameters.AddWithValue("$id", productId);
        command.ExecuteNonQuery();
    }

    public static void DeleteProduct(int productId)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Products WHERE Id = $id";
        command.Parameters.AddWithValue("$id", productId);
        command.ExecuteNonQuery();
    }

    public static int AddSale(Sale sale, IReadOnlyCollection<SaleItem> items)
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();

        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO Sales (CreatedAt, TableNo, PaymentType, Total, IsCancelled, CancelledAt, CancelReason)
            VALUES ($createdAt, $tableNo, $paymentType, $total, $isCancelled, $cancelledAt, $cancelReason);
            SELECT last_insert_rowid();
        """;
        command.Parameters.AddWithValue("$createdAt", sale.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"));
        command.Parameters.AddWithValue("$tableNo", sale.TableNo);
        command.Parameters.AddWithValue("$paymentType", sale.PaymentType);
        command.Parameters.AddWithValue("$total", sale.Total);
        command.Parameters.AddWithValue("$isCancelled", sale.IsCancelled ? 1 : 0);
        command.Parameters.AddWithValue("$cancelledAt", sale.CancelledAt?.ToString("yyyy-MM-dd HH:mm:ss"));
        command.Parameters.AddWithValue("$cancelReason", (object?)sale.CancelReason ?? DBNull.Value);

        var saleId = (long)command.ExecuteScalar()!;
        foreach (var item in items)
        {
            using var itemCommand = connection.CreateCommand();
            itemCommand.Transaction = transaction;
            itemCommand.CommandText = """
                INSERT INTO SaleItems
                (SaleId, ProductId, ProductNameSnapshot, UnitPriceSnapshot, Qty, LineTotal)
                VALUES ($saleId, $productId, $name, $unitPrice, $qty, $lineTotal);
            """;
            itemCommand.Parameters.AddWithValue("$saleId", saleId);
            itemCommand.Parameters.AddWithValue("$productId", item.ProductId);
            itemCommand.Parameters.AddWithValue("$name", item.ProductNameSnapshot);
            itemCommand.Parameters.AddWithValue("$unitPrice", item.UnitPriceSnapshot);
            itemCommand.Parameters.AddWithValue("$qty", item.Qty);
            itemCommand.Parameters.AddWithValue("$lineTotal", item.LineTotal);
            itemCommand.ExecuteNonQuery();
        }

        transaction.Commit();
        return (int)saleId;
    }

    public static List<Sale> GetSales(DateTime from, DateTime to, bool includeCancelled = false)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        var fromIso = from.ToString("yyyy-MM-dd HH:mm:ss");
        var toIso = to.ToString("yyyy-MM-dd HH:mm:ss");
        var filter = includeCancelled ? string.Empty : " AND IsCancelled = 0";
        command.CommandText = $"""
            SELECT Id, CreatedAt, TableNo, PaymentType, Total, IsCancelled, CancelledAt, CancelReason
            FROM Sales
            WHERE CreatedAt >= $from AND CreatedAt <= $to {filter}
            ORDER BY CreatedAt DESC;
        """;
        command.Parameters.AddWithValue("$from", fromIso);
        command.Parameters.AddWithValue("$to", toIso);

        using var reader = command.ExecuteReader();
        var items = new List<Sale>();
        while (reader.Read())
        {
            items.Add(new Sale
            {
                Id = reader.GetInt32(0),
                CreatedAt = DateTime.Parse(reader.GetString(1)),
                TableNo = reader.GetInt32(2),
                PaymentType = reader.GetString(3),
                Total = reader.GetDecimal(4),
                IsCancelled = reader.GetInt32(5) == 1,
                CancelledAt = reader.IsDBNull(6) ? null : DateTime.Parse(reader.GetString(6)),
                CancelReason = reader.IsDBNull(7) ? null : reader.GetString(7)
            });
        }

        return items;
    }

    public static List<SaleItem> GetSaleItems(int saleId)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, SaleId, ProductId, ProductNameSnapshot, UnitPriceSnapshot, Qty, LineTotal
            FROM SaleItems
            WHERE SaleId = $saleId
            ORDER BY Id ASC;
        """;
        command.Parameters.AddWithValue("$saleId", saleId);

        using var reader = command.ExecuteReader();
        var items = new List<SaleItem>();
        while (reader.Read())
        {
            items.Add(new SaleItem
            {
                Id = reader.GetInt32(0),
                SaleId = reader.GetInt32(1),
                ProductId = reader.GetInt32(2),
                ProductNameSnapshot = reader.GetString(3),
                UnitPriceSnapshot = reader.GetDecimal(4),
                Qty = reader.GetInt32(5),
                LineTotal = reader.GetDecimal(6)
            });
        }

        return items;
    }

    public static SalesSummary GetSalesSummary(DateTime from, DateTime to)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT
                IFNULL(SUM(Total), 0) AS TotalRevenue,
                IFNULL(SUM(CASE WHEN PaymentType = 'Nakit' THEN Total ELSE 0 END), 0) AS CashTotal,
                IFNULL(SUM(CASE WHEN PaymentType = 'Kart' THEN Total ELSE 0 END), 0) AS CardTotal
            FROM Sales
            WHERE IsCancelled = 0 AND CreatedAt >= $from AND CreatedAt <= $to;
        """;
        command.Parameters.AddWithValue("$from", from.ToString("yyyy-MM-dd HH:mm:ss"));
        command.Parameters.AddWithValue("$to", to.ToString("yyyy-MM-dd HH:mm:ss"));

        using var reader = command.ExecuteReader();
        if (reader.Read())
        {
            return new SalesSummary
            {
                TotalRevenue = reader.GetDecimal(0),
                CashTotal = reader.GetDecimal(1),
                CardTotal = reader.GetDecimal(2)
            };
        }

        return new SalesSummary();
    }

    public static List<ProductSalesSummary> GetProductSalesSummary(DateTime from, DateTime to)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT ProductNameSnapshot,
                   IFNULL(SUM(Qty), 0) AS TotalQty,
                   IFNULL(SUM(LineTotal), 0) AS TotalAmount
            FROM SaleItems
            INNER JOIN Sales ON Sales.Id = SaleItems.SaleId
            WHERE Sales.IsCancelled = 0 AND Sales.CreatedAt >= $from AND Sales.CreatedAt <= $to
            GROUP BY ProductNameSnapshot
            ORDER BY TotalAmount DESC;
        """;
        command.Parameters.AddWithValue("$from", from.ToString("yyyy-MM-dd HH:mm:ss"));
        command.Parameters.AddWithValue("$to", to.ToString("yyyy-MM-dd HH:mm:ss"));

        using var reader = command.ExecuteReader();
        var items = new List<ProductSalesSummary>();
        while (reader.Read())
        {
            items.Add(new ProductSalesSummary
            {
                ProductName = reader.GetString(0),
                TotalQty = reader.GetInt32(1),
                TotalAmount = reader.GetDecimal(2)
            });
        }

        return items;
    }

    public static List<TableSalesSummary> GetTableSalesSummary(DateTime from, DateTime to)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT TableNo, IFNULL(SUM(Total), 0) AS TotalAmount
            FROM Sales
            WHERE IsCancelled = 0 AND CreatedAt >= $from AND CreatedAt <= $to
            GROUP BY TableNo
            ORDER BY TableNo ASC;
        """;
        command.Parameters.AddWithValue("$from", from.ToString("yyyy-MM-dd HH:mm:ss"));
        command.Parameters.AddWithValue("$to", to.ToString("yyyy-MM-dd HH:mm:ss"));

        using var reader = command.ExecuteReader();
        var items = new List<TableSalesSummary>();
        while (reader.Read())
        {
            items.Add(new TableSalesSummary
            {
                TableNo = reader.GetInt32(0),
                TotalAmount = reader.GetDecimal(1)
            });
        }

        return items;
    }

    public static List<CancelledSaleSummary> GetCancelledSales(DateTime from, DateTime to)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT CreatedAt, TableNo, Total, CancelReason
            FROM Sales
            WHERE IsCancelled = 1 AND CreatedAt >= $from AND CreatedAt <= $to
            ORDER BY CreatedAt DESC;
        """;
        command.Parameters.AddWithValue("$from", from.ToString("yyyy-MM-dd HH:mm:ss"));
        command.Parameters.AddWithValue("$to", to.ToString("yyyy-MM-dd HH:mm:ss"));

        using var reader = command.ExecuteReader();
        var items = new List<CancelledSaleSummary>();
        while (reader.Read())
        {
            items.Add(new CancelledSaleSummary
            {
                CreatedAt = DateTime.Parse(reader.GetString(0)),
                TableNo = reader.GetInt32(1),
                Total = reader.GetDecimal(2),
                CancelReason = reader.IsDBNull(3) ? null : reader.GetString(3)
            });
        }

        return items;
    }

    public static void CancelSale(int saleId, string reason)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Sales
            SET IsCancelled = 1,
                CancelledAt = $cancelledAt,
                CancelReason = $reason
            WHERE Id = $id;
        """;
        command.Parameters.AddWithValue("$cancelledAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        command.Parameters.AddWithValue("$reason", reason);
        command.Parameters.AddWithValue("$id", saleId);
        command.ExecuteNonQuery();
    }

    private static void SeedProducts()
    {
        var products = new List<Product>
        {
            new() { Name = "Latte", Price = 95, IsActive = true },
            new() { Name = "Americano", Price = 80, IsActive = true },
            new() { Name = "Cappuccino", Price = 90, IsActive = true },
            new() { Name = "Mocha", Price = 100, IsActive = true },
            new() { Name = "Soğuk Kahve", Price = 110, IsActive = true },
            new() { Name = "Cheesecake", Price = 120, IsActive = true },
            new() { Name = "Brownie", Price = 95, IsActive = true },
            new() { Name = "Sandviç", Price = 105, IsActive = true },
            new() { Name = "Limonata", Price = 70, IsActive = true },
            new() { Name = "Çay", Price = 45, IsActive = true },
            new() { Name = "Bitki Çayı", Price = 60, IsActive = true },
            new() { Name = "Su", Price = 25, IsActive = true }
        };

        foreach (var product in products)
        {
            UpsertProduct(product);
        }
    }
}
