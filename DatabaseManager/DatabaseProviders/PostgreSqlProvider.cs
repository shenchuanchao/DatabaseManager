using System.Data;
using DatabaseManager.Models;
using Npgsql;
using Microsoft.Extensions.Logging;

namespace DatabaseManager.DatabaseProviders
{
    /// <summary>
    /// PostgreSQL 数据库提供程序
    /// </summary>
    public class PostgreSqlProvider : IDatabaseProvider
    {
        private readonly ILogger<PostgreSqlProvider>? _logger;

        public DatabaseType DatabaseType => DatabaseType.PostgreSql;

        public PostgreSqlProvider(ILogger<PostgreSqlProvider>? logger = null)
        {
            _logger = logger;
        }

        public async Task<bool> TestConnectionAsync(string connectionString, CancellationToken cancellationToken = default)
        {
            try
            {
                await using var connection = new NpgsqlConnection(connectionString);
                await connection.OpenAsync(cancellationToken);
                return true;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "PostgreSQL 连接测试失败");
                return false;
            }
        }

        public async Task<List<string>> GetDatabasesAsync(string connectionString, CancellationToken cancellationToken = default)
        {
            var databases = new List<string>();
            const string sql = @"
                SELECT datname 
                FROM pg_database 
                WHERE datistemplate = false AND datname NOT IN ('postgres')
                ORDER BY datname";

            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(sql, connection);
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
            const string sql = @"
                SELECT 
                    schemaname,
                    tablename,
                    obj_description((schemaname || '.' || tablename)::regclass) AS description
                FROM pg_tables
                WHERE schemaname NOT IN ('pg_catalog', 'information_schema')
                ORDER BY schemaname, tablename";

            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            
            while (await reader.ReadAsync(cancellationToken))
            {
                tables.Add(new DbTable
                {
                    Schema = reader.GetString(0),
                    Name = reader.GetString(1),
                    Description = reader.IsDBNull(2) ? "" : reader.GetString(2)
                });
            }

            return tables;
        }

        public async Task<DbTable?> GetTableSchemaAsync(string connectionString, string tableName, string? database = null, CancellationToken cancellationToken = default)
        {
            var columns = await GetColumnsAsync(connectionString, tableName, database, cancellationToken);
            
            if (columns.Count == 0)
                return null;

            var parts = tableName.Split('.');
            return new DbTable
            {
                Schema = parts.Length > 1 ? parts[0] : "public",
                Name = parts.Length > 1 ? parts[1] : parts[0],
                Columns = columns
            };
        }

        public async Task<List<DbColumn>> GetColumnsAsync(string connectionString, string tableName, string? database = null, CancellationToken cancellationToken = default)
        {
            var columns = new List<DbColumn>();
            var parts = tableName.Split('.');
            var schema = parts.Length > 1 ? parts[0] : "public";
            var name = parts.Length > 1 ? parts[1] : parts[0];

            const string sql = @"
                SELECT 
                    a.attname AS column_name,
                    pg_catalog.format_type(a.atttypid, a.atttypmod) AS data_type,
                    CASE WHEN a.attnotnull THEN 'NO' ELSE 'YES' END AS is_nullable,
                    pg_get_expr(d.adbin, d.adrelid) AS column_default,
                    a.attnum AS ordinal_position,
                    CASE WHEN a.attidentity != '' THEN true ELSE false END AS is_identity,
                    CASE WHEN EXISTS (
                        SELECT 1 FROM pg_constraint c 
                        WHERE c.contype = 'p' 
                        AND c.conrelid = a.attrelid 
                        AND a.attnum = ANY(c.conkey)
                    ) THEN true ELSE false END AS is_primary_key,
                    col_description(a.attrelid, a.attnum) AS description
                FROM pg_attribute a
                LEFT JOIN pg_attrdef d ON a.attrelid = d.adrelid AND a.attnum = d.adnum
                WHERE a.attrelid = (@schema || '.' || @tableName)::regclass
                AND a.attnum > 0
                AND NOT a.attisdropped
                ORDER BY a.attnum";

            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("@schema", schema);
            command.Parameters.AddWithValue("@tableName", name);
            
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            
            while (await reader.ReadAsync(cancellationToken))
            {
                columns.Add(new DbColumn
                {
                    Name = reader.GetString(0),
                    DataType = reader.GetString(1),
                    IsNullable = reader.GetString(2) == "YES",
                    DefaultValue = reader.IsDBNull(3) ? null : reader.GetString(3),
                    OrdinalPosition = reader.GetInt32(4),
                    IsIdentity = reader.GetBoolean(5),
                    IsPrimaryKey = reader.GetBoolean(6),
                    Description = reader.IsDBNull(7) ? "" : reader.GetString(7)
                });
            }

            return columns;
        }

        public async Task<DataTable> ExecuteQueryAsync(string connectionString, string sql, CancellationToken cancellationToken = default)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            
            var dataTable = new DataTable();
            await using var command = new NpgsqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            dataTable.Load(reader);
            
            return dataTable;
        }

        public async Task<int> ExecuteNonQueryAsync(string connectionString, string sql, CancellationToken cancellationToken = default)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(sql, connection);
            return await command.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<DataTable> GetTableDataAsync(string connectionString, string tableName, string? database = null, int maxRows = 1000, CancellationToken cancellationToken = default)
        {
            var sql = $"SELECT * FROM {tableName} LIMIT {maxRows}";
            return await ExecuteQueryAsync(connectionString, sql, cancellationToken);
        }

        public Task<int> UpdateTableDataAsync(string connectionString, string tableName, DataTable data, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException("PostgreSQL 数据更新功能待实现");
        }

        public string GenerateCreateTableSql(DbTable table)
        {
            return $"-- 生成 {table.FullName} 的创建脚本";
        }

        public async Task<long> GetTableRowCountAsync(string connectionString, string tableName, string? database = null, CancellationToken cancellationToken = default)
        {
            var sql = $"SELECT COUNT(*) FROM {tableName}";
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(sql, connection);
            var result = await command.ExecuteScalarAsync(cancellationToken);
            return Convert.ToInt64(result);
        }
    }
}