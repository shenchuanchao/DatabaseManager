using DatabaseManager.Models;
using Newtonsoft.Json;

namespace DatabaseManager.Services
{
    /// <summary>
    /// 配置管理器
    /// </summary>
    public class ConfigManager
    {
        private readonly string _configPath;
        private readonly string _connectionsPath;
        private readonly object _lock = new();

        public ConfigManager()
        {
            var appDataPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "DatabaseManager");
            
            if (!Directory.Exists(appDataPath))
                Directory.CreateDirectory(appDataPath);

            _configPath = Path.Combine(appDataPath, "appsettings.json");
            _connectionsPath = Path.Combine(appDataPath, "connections.json");
        }

        /// <summary>
        /// 获取配置文件路径
        /// </summary>
        public string ConfigPath => _configPath;

        /// <summary>
        /// 获取连接配置文件路径
        /// </summary>
        public string ConnectionsPath => _connectionsPath;

        /// <summary>
        /// 加载应用配置
        /// </summary>
        public AppSettings LoadAppSettings()
        {
            if (!File.Exists(_configPath))
            {
                var defaultSettings = new AppSettings();
                SaveAppSettings(defaultSettings);
                return defaultSettings;
            }

            var json = File.ReadAllText(_configPath);
            return JsonConvert.DeserializeObject<AppSettings>(json) ?? new AppSettings();
        }

        /// <summary>
        /// 保存应用配置
        /// </summary>
        public void SaveAppSettings(AppSettings settings)
        {
            lock (_lock)
            {
                var json = JsonConvert.SerializeObject(settings, Formatting.Indented);
                File.WriteAllText(_configPath, json);
            }
        }

        /// <summary>
        /// 加载数据源配置列表
        /// </summary>
        public List<DataSourceConfig> LoadDataSources()
        {
            if (!File.Exists(_connectionsPath))
                return new List<DataSourceConfig>();

            var json = File.ReadAllText(_connectionsPath);
            return JsonConvert.DeserializeObject<List<DataSourceConfig>>(json) ?? new List<DataSourceConfig>();
        }

        /// <summary>
        /// 保存数据源配置列表
        /// </summary>
        public void SaveDataSources(List<DataSourceConfig> dataSources)
        {
            lock (_lock)
            {
                var json = JsonConvert.SerializeObject(dataSources, Formatting.Indented);
                File.WriteAllText(_connectionsPath, json);
            }
        }

        /// <summary>
        /// 添加数据源
        /// </summary>
        public void AddDataSource(DataSourceConfig dataSource)
        {
            var dataSources = LoadDataSources();
            dataSource.CreatedAt = DateTime.Now;
            dataSources.Add(dataSource);
            SaveDataSources(dataSources);
        }

        /// <summary>
        /// 更新数据源
        /// </summary>
        public void UpdateDataSource(DataSourceConfig dataSource)
        {
            var dataSources = LoadDataSources();
            var index = dataSources.FindIndex(d => d.Id == dataSource.Id);
            if (index >= 0)
            {
                dataSources[index] = dataSource;
                SaveDataSources(dataSources);
            }
        }

        /// <summary>
        /// 删除数据源
        /// </summary>
        public void DeleteDataSource(string id)
        {
            var dataSources = LoadDataSources();
            dataSources.RemoveAll(d => d.Id == id);
            SaveDataSources(dataSources);
        }

        /// <summary>
        /// 获取数据源
        /// </summary>
        public DataSourceConfig? GetDataSource(string id)
        {
            var dataSources = LoadDataSources();
            return dataSources.FirstOrDefault(d => d.Id == id);
        }
    }

    /// <summary>
    /// 应用设置
    /// </summary>
    public class AppSettings
    {
        /// <summary>
        /// 主题
        /// </summary>
        public string Theme { get; set; } = "Dark";

        /// <summary>
        /// 语言
        /// </summary>
        public string Language { get; set; } = "zh-CN";

        /// <summary>
        /// 默认查询行数限制
        /// </summary>
        public int DefaultQueryLimit { get; set; } = 1000;

        /// <summary>
        /// 自动保存SQL
        /// </summary>
        public bool AutoSaveSql { get; set; } = true;

        /// <summary>
        /// SQL历史记录数量
        /// </summary>
        public int SqlHistoryCount { get; set; } = 50;

        /// <summary>
        /// 显示系统数据库
        /// </summary>
        public bool ShowSystemDatabases { get; set; } = false;

        /// <summary>
        /// 连接超时（秒）
        /// </summary>
        public int ConnectionTimeout { get; set; } = 30;

        /// <summary>
        /// 命令超时（秒）
        /// </summary>
        public int CommandTimeout { get; set; } = 60;
    }
}