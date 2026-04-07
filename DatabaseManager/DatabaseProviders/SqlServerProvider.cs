using System.Data;
using DatabaseManager.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace DatabaseManager.DatabaseProviders
{
    /// <summary>
    /// SQL Server 数据库提供程序
    /// </summary>
    public class SqlServerProvider : IDatabaseProvider
    {
        private readonly ILogger<SqlServerProvider>? _logger;

        public DatabaseType DatabaseType => DatabaseType.SqlServer;

        public SqlServerProvider(ILogger<SqlServerProvider>? logger = null)
        {
            _logger = logger;
        }

        public async Task<bool> TestConnectionAsync(string connectionString, CancellationToken cancellationToken = default)
        {
            try
            {
                await using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync(cancellationToken);
                return true;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "SQL Server 连接测试失败");
                return false;
            }
        }

        public async Task<List<string>> GetDatabasesAsync(string connectionString, CancellationToken cancellationToken = default)
        {
            var databases = new List<string>();
            const string sql = @"
                SELECT name 
                FROM sys.databases 
                WHERE state = 0 AND name NOT IN ('master', 'tempdb', 'model', 'msdb')
                ORDER BY name";

            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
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
                    t.TABLE_SCHEMA,
                    t.TABLE_NAME,
                    ep.value AS DESCRIPTION,
                    p.rows AS ROW_COUNT
                FROM INFORMATION_SCHEMA.TABLES t
                LEFT JOIN sys.tables st ON st.name = t.TABLE_NAME
                LEFT JOIN sys.extended_properties ep ON ep.major_id = st.object_id AND ep.minor_id = 0 AND ep.name = 'MS_Description'
                LEFT JOIN sys.partitions p ON p.object_id = st.object_id AND p.index_id IN (0, 1)
                WHERE t.TABLE_TYPE = 'BASE TABLE'
                {(string.IsNullOrEmpty(database) ? "" : $"AND t.TABLE_CATALOG = '{database}'")}
                ORDER BY t.TABLE_SCHEMA, t.TABLE_NAME";

            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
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
            var parts = tableName.Split('.');
            var schema = parts.Length > 1 ? parts[0] : "dbo";
            var name = parts.Length > 1 ? parts[1] : parts[0];

            var columns = await GetColumnsAsync(connectionString, tableName, database, cancellationToken);
            
            if (columns.Count == 0)
                return null;

            return new DbTable
            {
                Schema = schema,
                Name = name,
                Columns = columns
            };
        }

        public async Task<List<DbColumn>> GetColumnsAsync(string connectionString, string tableName, string? database = null, CancellationToken cancellationToken = default)
        {
            var columns = new List<DbColumn>();
            var parts = tableName.Split('.');
            var schema = parts.Length > 1 ? parts[0] : "dbo";
            var name = parts.Length > 1 ? parts[1] : parts[0];

            const string sql = @"
                SELECT 
                    c.COLUMN_NAME,
                    c.DATA_TYPE,
                    c.CHARACTER_MAXIMUM_LENGTH,
                    c.NUMERIC_PRECISION,
                    c.NUMERIC_SCALE,
                    c.IS_NULLABLE,
                    c.COLUMN_DEFAULT,
                    c.ORDINAL_POSITION,
                    COLUMNPROPERTY(OBJECT_ID(c.TABLE_SCHEMA + '.' + c.TABLE_NAME), c.COLUMN_NAME, 'IsIdentity') AS IS_IDENTITY,
                    CASE WHEN pk.COLUMN_NAME IS NOT NULL THEN 1 ELSE 0 END AS IS_PRIMARY_KEY,
                    ep.value AS DESCRIPTION
                FROM INFORMATION_SCHEMA.COLUMNS c
                LEFT JOIN (
                    SELECT ku.TABLE_SCHEMA, ku.TABLE_NAME, ku.COLUMN_NAME
                    FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS tc
                    JOIN INFORMATION_SCHEMA.KEY_COLUMN_USAGE ku ON tc.CONSTRAINT_NAME = ku.CONSTRAINT_NAME
                    WHERE tc.CONSTRAINT_TYPE = 'PRIMARY KEY'
                ) pk ON c.TABLE_SCHEMA = pk.TABLE_SCHEMA AND c.TABLE_NAME = pk.TABLE_NAME AND c.COLUMN_NAME = pk.COLUMN_NAME
                LEFT JOIN sys.extended_properties ep ON ep.major_id = OBJECT_ID(c.TABLE_SCHEMA + '.' + c.TABLE_NAME) 
                    AND ep.minor_id = c.ORDINAL_POSITION AND ep.name = 'MS_Description'
                WHERE c.TABLE_SCHEMA = @schema AND c.TABLE_NAME = @tableName
                ORDER BY c.ORDINAL_POSITION";

            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@schema", schema);
            command.Parameters.AddWithValue("@tableName", name);
            
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            
            while (await reader.ReadAsync(cancellationToken))
            {
                var length = reader.IsDBNull(2) ? null : reader.GetInt32(2).ToString();
                if (reader.IsDBNull(2) && !reader.IsDBNull(3))
                {
                    length = $"{reader.GetByte(3)},{reader.GetInt32(4)}";
                }

                columns.Add(new DbColumn
                {
                    Name = reader.GetString(0),
                    DataType = reader.GetString(1),
                    Length = length,
                    IsNullable = reader.GetString(5) == "YES",
                    DefaultValue = reader.IsDBNull(6) ? null : reader.GetString(6),
                    OrdinalPosition = reader.GetInt32(7),
                    IsIdentity = !reader.IsDBNull(8) && reader.GetInt32(8) == 1,
                    IsPrimaryKey = !reader.IsDBNull(9) && reader.GetInt32(9) == 1,
                    Description = reader.IsDBNull(10) ? "" : reader.GetString(10)
                });
            }

            return columns;
        }

        public async Task<DataTable> ExecuteQueryAsync(string connectionString, string sql, CancellationToken cancellationToken = default)
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            
            var dataTable = new DataTable();
            await using var command = new SqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            dataTable.Load(reader);
            
            return dataTable;
        }

        public async Task<int> ExecuteNonQueryAsync(string connectionString, string sql, CancellationToken cancellationToken = default)
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            return await command.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<DataTable> GetTableDataAsync(string connectionString, string tableName, string? database = null, int maxRows = 1000, CancellationToken cancellationToken = default)
        {
            var sql = $"SELECT TOP {maxRows} * FROM {tableName}";
            return await ExecuteQueryAsync(connectionString, sql, cancellationToken);
        }

        public Task<int> UpdateTableDataAsync(string connectionString, string tableName, DataTable data, CancellationToken cancellationToken = default)
        {
            // 简化实现，实际应该使用 SqlDataAdapter 或生成 UPDATE/INSERT/DELETE 语句
            throw new NotImplementedException("SQL Server 数据更新功能待实现");
        }

        public string GenerateCreateTableSql(DbTable table)
        {
            // 简化实现
            return $"-- 生成 {table.FullName} 的创建脚本";
        }

        public async Task<long> GetTableRowCountAsync(string connectionString, string tableName, string? database = null, CancellationToken cancellationToken = default)
        {
            var sql = $"SELECT COUNT(*) FROM {tableName}";
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            var result = await command.ExecuteScalarAsync(cancellationToken);
            return Convert.ToInt64(result);
        }
    }
}