using System.Data;
using DatabaseManager.DatabaseProviders;
using DatabaseManager.Models;

namespace DatabaseManager.Services
{
    /// <summary>
    /// 数据访问辅助类
    /// </summary>
    public class DataHelper
    {
        private readonly DatabaseProviderFactory _providerFactory;

        public DataHelper(DatabaseProviderFactory providerFactory)
        {
            _providerFactory = providerFactory;
        }

        /// <summary>
        /// 测试连接
        /// </summary>
        public async Task<bool> TestConnectionAsync(DataSourceConfig config, CancellationToken cancellationToken = default)
        {
            var provider = _providerFactory.CreateProvider(config.Type);
            return await provider.TestConnectionAsync(config.GetConnectionString(), cancellationToken);
        }

        /// <summary>
        /// 获取数据库列表
        /// </summary>
        public async Task<List<string>> GetDatabasesAsync(DataSourceConfig config, CancellationToken cancellationToken = default)
        {
            var provider = _providerFactory.CreateProvider(config.Type);
            return await provider.GetDatabasesAsync(config.GetConnectionString(), cancellationToken);
        }

        /// <summary>
        /// 获取表列表
        /// </summary>
        public async Task<List<DbTable>> GetTablesAsync(DataSourceConfig config, string? database = null, CancellationToken cancellationToken = default)
        {
            var provider = _providerFactory.CreateProvider(config.Type);
            return await provider.GetTablesAsync(config.GetConnectionString(), database, cancellationToken);
        }

        /// <summary>
        /// 获取表结构
        /// </summary>
        public async Task<DbTable?> GetTableSchemaAsync(DataSourceConfig config, string tableName, string? database = null, CancellationToken cancellationToken = default)
        {
            var provider = _providerFactory.CreateProvider(config.Type);
            return await provider.GetTableSchemaAsync(config.GetConnectionString(), tableName, database, cancellationToken);
        }

        /// <summary>
        /// 获取列信息
        /// </summary>
        public async Task<List<DbColumn>> GetColumnsAsync(DataSourceConfig config, string tableName, string? database = null, CancellationToken cancellationToken = default)
        {
            var provider = _providerFactory.CreateProvider(config.Type);
            return await provider.GetColumnsAsync(config.GetConnectionString(), tableName, database, cancellationToken);
        }

        /// <summary>
        /// 执行查询
        /// </summary>
        public async Task<DataTable> ExecuteQueryAsync(DataSourceConfig config, string sql, CancellationToken cancellationToken = default)
        {
            var provider = _providerFactory.CreateProvider(config.Type);
            return await provider.ExecuteQueryAsync(config.GetConnectionString(), sql, cancellationToken);
        }

        /// <summary>
        /// 执行非查询
        /// </summary>
        public async Task<int> ExecuteNonQueryAsync(DataSourceConfig config, string sql, CancellationToken cancellationToken = default)
        {
            var provider = _providerFactory.CreateProvider(config.Type);
            return await provider.ExecuteNonQueryAsync(config.GetConnectionString(), sql, cancellationToken);
        }

        /// <summary>
        /// 获取表数据
        /// </summary>
        public async Task<DataTable> GetTableDataAsync(DataSourceConfig config, string tableName, string? database = null, int maxRows = 1000, CancellationToken cancellationToken = default)
        {
            var provider = _providerFactory.CreateProvider(config.Type);
            return await provider.GetTableDataAsync(config.GetConnectionString(), tableName, database, maxRows, cancellationToken);
        }

        /// <summary>
        /// 获取表行数
        /// </summary>
        public async Task<long> GetTableRowCountAsync(DataSourceConfig config, string tableName, string? database = null, CancellationToken cancellationToken = default)
        {
            var provider = _providerFactory.CreateProvider(config.Type);
            return await provider.GetTableRowCountAsync(config.GetConnectionString(), tableName, database, cancellationToken);
        }
    }
}