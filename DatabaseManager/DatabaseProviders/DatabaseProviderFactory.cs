using DatabaseManager.DatabaseProviders;
using DatabaseManager.Models;
using Microsoft.Extensions.Logging;

namespace DatabaseManager.DatabaseProviders
{
    /// <summary>
    /// 数据库提供程序工厂
    /// </summary>
    public class DatabaseProviderFactory
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly Dictionary<DatabaseType, Func<IDatabaseProvider>> _providers;

        public DatabaseProviderFactory(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
            _providers = new Dictionary<DatabaseType, Func<IDatabaseProvider>>
            {
                [DatabaseType.SqlServer] = () => new SqlServerProvider(
                    (ILogger<SqlServerProvider>?)serviceProvider.GetService(typeof(ILogger<SqlServerProvider>))),
                [DatabaseType.MySql] = () => new MySqlProvider(
                    (ILogger<MySqlProvider>?)serviceProvider.GetService(typeof(ILogger<MySqlProvider>))),
                [DatabaseType.PostgreSql] = () => new PostgreSqlProvider(
                    (ILogger<PostgreSqlProvider>?)serviceProvider.GetService(typeof(ILogger<PostgreSqlProvider>))),
                [DatabaseType.Sqlite] = () => new SqliteProvider(
                    (ILogger<SqliteProvider>?)serviceProvider.GetService(typeof(ILogger<SqliteProvider>)))
            };
        }

        /// <summary>
        /// 创建数据库提供程序
        /// </summary>
        public IDatabaseProvider CreateProvider(DatabaseType type)
        {
            if (_providers.TryGetValue(type, out var factory))
            {
                return factory();
            }
            throw new NotSupportedException($"不支持的数据库类型: {type}");
        }

        /// <summary>
        /// 创建数据库提供程序
        /// </summary>
        public IDatabaseProvider CreateProvider(string typeName)
        {
            if (Enum.TryParse<DatabaseType>(typeName, true, out var type))
            {
                return CreateProvider(type);
            }
            throw new NotSupportedException($"不支持的数据库类型: {typeName}");
        }
    }
}