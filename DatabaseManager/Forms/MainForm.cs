using DatabaseManager.DatabaseProviders;
using DatabaseManager.Forms;
using DatabaseManager.Models;
using DatabaseManager.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using Sunny.UI;
using System.Data;

namespace DatabaseManager
{
    public partial class MainForm : UIForm
    {
        private readonly ConfigManager _configManager;
        private readonly DatabaseProviderFactory _providerFactory;
        private readonly DataHelper _dataHelper;
        private readonly ILogger<MainForm> _logger;
        private readonly IServiceProvider _serviceProvider;

        // 布局容器引用
        private SplitContainer? _mainSplitContainer;
        private SplitContainer? _rightSplitContainer;
        private UITabControl? _tabControl;

        public MainForm(ConfigManager configManager, DatabaseProviderFactory providerFactory, 
            DataHelper dataHelper, ILogger<MainForm> logger, IServiceProvider serviceProvider)
        {
            _configManager = configManager;
            _providerFactory = providerFactory;
            _dataHelper = dataHelper;
            _logger = logger;
            _serviceProvider = serviceProvider;

            InitializeComponent();
            LoadDataSources();
        }

        private void InitializeComponent()
        {
            this.Text = "Database Manager";
            this.Size = new Size(1400, 900);
            this.StartPosition = FormStartPosition.CenterScreen;

            // 主容器面板 - 使用 TableLayoutPanel 进行精确布局
            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 2,
                ColumnCount = 1,
                Margin = new Padding(0)
            };
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50)); // 顶部菜单+工具栏区域
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // 主体内容区域
            this.Controls.Add(mainLayout);

            // 顶部面板 - 包含菜单和工具栏
            var topPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Height = 50
            };
            mainLayout.Controls.Add(topPanel, 0, 0);

            // 创建菜单
            var menu = new MenuStrip();
            menu.Items.AddRange(new ToolStripItem[]
            {
                new ToolStripMenuItem("文件(&F)", null, new ToolStripItem[]
                {
                    new ToolStripMenuItem("新建连接", null, OnAddConnection),
                    new ToolStripMenuItem("退出", null, (s, e) => Application.Exit())
                }),
                new ToolStripMenuItem("工具(&T)", null, new ToolStripItem[]
                {
                    new ToolStripMenuItem("选项", null, OnOptions)
                }),
                new ToolStripMenuItem("帮助(&H)", null, new ToolStripItem[]
                {
                    new ToolStripMenuItem("关于", null, OnAbout)
                })
            });
            topPanel.Controls.Add(menu);

            // 工具栏
            var toolStrip = new ToolStrip
            {
                Top = 24,
                GripStyle = ToolStripGripStyle.Hidden
            };
            toolStrip.Items.AddRange(new ToolStripItem[]
            {
                new ToolStripButton("新建连接", null, OnAddConnection) { DisplayStyle = ToolStripItemDisplayStyle.ImageAndText },
                new ToolStripButton("刷新", null, OnRefresh) { DisplayStyle = ToolStripItemDisplayStyle.ImageAndText },
                new ToolStripSeparator(),
                new ToolStripButton("生成文档", null, OnGenerateDocument) { DisplayStyle = ToolStripItemDisplayStyle.ImageAndText }
            });
            topPanel.Controls.Add(toolStrip);

            // 主体内容面板
            var contentPanel = new Panel
            {
                Dock = DockStyle.Fill
            };
            mainLayout.Controls.Add(contentPanel, 0, 1);

            // 主布局 SplitContainer - 左侧280，右侧自适应，可拖动
            _mainSplitContainer = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 280,
                SplitterWidth = 6,
                IsSplitterFixed = false,
                BackColor = Color.FromArgb(42, 42, 58) // 分隔条颜色
            };
            contentPanel.Controls.Add(_mainSplitContainer);

            // 左侧：数据源树
            var leftPanel = new Panel
            {
                Dock = DockStyle.Fill
            };
            _mainSplitContainer.Panel1.Controls.Add(leftPanel);

            _treeDataSources = new UITreeView
            {
                Dock = DockStyle.Fill,
                ShowLines = true,
                ShowPlusMinus = true,
                HideSelection = false
            };
            _treeDataSources.NodeMouseClick += OnTreeNodeClick;
            _treeDataSources.NodeMouseDoubleClick += OnTreeNodeDoubleClick;

            // 创建右键菜单
            _treeContextMenu = new ContextMenuStrip();
            _treeContextMenu.Items.Add("修改连接", null, OnEditConnection);
            _treeContextMenu.Items.Add("删除连接", null, OnDeleteConnection);
            _treeContextMenu.Items.Add(new ToolStripSeparator());
            _treeContextMenu.Items.Add("刷新", null, OnRefreshNode);
            _treeDataSources.ContextMenuStrip = _treeContextMenu;

            leftPanel.Controls.Add(_treeDataSources);

            // 右侧：上下布局 SplitContainer - 头部100，下部自适应，可拖动
            _rightSplitContainer = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterDistance = 100,
                SplitterWidth = 6,
                IsSplitterFixed = false,
                BackColor = Color.FromArgb(42, 42, 58) // 分隔条颜色
            };
            _mainSplitContainer.Panel2.Controls.Add(_rightSplitContainer);

            // 右侧头部：表信息面板
            _panelTableInfo = new UIPanel
            {
                Dock = DockStyle.Fill,
                Text = "表信息",
                Padding = new Padding(10)
            };
            _rightSplitContainer.Panel1.Controls.Add(_panelTableInfo);

            // 右侧下部：选项卡容器
            _tabControl = new UITabControl
            {
                Dock = DockStyle.Fill
            };
            _rightSplitContainer.Panel2.Controls.Add(_tabControl);

            // 表结构选项卡
            _tabTableStructure = new TabPage("表结构");
            _tabControl.TabPages.Add(_tabTableStructure);

            // 列信息表格
            _gridColumns = new UIDataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            _tabTableStructure.Controls.Add(_gridColumns);

            // 数据浏览选项卡
            _tabDataBrowser = new TabPage("数据浏览");
            _tabControl.TabPages.Add(_tabDataBrowser);

            _gridData = new UIDataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = true,
                AllowUserToDeleteRows = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            _tabDataBrowser.Controls.Add(_gridData);

            // SQL编辑器选项卡
            _tabSqlEditor = new TabPage("SQL编辑器");
            _tabControl.TabPages.Add(_tabSqlEditor);

            var sqlPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 2,
                ColumnCount = 1
            };
            sqlPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 120)); // SQL输入区
            sqlPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // 结果区
            _tabSqlEditor.Controls.Add(sqlPanel);

            // SQL输入区域
            var sqlInputPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(5)
            };
            sqlPanel.Controls.Add(sqlInputPanel, 0, 0);

            _txtSql = new UITextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true
            };
            sqlInputPanel.Controls.Add(_txtSql);

            var btnExecute = new UIButton
            {
                Text = "▶ 执行",
                Width = 80,
                Height = 32,
                Dock = DockStyle.Right,
                Margin = new Padding(5)
            };
            btnExecute.Click += OnExecuteSql;

            // 重新组织SQL输入区域布局
            sqlInputPanel.Controls.Clear();

            var sqlTextPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 0, 5, 0)
            };
            sqlTextPanel.Controls.Add(_txtSql);

            sqlInputPanel.Controls.Add(sqlTextPanel);
            sqlInputPanel.Controls.Add(btnExecute);

            // SQL结果区域
            _gridSqlResult = new UIDataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            sqlPanel.Controls.Add(_gridSqlResult, 0, 1);

            // 在窗体加载时设置分割条位置
            this.Load += OnFormLoad;
            this.Resize += OnFormResize;
        }

        private void OnFormLoad(object? sender, EventArgs e)
        {
            // 确保分割条位置正确
            if (_mainSplitContainer != null)
            {
                _mainSplitContainer.SplitterDistance = 280;
            }
            if (_rightSplitContainer != null)
            {
                _rightSplitContainer.SplitterDistance = 100;
            }
        }

        private void OnFormResize(object? sender, EventArgs e)
        {
            // 窗体大小改变时保持左侧宽度固定
            if (_mainSplitContainer != null && _mainSplitContainer.Width > 0)
            {
                // 保持左侧宽度为280，但不超过窗体宽度的50%
                var maxWidth = (int)(_mainSplitContainer.Width * 0.5);
                if (_mainSplitContainer.SplitterDistance > maxWidth)
                {
                    _mainSplitContainer.SplitterDistance = maxWidth;
                }
            }
        }

        private UITreeView _treeDataSources = null!;
        private ContextMenuStrip _treeContextMenu = null!;
        private TabPage _tabTableStructure = null!;
        private TabPage _tabDataBrowser = null!;
        private TabPage _tabSqlEditor = null!;
        private UIPanel _panelTableInfo = null!;
        private UIDataGridView _gridColumns = null!;
        private UIDataGridView _gridData = null!;
        private UITextBox _txtSql = null!;
        private UIDataGridView _gridSqlResult = null!;

        private void LoadDataSources()
        {
            _treeDataSources.Nodes.Clear();
            var dataSources = _configManager.LoadDataSources();

            foreach (var ds in dataSources.Where(d => d.IsEnabled))
            {
                var node = new TreeNode(ds.Name)
                {
                    ImageIndex = 0,
                    SelectedImageIndex = 0,
                    Tag = NodeTag.CreateDataSource(ds.Id)
                };
                node.Nodes.Add(new TreeNode("加载中..."));
                _treeDataSources.Nodes.Add(node);
            }
        }

        private async void OnTreeNodeClick(object? sender, TreeNodeMouseClickEventArgs e)
        {
            if (e.Node?.Tag is not NodeTag tag) return;

            switch (tag.Type)
            {
                case NodeType.DataSource:
                    if (e.Node.Nodes.Count == 1 && e.Node.Nodes[0].Text == "加载中...")
                    {
                        await LoadDatabasesAsync(e.Node, tag.DataSourceId);
                    }
                    break;
                case NodeType.Database:
                    if (e.Node.Nodes.Count == 1 && e.Node.Nodes[0].Text == "加载中...")
                    {
                        await LoadTablesAsync(e.Node, tag.DataSourceId, tag.DatabaseName!);
                    }
                    break;
                case NodeType.Table:
                    await LoadTableDetailsAsync(tag);
                    break;
            }
        }

        private async void OnTreeNodeDoubleClick(object? sender, TreeNodeMouseClickEventArgs e)
        {
            if (e.Node?.Tag is not NodeTag tag) return;

            if (tag.Type == NodeType.Table)
            {
                await LoadTableDataAsync(tag);
            }
        }

        private async Task LoadDatabasesAsync(TreeNode node, string dataSourceId)
        {
            var config = _configManager.GetDataSource(dataSourceId);
            if (config == null) return;

            try
            {
                node.Nodes.Clear();

                // 只显示配置中指定的数据库名
                var databaseName = config.Database;
                if (string.IsNullOrEmpty(databaseName))
                {
                    // 如果配置中没有指定数据库，尝试获取第一个可用数据库
                    var databases = await _dataHelper.GetDatabasesAsync(config);
                    databaseName = databases.FirstOrDefault();
                }

                if (!string.IsNullOrEmpty(databaseName))
                {
                    var dbNode = new TreeNode(databaseName)
                    {
                        ImageIndex = 1,
                        SelectedImageIndex = 1,
                        Tag = NodeTag.CreateDatabase(dataSourceId, databaseName)
                    };
                    dbNode.Nodes.Add(new TreeNode("加载中..."));
                    node.Nodes.Add(dbNode);
                }

                node.Expand();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "加载数据库失败");
                UIMessageBox.Show($"加载数据库失败: {ex.Message}", "错误", UIStyle.Red);
            }
        }

        private async Task LoadTablesAsync(TreeNode node, string dataSourceId, string databaseName)
        {
            var config = _configManager.GetDataSource(dataSourceId);
            if (config == null) return;

            try
            {
                node.Nodes.Clear();
                var tables = await _dataHelper.GetTablesAsync(config, databaseName);

                foreach (var table in tables)
                {
                    var tableNode = new TreeNode(table.Name)
                    {
                        ImageIndex = 2,
                        SelectedImageIndex = 2,
                        Tag = NodeTag.CreateTable(dataSourceId, databaseName, table.FullName),
                        ToolTipText = table.Description
                    };
                    node.Nodes.Add(tableNode);
                }

                node.Expand();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "加载表列表失败");
                UIMessageBox.Show($"加载表列表失败: {ex.Message}", "错误", UIStyle.Red);
            }
        }

        private async Task LoadTableDetailsAsync(NodeTag tag)
        {
            var config = _configManager.GetDataSource(tag.DataSourceId);
            if (config == null) return;

            try
            {
                var schema = await _dataHelper.GetTableSchemaAsync(config, tag.TableName!, tag.DatabaseName);
                if (schema == null) return;

                // 显示表信息
                _panelTableInfo.Text = $"表名: {schema.FullName}\n行数: {schema.RowCount}\n列数: {schema.Columns.Count}";

                // 显示列信息
                _gridColumns.DataSource = schema.Columns.Select(c => new
                {
                    序号 = c.OrdinalPosition,
                    列名 = c.Name,
                    数据类型 = c.DataType,
                    长度 = c.Length,
                    可空 = c.IsNullable ? "是" : "否",
                    主键 = c.IsPrimaryKey ? "是" : "",
                    自增 = c.IsIdentity ? "是" : "",
                    默认值 = c.DefaultValue,
                    说明 = c.Description
                }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "加载表结构失败");
                UIMessageBox.Show($"加载表结构失败: {ex.Message}", "错误", UIStyle.Red);
            }
        }

        private async Task LoadTableDataAsync(NodeTag tag)
        {
            var config = _configManager.GetDataSource(tag.DataSourceId);
            if (config == null) return;

            try
            {
                var data = await _dataHelper.GetTableDataAsync(config, tag.TableName!, tag.DatabaseName, 1000);
                _gridData.DataSource = data;
                
                // 自动切换到数据浏览选项卡
                _tabControl.SelectedTab = _tabDataBrowser;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "加载表数据失败");
                UIMessageBox.Show($"加载表数据失败: {ex.Message}", "错误", UIStyle.Red);
            }
        }

        private async void OnExecuteSql(object? sender, EventArgs e)
        {
            var selectedNode = _treeDataSources.SelectedNode;
            if (selectedNode?.Tag is not NodeTag tag)
            {
                UIMessageBox.Show("请先选择一个数据源", "提示", UIStyle.Orange);
                return;
            }

            var config = _configManager.GetDataSource(tag.DataSourceId);
            if (config == null) return;

            var sql = _txtSql.Text.Trim();
            if (string.IsNullOrEmpty(sql))
            {
                UIMessageBox.Show("请输入SQL语句", "提示", UIStyle.Orange);
                return;
            }

            try
            {
                if (sql.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
                {
                    var result = await _dataHelper.ExecuteQueryAsync(config, sql);
                    _gridSqlResult.DataSource = result;
                    
                    // 自动切换到SQL编辑器选项卡
                    _tabControl.SelectedTab = _tabSqlEditor;
                }
                else
                {
                    var affected = await _dataHelper.ExecuteNonQueryAsync(config, sql);
                    UIMessageBox.Show($"执行成功，影响行数: {affected}", "提示", UIStyle.Green);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "执行SQL失败");
                UIMessageBox.Show($"执行SQL失败: {ex.Message}", "错误", UIStyle.Red);
            }
        }

        private void OnAddConnection(object? sender, EventArgs e)
        {
            var dialog = new ConnectionDialog(_configManager, _providerFactory);
            if (dialog.ShowDialog() == DialogResult.OK)
            {
                LoadDataSources();
            }
        }

        private void OnEditConnection(object? sender, EventArgs e)
        {
            var selectedNode = _treeDataSources.SelectedNode;
            if (selectedNode?.Tag is not NodeTag tag || tag.Type != NodeType.DataSource)
            {
                UIMessageBox.Show("请先选择一个数据源", "提示", UIStyle.Orange);
                return;
            }

            var config = _configManager.GetDataSource(tag.DataSourceId);
            if (config == null) return;

            var dialog = new ConnectionDialog(_configManager, _providerFactory, config);
            if (dialog.ShowDialog() == DialogResult.OK)
            {
                LoadDataSources();
            }
        }

        private void OnDeleteConnection(object? sender, EventArgs e)
        {
            var selectedNode = _treeDataSources.SelectedNode;
            if (selectedNode?.Tag is not NodeTag tag || tag.Type != NodeType.DataSource)
            {
                UIMessageBox.Show("请先选择一个数据源", "提示", UIStyle.Orange);
                return;
            }

            var config = _configManager.GetDataSource(tag.DataSourceId);
            if (config == null) return;

            if (MessageBox.Show($"确定要删除数据源 \"{config.Name}\" 吗？", "确认删除", 
                MessageBoxButtons.OKCancel, MessageBoxIcon.Question) == DialogResult.OK)
            {
                _configManager.DeleteDataSource(tag.DataSourceId);
                LoadDataSources();
            }
        }

        private async void OnRefreshNode(object? sender, EventArgs e)
        {
            var selectedNode = _treeDataSources.SelectedNode;
            if (selectedNode == null) return;

            // 清除子节点并重新加载
            selectedNode.Nodes.Clear();
            selectedNode.Nodes.Add(new TreeNode("加载中..."));

            if (selectedNode.Tag is NodeTag tag)
            {
                switch (tag.Type)
                {
                    case NodeType.DataSource:
                        await LoadDatabasesAsync(selectedNode, tag.DataSourceId);
                        break;
                    case NodeType.Database:
                        await LoadTablesAsync(selectedNode, tag.DataSourceId, tag.DatabaseName!);
                        break;
                }
            }
        }

        private void OnRefresh(object? sender, EventArgs e)
        {
            LoadDataSources();
        }

        private void OnGenerateDocument(object? sender, EventArgs e)
        {
            // TODO: 生成文档功能
            UIMessageBox.Show("文档生成功能开发中...", "提示", UIStyle.Green);
        }

        private void OnOptions(object? sender, EventArgs e)
        {
            // TODO: 选项设置
        }

        private void OnAbout(object? sender, EventArgs e)
        {
            UIMessageBox.Show("Database Manager v1.0\n数据库管理工具", "关于", UIStyle.Green);
        }
    }
}