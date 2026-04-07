using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace DatabaseManager.Models
{
    /// <summary>
    /// 数据源配置
    /// </summary>
    public class DataSourceConfig
    {
        /// <summary>
        /// 唯一标识
        /// </summary>
        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        /// <summary>
        /// 连接名称
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// 数据库类型
        /// </summary>
        [JsonConverter(typeof(StringEnumConverter))]
        public DatabaseType Type { get; set; } = DatabaseType.SqlServer;

        /// <summary>
        /// 主机地址
        /// </summary>
        public string Host { get; set; } = "localhost";

        /// <summary>
        /// 端口
        /// </summary>
        public int Port { get; set; }

        /// <summary>
        /// 数据库名称
        /// </summary>
        public string Database { get; set; } = string.Empty;

        /// <summary>
        /// 用户名
        /// </summary>
        public string Username { get; set; } = string.Empty;

        /// <summary>
        /// 密码（加密存储）
        /// </summary>
        public string Password { get; set; } = string.Empty;

        /// <summary>
        /// 连接字符串（可选，优先使用）
        /// </summary>
        public string? ConnectionString { get; set; }

        /// <summary>
        /// 创建时间
        /// </summary>
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        /// <summary>
        /// 最后连接时间
        /// </summary>
        public DateTime? LastConnectedAt { get; set; }

        /// <summary>
        /// 是否启用
        /// </summary>
        public bool IsEnabled { get; set; } = true;

        /// <summary>
        /// 获取连接字符串
        /// </summary>
        public string GetConnectionString()
        {
            if (!string.IsNullOrEmpty(ConnectionString))
                return ConnectionString;

            return Type switch
            {
                DatabaseType.SqlServer => $"Server={Host},{Port};Database={Database};User Id={Username};Password={Password};TrustServerCertificate=True;",
                DatabaseType.MySql => $"Server={Host};Port={Port};Database={Database};User ID={Username};Password={Password};",
                DatabaseType.PostgreSql => $"Host={Host};Port={Port};Database={Database};Username={Username};Password={Password};",
                DatabaseType.Sqlite => $"Data Source={Host};",
                _ => throw new NotSupportedException($"不支持的数据库类型: {Type}")
            };
        }

        /// <summary>
        /// 获取默认端口
        /// </summary>
        public static int GetDefaultPort(DatabaseType type)
        {
            return type switch
            {
                DatabaseType.SqlServer => 1433,
                DatabaseType.MySql => 3306,
                DatabaseType.PostgreSql => 5432,
                DatabaseType.Sqlite => 0,
                _ => 0
            };
        }
    }

    /// <summary>
    /// 数据库类型枚举
    /// </summary>
    public enum DatabaseType
    {
        SqlServer,
        MySql,
        PostgreSql,
        Sqlite
    }

    /// <summary>
    /// 数据库表信息
    /// </summary>
    public class DbTable
    {
        /// <summary>
        /// 表名
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// 架构
        /// </summary>
        public string Schema { get; set; } = string.Empty;

        /// <summary>
        /// 表说明
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// 行数
        /// </summary>
        public long RowCount { get; set; }

        /// <summary>
        /// 创建时间
        /// </summary>
        public DateTime? CreatedAt { get; set; }

        /// <summary>
        /// 修改时间
        /// </summary>
        public DateTime? ModifiedAt { get; set; }

        /// <summary>
        /// 列集合
        /// </summary>
        public List<DbColumn> Columns { get; set; } = new();

        /// <summary>
        /// 完整名称
        /// </summary>
        public string FullName => string.IsNullOrEmpty(Schema) ? Name : $"{Schema}.{Name}";
    }

    /// <summary>
    /// 数据库列信息
    /// </summary>
    public class DbColumn
    {
        /// <summary>
        /// 列名
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// 数据类型
        /// </summary>
        public string DataType { get; set; } = string.Empty;

        /// <summary>
        /// 长度/精度
        /// </summary>
        public string? Length { get; set; }

        /// <summary>
        /// 是否可空
        /// </summary>
        public bool IsNullable { get; set; }

        /// <summary>
        /// 是否主键
        /// </summary>
        public bool IsPrimaryKey { get; set; }

        /// <summary>
        /// 是否自增
        /// </summary>
        public bool IsIdentity { get; set; }

        /// <summary>
        /// 默认值
        /// </summary>
        public string? DefaultValue { get; set; }

        /// <summary>
        /// 列说明
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// 序号
        /// </summary>
        public int OrdinalPosition { get; set; }
    }

    /// <summary>
    /// 树节点标签类型
    /// </summary>
    public enum NodeType
    {
        Root,
        DataSource,
        Database,
        Table,
        Column,
        Index,
        Procedure,
        Function
    }

    /// <summary>
    /// 树节点标签数据
    /// </summary>
    public class NodeTag
    {
        public NodeType Type { get; set; }
        public string DataSourceId { get; set; } = string.Empty;
        public string? DatabaseName { get; set; }
        public string? TableName { get; set; }
        public string? ColumnName { get; set; }
        public object? Data { get; set; }

        public static NodeTag CreateDataSource(string dataSourceId) => 
            new() { Type = NodeType.DataSource, DataSourceId = dataSourceId };

        public static NodeTag CreateDatabase(string dataSourceId, string databaseName) => 
            new() { Type = NodeType.Database, DataSourceId = dataSourceId, DatabaseName = databaseName };

        public static NodeTag CreateTable(string dataSourceId, string databaseName, string tableName) => 
            new() { Type = NodeType.Table, DataSourceId = dataSourceId, DatabaseName = databaseName, TableName = tableName };
    }
}