using System.Data;
using DatabaseManager.Models;

namespace DatabaseManager.DatabaseProviders
{
    /// <summary>
    /// 数据库提供程序接口
    /// </summary>
    public interface IDatabaseProvider
    {
        /// <summary>
        /// 数据库类型
        /// </summary>
        DatabaseType DatabaseType { get; }

        /// <summary>
        /// 测试连接
        /// </summary>
        Task<bool> TestConnectionAsync(string connectionString, CancellationToken cancellationToken = default);

        /// <summary>
        /// 获取数据库列表
        /// </summary>
        Task<List<string>> GetDatabasesAsync(string connectionString, CancellationToken cancellationToken = default);

        /// <summary>
        /// 获取表列表
        /// </summary>
        Task<List<DbTable>> GetTablesAsync(string connectionString, string? database = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// 获取表结构
        /// </summary>
        Task<DbTable?> GetTableSchemaAsync(string connectionString, string tableName, string? database = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// 获取列信息
        /// </summary>
        Task<List<DbColumn>> GetColumnsAsync(string connectionString, string tableName, string? database = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// 执行查询
        /// </summary>
        Task<DataTable> ExecuteQueryAsync(string connectionString, string sql, CancellationToken cancellationToken = default);

        /// <summary>
        /// 执行非查询
        /// </summary>
        Task<int> ExecuteNonQueryAsync(string connectionString, string sql, CancellationToken cancellationToken = default);

        /// <summary>
        /// 获取表数据
        /// </summary>
        Task<DataTable> GetTableDataAsync(string connectionString, string tableName, string? database = null, int maxRows = 1000, CancellationToken cancellationToken = default);

        /// <summary>
        /// 更新表数据
        /// </summary>
        Task<int> UpdateTableDataAsync(string connectionString, string tableName, DataTable data, CancellationToken cancellationToken = default);

        /// <summary>
        /// 获取创建表SQL
        /// </summary>
        string GenerateCreateTableSql(DbTable table);

        /// <summary>
        /// 获取表行数
        /// </summary>
        Task<long> GetTableRowCountAsync(string connectionString, string tableName, string? database = null, CancellationToken cancellationToken = default);
    }
}