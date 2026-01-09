using Microsoft.Data.Sqlite;

namespace CafePosApp.Data;

public static class SqliteDatabase
{
    private const string DatabaseFileName = "cafepos.db";

    public static string GetDatabasePath()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CafePos");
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
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS Products (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Price REAL NOT NULL,
                ImagePath TEXT NULL
            );
        """;
        command.ExecuteNonQuery();
    }
}
