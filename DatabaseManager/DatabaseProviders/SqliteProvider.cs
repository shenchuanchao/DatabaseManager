using System.Data;
using DatabaseManager.Models;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace DatabaseManager.DatabaseProviders
{
    /// <summary>
    /// SQLite 数据库提供程序
    /// </summary>
    public class SqliteProvider : IDatabaseProvider
    {
        private readonly ILogger<SqliteProvider>? _logger;

        public DatabaseType DatabaseType => DatabaseType.Sqlite;

        public SqliteProvider(ILogger<SqliteProvider>? logger = null)
        {
            _logger = logger;
        }

        public async Task<bool> TestConnectionAsync(string connectionString, CancellationToken cancellationToken = default)
        {
            try
            {
                await using var connection = new SqliteConnection(connectionString);
                await connection.OpenAsync(cancellationToken);
                return true;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "SQLite 连接测试失败");
                return false;
            }
        }

        public Task<List<string>> GetDatabasesAsync(string connectionString, CancellationToken cancellationToken = default)
        {
            // SQLite 是单文件数据库，返回默认数据库名
            return Task.FromResult(new List<string> { "main" });
        }

        public async Task<List<DbTable>> GetTablesAsync(string connectionString, string? database = null, CancellationToken cancellationToken = default)
        {
            var tables = new List<DbTable>();
            const string sql = @"
                SELECT name, sql 
                FROM sqlite_master 
                WHERE type = 'table' AND name NOT LIKE 'sqlite_%'
                ORDER BY name";

            await using var connection = new SqliteConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new SqliteCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            
            while (await reader.ReadAsync(cancellationToken))
            {
                tables.Add(new DbTable
                {
                    Name = reader.GetString(0),
                    Description = reader.IsDBNull(1) ? "" : reader.GetString(1)
                });
            }

            return tables;
        }

        public async Task<DbTable?> GetTableSchemaAsync(string connectionString, string tableName, string? database = null, CancellationToken cancellationToken = default)
        {
            var columns = await GetColumnsAsync(connectionString, tableName, database, cancellationToken);
            
            if (columns.Count == 0)
                return null;

            return new DbTable
            {
                Name = tableName,
                Columns = columns
            };
        }

        public async Task<List<DbColumn>> GetColumnsAsync(string connectionString, string tableName, string? database = null, CancellationToken cancellationToken = default)
        {
            var columns = new List<DbColumn>();
            var sql = $"PRAGMA table_info({tableName})";

            await using var connection = new SqliteConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new SqliteCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            
            while (await reader.ReadAsync(cancellationToken))
            {
                columns.Add(new DbColumn
                {
                    OrdinalPosition = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    DataType = reader.GetString(2),
                    IsNullable = reader.GetInt32(3) == 0,
                    DefaultValue = reader.IsDBNull(4) ? null : reader.GetString(4),
                    IsPrimaryKey = reader.GetInt32(5) == 1
                });
            }

            return columns;
        }

        public async Task<DataTable> ExecuteQueryAsync(string connectionString, string sql, CancellationToken cancellationToken = default)
        {
            await using var connection = new SqliteConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            
            var dataTable = new DataTable();
            await using var command = new SqliteCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            dataTable.Load(reader);
            
            return dataTable;
        }

        public async Task<int> ExecuteNonQueryAsync(string connectionString, string sql, CancellationToken cancellationToken = default)
        {
            await using var connection = new SqliteConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new SqliteCommand(sql, connection);
            return await command.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<DataTable> GetTableDataAsync(string connectionString, string tableName, string? database = null, int maxRows = 1000, CancellationToken cancellationToken = default)
        {
            var sql = $"SELECT * FROM {tableName} LIMIT {maxRows}";
            return await ExecuteQueryAsync(connectionString, sql, cancellationToken);
        }

        public Task<int> UpdateTableDataAsync(string connectionString, string tableName, DataTable data, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException("SQLite 数据更新功能待实现");
        }

        public string GenerateCreateTableSql(DbTable table)
        {
            return $"-- 生成 {table.Name} 的创建脚本";
        }

        public async Task<long> GetTableRowCountAsync(string connectionString, string tableName, string? database = null, CancellationToken cancellationToken = default)
        {
            var sql = $"SELECT COUNT(*) FROM {tableName}";
            await using var connection = new SqliteConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new SqliteCommand(sql, connection);
            var result = await command.ExecuteScalarAsync(cancellationToken);
            return Convert.ToInt64(result);
        }
    }
}