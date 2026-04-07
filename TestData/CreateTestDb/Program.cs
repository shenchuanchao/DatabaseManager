using Microsoft.Data.Sqlite;

var dbPath = @"E:\工作文件_沈川超\test\DatabaseManager\TestData\test.db";
var connectionString = $"Data Source={dbPath}";

using var connection = new SqliteConnection(connectionString);
connection.Open();

Console.WriteLine("=== SQLite Test Database Verification ===\n");

// 获取所有表
Console.WriteLine("Tables:");
using (var cmd = connection.CreateCommand())
{
    cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%'";
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
    {
        Console.WriteLine($"  - {reader.GetString(0)}");
    }
}

// users 表结构
Console.WriteLine("\nusers table schema:");
using (var cmd = connection.CreateCommand())
{
    cmd.CommandText = "PRAGMA table_info(users)";
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
    {
        Console.WriteLine($"  {reader.GetInt32(0)}. {reader.GetString(1)} ({reader.GetString(2)}) {(reader.GetInt32(3) == 0 ? "NOT NULL" : "NULL")} {(reader.GetInt32(5) == 1 ? "PK" : "")}");
    }
}

// users 表数据
Console.WriteLine("\nusers table data:");
using (var cmd = connection.CreateCommand())
{
    cmd.CommandText = "SELECT * FROM users";
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
    {
        Console.WriteLine($"  {reader.GetInt32(0)} | {reader.GetString(1)} | {reader.GetString(2)} | {reader.GetDateTime(3)} | {reader.GetInt32(4)}");
    }
}

// products 表数据
Console.WriteLine("\nproducts table data:");
using (var cmd = connection.CreateCommand())
{
    cmd.CommandText = "SELECT * FROM products";
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
    {
        Console.WriteLine($"  {reader.GetInt32(0)} | {reader.GetString(1)} | {reader.GetDouble(2)} | {reader.GetInt32(3)} | {reader.GetString(4)}");
    }
}

// orders 表数据
Console.WriteLine("\norders table data:");
using (var cmd = connection.CreateCommand())
{
    cmd.CommandText = "SELECT * FROM orders";
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
    {
        Console.WriteLine($"  {reader.GetInt32(0)} | {reader.GetInt32(1)} | {reader.GetDouble(2)} | {reader.GetDateTime(3)} | {reader.GetString(4)}");
    }
}

Console.WriteLine("\n=== Verification Complete ===");