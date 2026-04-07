# Database Manager

一个基于 .NET 8 WinForms 的数据库管理工具，使用 SunnyUI 和抽象工厂模式设计。

## 功能特性

### 1. 数据源管理
- 添加/编辑/删除数据源连接
- 支持 SQL Server、MySQL、PostgreSQL、SQLite
- 连接测试功能
- 连接配置持久化存储

### 2. 数据库浏览器
- 树形视图展示数据源 → 数据库 → 表 → 列
- 支持展开/折叠
- 刷新功能
- 表行数显示

### 3. 元数据展示
- 表属性（行数、创建时间等）
- 列信息（名称、类型、可空、主键、自增、默认值、说明）
- 数据类型和长度显示

### 4. 数据浏览与编辑
- DataGridView 网格显示表数据
- 支持分页（默认1000行）
- 数据编辑功能（开发中）

### 5. SQL 执行器
- 内置 SQL 编辑器
- 执行任意 SQL 语句
- 查询结果显示
- 影响行数提示

### 6. 文档生成
- 一键生成数据字典文档（开发中）

## 技术架构

### 项目结构
```
DatabaseManager/
├── DatabaseManager.sln          # 解决方案文件
├── DatabaseManager/             # 主项目
│   ├── Forms/                   # 窗体
│   │   ├── MainForm.cs          # 主窗体
│   │   └── ConnectionDialog.cs  # 连接配置对话框
│   ├── DatabaseProviders/       # 数据库提供程序
│   │   ├── IDatabaseProvider.cs # 提供程序接口
│   │   ├── SqlServerProvider.cs # SQL Server 实现
│   │   ├── MySqlProvider.cs     # MySQL 实现
│   │   ├── PostgreSqlProvider.cs# PostgreSQL 实现
│   │   ├── SqliteProvider.cs    # SQLite 实现
│   │   └── DatabaseProviderFactory.cs # 工厂类
│   ├── Models/                  # 数据模型
│   │   └── DataSourceConfig.cs  # 配置模型
│   ├── Services/                # 服务层
│   │   ├── ConfigManager.cs     # 配置管理
│   │   └── DataHelper.cs        # 数据访问辅助
│   ├── Program.cs               # 程序入口
│   ├── appsettings.json         # 应用配置
│   └── connections.json         # 连接配置
└── README.md
```

### 设计模式
- **抽象工厂模式**：隔离不同数据库的差异
- **依赖注入**：使用 Microsoft.Extensions.DependencyInjection
- **单例模式**：配置管理器

### 使用的 NuGet 包
- **SunnyUI**：WinForms UI 组件库
- **Microsoft.Data.SqlClient**：SQL Server 驱动
- **MySqlConnector**：MySQL 驱动
- **Npgsql**：PostgreSQL 驱动
- **Microsoft.Data.Sqlite**：SQLite 驱动
- **Microsoft.Extensions.DependencyInjection**：依赖注入
- **Microsoft.Extensions.Configuration**：配置管理
- **Serilog**：日志记录
- **Newtonsoft.Json**：JSON 序列化

## 开发环境

- .NET 8.0
- Visual Studio 2022 或 VS Code
- Windows 10/11

## 运行项目

### 1. 还原 NuGet 包
```bash
cd DatabaseManager
dotnet restore
```

### 2. 运行项目
```bash
dotnet run
```

### 3. 发布
```bash
dotnet publish -c Release -o ./publish
```

## 使用说明

### 添加数据源
1. 点击工具栏"新建连接"按钮
2. 输入连接名称
3. 选择数据库类型
4. 填写主机地址、端口、数据库名、用户名、密码
5. 点击"测试连接"验证
6. 点击"保存"

### 浏览数据库
1. 在左侧树形视图中展开数据源
2. 展开数据库节点查看表列表
3. 单击表名查看表结构
4. 双击表名查看表数据

### 执行 SQL
1. 切换到"SQL编辑器"选项卡
2. 输入 SQL 语句
3. 点击"执行"按钮
4. 查看执行结果

## 配置说明

### appsettings.json
```json
{
  "Theme": "Dark",              // 主题：Dark/Light
  "Language": "zh-CN",          // 语言
  "DefaultQueryLimit": 1000,    // 默认查询行数限制
  "AutoSaveSql": true,          // 自动保存SQL
  "SqlHistoryCount": 50,        // SQL历史记录数量
  "ShowSystemDatabases": false, // 显示系统数据库
  "ConnectionTimeout": 30,      // 连接超时（秒）
  "CommandTimeout": 60          // 命令超时（秒）
}
```

### connections.json
存储数据源连接配置，位于 `%APPDATA%\DatabaseManager\connections.json`

## 待开发功能

- [ ] 表结构管理（创建/修改/删除表）
- [ ] 数据编辑（新增/修改/删除行）
- [ ] SQL 语法高亮
- [ ] 数据字典文档生成（Word/PDF）
- [ ] 数据导入/导出
- [ ] 索引管理
- [ ] 外键管理
- [ ] 触发器管理

## 许可证

MIT License

## 作者

沈川超