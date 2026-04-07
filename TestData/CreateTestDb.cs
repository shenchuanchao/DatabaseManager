using Microsoft.Data.Sqlite;

// 创建测试 SQLite 数据库
var dbPath = @"E:\工作文件_沈川超\test\DatabaseManager\TestData\test.db";

// 删除旧数据库（如果存在）
if (File.Exists(dbPath))
{
    File.Delete(dbPath);
}

var connectionString = $"Data Source={dbPath}";

using var connection = new SqliteConnection(connectionString);
connection.Open();

// 创建 users 表
using (var cmd = connection.CreateCommand())
{
    cmd.CommandText = @"
        CREATE TABLE IF NOT EXISTS users (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            username TEXT NOT NULL UNIQUE,
            email TEXT,
            created_at DATETIME DEFAULT CURRENT_TIMESTAMP,
            is_active INTEGER DEFAULT 1
        )";
    cmd.ExecuteNonQuery();
}

// 创建 products 表
using (var cmd = connection.CreateCommand())
{
    cmd.CommandText = @"
        CREATE TABLE IF NOT EXISTS products (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            name TEXT NOT NULL,
            price REAL,
            stock INTEGER DEFAULT 0,
            description TEXT
        )";
    cmd.ExecuteNonQuery();
}

// 创建 orders 表
using (var cmd = connection.CreateCommand())
{
    cmd.CommandText = @"
        CREATE TABLE IF NOT EXISTS orders (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            user_id INTEGER,
            total_amount REAL,
            order_date DATETIME DEFAULT CURRENT_TIMESTAMP,
            status TEXT DEFAULT 'pending',
            FOREIGN KEY (user_id) REFERENCES users(id)
        )";
    cmd.ExecuteNonQuery();
}

// 插入测试数据 - users
using (var cmd = connection.CreateCommand())
{
    cmd.CommandText = @"
        INSERT INTO users (username, email) VALUES 
            ('admin', 'admin@test.com'),
            ('user1', 'user1@test.com'),
            ('user2', 'user2@test.com')";
    cmd.ExecuteNonQuery();
}

// 插入测试数据 - products
using (var cmd = connection.CreateCommand())
{
    cmd.CommandText = @"
        INSERT INTO products (name, price, stock, description) VALUES 
            ('Product A', 99.99, 100, 'This is product A'),
            ('Product B', 149.50, 50, 'This is product B'),
            ('Product C', 29.99, 200, 'This is product C')";
    cmd.ExecuteNonQuery();
}

// 插入测试数据 - orders
using (var cmd = connection.CreateCommand())
{
    cmd.CommandText = @"
        INSERT INTO orders (user_id, total_amount, status) VALUES 
            (1, 249.49, 'completed'),
            (2, 99.99, 'pending'),
            (1, 29.99, 'pending')";
    cmd.ExecuteNonQuery();
}

Console.WriteLine($"SQLite test database created at: {dbPath}");
Console.WriteLine("Tables: users, products, orders");