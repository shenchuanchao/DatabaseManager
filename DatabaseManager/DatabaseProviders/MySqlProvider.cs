using System.Data;
using DatabaseManager.Models;
using MySqlConnector;
using Microsoft.Extensions.Logging;

namespace DatabaseManager.DatabaseProviders
{
    /// <summary>
    /// MySQL 数据库提供程序
    /// </summary>
    public class MySqlProvider : IDatabaseProvider
    {
        private readonly ILogger<MySqlProvider>? _logger;

        public DatabaseType DatabaseType => DatabaseType.MySql;

        public MySqlProvider(ILogger<MySqlProvider>? logger = null)
        {
            _logger = logger;
        }

        public async Task<bool> TestConnectionAsync(string connectionString, CancellationToken cancellationToken = default)
        {
            try
            {
                await using var connection = new MySqlConnection(connectionString);
                await connection.OpenAsync(cancellationToken);
                return true;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "MySQL 连接测试失败");
                return false;
            }
        }

        public async Task<List<string>> GetDatabasesAsync(string connectionString, CancellationToken cancellationToken = default)
        {
            var databases = new List<string>();
            const string sql = @"
                SELECT SCHEMA_NAME 
                FROM INFORMATION_SCHEMA.SCHEMATA 
                WHERE SCHEMA_NAME NOT IN ('information_schema', 'mysql', 'performance_schema', 'sys')
                ORDER BY SCHEMA_NAME";

            await using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new MySqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            
            while (await reader.ReadAsync(cancellationToken))
            {
                databases.Add(reader.GetString(0));
            }

            return databases;
        }

        public async Task<List<DbTable>> GetTablesAsync(string connectionString, string? database = null, CancellationToken cancellationToken = default)
        {
            var tables = new List<DbTable>();
            var sql = $@"
                SELECT 
                    TABLE_SCHEMA,
                    TABLE_NAME,
                    TABLE_COMMENT,
                    TABLE_ROWS
                FROM INFORMATION_SCHEMA.TABLES
                WHERE TABLE_TYPE = 'BASE TABLE'
                {(string.IsNullOrEmpty(database) ? "" : $"AND TABLE_SCHEMA = '{database}'")}
                ORDER BY TABLE_SCHEMA, TABLE_NAME";

            await using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new MySqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            
            while (await reader.ReadAsync(cancellationToken))
            {
                tables.Add(new DbTable
                {
                    Schema = reader.GetString(0),
                    Name = reader.GetString(1),
                    Description = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    RowCount = reader.IsDBNull(3) ? 0 : reader.GetInt64(3)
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
            var parts = tableName.Split('.');
            var schema = parts.Length > 1 ? parts[0] : database ?? "";
            var name = parts.Length > 1 ? parts[1] : parts[0];

            const string sql = @"
                SELECT 
                    COLUMN_NAME,
                    DATA_TYPE,
                    CHARACTER_MAXIMUM_LENGTH,
                    NUMERIC_PRECISION,
                    NUMERIC_SCALE,
                    IS_NULLABLE,
                    COLUMN_DEFAULT,
                    ORDINAL_POSITION,
                    EXTRA,
                    COLUMN_COMMENT,
                    COLUMN_KEY
                FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_SCHEMA = @schema AND TABLE_NAME = @tableName
                ORDER BY ORDINAL_POSITION";

            await using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@schema", schema);
            command.Parameters.AddWithValue("@tableName", name);
            
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            
            while (await reader.ReadAsync(cancellationToken))
            {
                var length = reader.IsDBNull(2) ? null : reader.GetInt64(2).ToString();
                if (reader.IsDBNull(2) && !reader.IsDBNull(3))
                {
                    length = $"{reader.GetUInt64(3)},{reader.GetInt64(4)}";
                }

                var extra = reader.IsDBNull(8) ? "" : reader.GetString(8);
                var columnKey = reader.IsDBNull(10) ? "" : reader.GetString(10);

                columns.Add(new DbColumn
                {
                    Name = reader.GetString(0),
                    DataType = reader.GetString(1),
                    Length = length,
                    IsNullable = reader.GetString(5) == "YES",
                    DefaultValue = reader.IsDBNull(6) ? null : reader.GetString(6),
                    OrdinalPosition = reader.GetInt32(7),
                    IsIdentity = extra.Contains("auto_increment"),
                    IsPrimaryKey = columnKey == "PRI",
                    Description = reader.IsDBNull(9) ? "" : reader.GetString(9)
                });
            }

            return columns;
        }

        public async Task<DataTable> ExecuteQueryAsync(string connectionString, string sql, CancellationToken cancellationToken = default)
        {
            await using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            
            var dataTable = new DataTable();
            await using var command = new MySqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            dataTable.Load(reader);
            
            return dataTable;
        }

        public async Task<int> ExecuteNonQueryAsync(string connectionString, string sql, CancellationToken cancellationToken = default)
        {
            await using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new MySqlCommand(sql, connection);
            return await command.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<DataTable> GetTableDataAsync(string connectionString, string tableName, string? database = null, int maxRows = 1000, CancellationToken cancellationToken = default)
        {
            var sql = $"SELECT * FROM {tableName} LIMIT {maxRows}";
            return await ExecuteQueryAsync(connectionString, sql, cancellationToken);
        }

        public Task<int> UpdateTableDataAsync(string connectionString, string tableName, DataTable data, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException("MySQL 数据更新功能待实现");
        }

        public string GenerateCreateTableSql(DbTable table)
        {
            return $"-- 生成 {table.Name} 的创建脚本";
        }

        public async Task<long> GetTableRowCountAsync(string connectionString, string tableName, string? database = null, CancellationToken cancellationToken = default)
        {
            var sql = $"SELECT COUNT(*) FROM {tableName}";
            await using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new MySqlCommand(sql, connection);
            var result = await command.ExecuteScalarAsync(cancellationToken);
            return Convert.ToInt64(result);
        }
    }
}