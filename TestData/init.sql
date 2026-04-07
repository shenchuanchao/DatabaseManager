-- 创建测试表
CREATE TABLE IF NOT EXISTS users (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    username TEXT NOT NULL UNIQUE,
    email TEXT,
    created_at DATETIME DEFAULT CURRENT_TIMESTAMP,
    is_active INTEGER DEFAULT 1
);

CREATE TABLE IF NOT EXISTS products (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    name TEXT NOT NULL,
    price REAL,
    stock INTEGER DEFAULT 0,
    description TEXT
);

CREATE TABLE IF NOT EXISTS orders (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    user_id INTEGER,
    total_amount REAL,
    order_date DATETIME DEFAULT CURRENT_TIMESTAMP,
    status TEXT DEFAULT 'pending',
    FOREIGN KEY (user_id) REFERENCES users(id)
);

-- 插入测试数据
INSERT INTO users (username, email) VALUES 
    ('admin', 'admin@test.com'),
    ('user1', 'user1@test.com'),
    ('user2', 'user2@test.com');

INSERT INTO products (name, price, stock, description) VALUES 
    ('Product A', 99.99, 100, 'This is product A'),
    ('Product B', 149.50, 50, 'This is product B'),
    ('Product C', 29.99, 200, 'This is product C');

INSERT INTO orders (user_id, total_amount, status) VALUES 
    (1, 249.49, 'completed'),
    (2, 99.99, 'pending'),
    (1, 29.99, 'pending');