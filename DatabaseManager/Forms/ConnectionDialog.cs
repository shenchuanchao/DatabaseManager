using DatabaseManager.DatabaseProviders;
using DatabaseManager.Models;
using DatabaseManager.Services;
using Sunny.UI;

namespace DatabaseManager.Forms
{
    public partial class ConnectionDialog : UIForm
    {
        private readonly ConfigManager _configManager;
        private readonly DatabaseProviderFactory _providerFactory;
        private DataSourceConfig? _editingConfig;

        public ConnectionDialog(ConfigManager configManager, DatabaseProviderFactory providerFactory, DataSourceConfig? editingConfig = null)
        {
            _configManager = configManager;
            _providerFactory = providerFactory;
            _editingConfig = editingConfig;

            InitializeComponent();

            if (_editingConfig != null)
            {
                LoadConfig(_editingConfig);
            }
        }

        private void InitializeComponent()
        {
            this.Text = _editingConfig == null ? "新建连接" : "编辑连接";
            this.Size = new Size(500, 450);
            this.StartPosition = FormStartPosition.CenterParent;

            var panel = new UIPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20)
            };
            this.Controls.Add(panel);

            int y = 30;
            int labelWidth = 100;
            int controlWidth = 300;

            // 连接名称
            var lblName = new UILabel { Text = "连接名称:", Left = 30, Top = y, Width = labelWidth };
            panel.Controls.Add(lblName);

            _txtName = new UITextBox { Left = 140, Top = y, Width = controlWidth };
            panel.Controls.Add(_txtName);
            y += 40;

            // 数据库类型
            var lblType = new UILabel { Text = "数据库类型:", Left = 30, Top = y, Width = labelWidth };
            panel.Controls.Add(lblType);

            _cmbType = new UIComboBox 
            { 
                Left = 140, 
                Top = y, 
                Width = controlWidth,
                DropDownStyle = UIDropDownStyle.DropDownList
            };
            _cmbType.Items.AddRange(new object[] { "SqlServer", "MySql", "PostgreSql", "Sqlite" });
            _cmbType.SelectedIndex = 0;
            _cmbType.SelectedIndexChanged += OnTypeChanged;
            panel.Controls.Add(_cmbType);
            y += 40;

            // 主机地址
            var lblHost = new UILabel { Text = "主机地址:", Left = 30, Top = y, Width = labelWidth };
            panel.Controls.Add(lblHost);

            _txtHost = new UITextBox { Left = 140, Top = y, Width = controlWidth, Text = "localhost" };
            panel.Controls.Add(_txtHost);
            y += 40;

            // 端口
            var lblPort = new UILabel { Text = "端口:", Left = 30, Top = y, Width = labelWidth };
            panel.Controls.Add(lblPort);

            _txtPort = new UITextBox { Left = 140, Top = y, Width = 100, Text = "1433" };
            panel.Controls.Add(_txtPort);
            y += 40;

            // 数据库名
            var lblDatabase = new UILabel { Text = "数据库名:", Left = 30, Top = y, Width = labelWidth };
            panel.Controls.Add(lblDatabase);

            _txtDatabase = new UITextBox { Left = 140, Top = y, Width = controlWidth };
            panel.Controls.Add(_txtDatabase);
            y += 40;

            // 用户名
            var lblUsername = new UILabel { Text = "用户名:", Left = 30, Top = y, Width = labelWidth };
            panel.Controls.Add(lblUsername);

            _txtUsername = new UITextBox { Left = 140, Top = y, Width = controlWidth };
            panel.Controls.Add(_txtUsername);
            y += 40;

            // 密码
            var lblPassword = new UILabel { Text = "密码:", Left = 30, Top = y, Width = labelWidth };
            panel.Controls.Add(lblPassword);

            _txtPassword = new UITextBox 
            { 
                Left = 140, 
                Top = y, 
                Width = controlWidth,
                PasswordChar = '*'
            };
            panel.Controls.Add(_txtPassword);
            y += 40;

            // 高级选项 - 直接输入连接字符串
            _chkAdvanced = new UICheckBox 
            { 
                Text = "使用自定义连接字符串", 
                Left = 30, 
                Top = y, 
                Width = 200 
            };
            _chkAdvanced.CheckedChanged += OnAdvancedChanged;
            panel.Controls.Add(_chkAdvanced);
            y += 40;

            // 连接字符串输入框
            var lblConnStr = new UILabel { Text = "连接字符串:", Left = 30, Top = y, Width = labelWidth };
            panel.Controls.Add(lblConnStr);

            _txtConnectionString = new UITextBox 
            { 
                Left = 140, 
                Top = y, 
                Width = controlWidth, 
                Height = 60,
                Multiline = true,
                Enabled = false
            };
            panel.Controls.Add(_txtConnectionString);
            y += 80;

            // 按钮
            var btnTest = new UIButton
            {
                Text = "测试连接",
                Left = 140,
                Top = y,
                Width = 100
            };
            btnTest.Click += OnTestConnection;
            panel.Controls.Add(btnTest);

            var btnSave = new UIButton
            {
                Text = "保存",
                Left = 260,
                Top = y,
                Width = 80
            };
            btnSave.Click += OnSave;
            panel.Controls.Add(btnSave);

            var btnCancel = new UIButton
            {
                Text = "取消",
                Left = 360,
                Top = y,
                Width = 80
            };
            btnCancel.Click += (s, e) => this.DialogResult = DialogResult.Cancel;
            panel.Controls.Add(btnCancel);
        }

        private UITextBox _txtName = null!;
        private UIComboBox _cmbType = null!;
        private UITextBox _txtHost = null!;
        private UITextBox _txtPort = null!;
        private UITextBox _txtDatabase = null!;
        private UITextBox _txtUsername = null!;
        private UITextBox _txtPassword = null!;
        private UITextBox _txtConnectionString = null!;
        private UICheckBox _chkAdvanced = null!;

        private void LoadConfig(DataSourceConfig config)
        {
            _txtName.Text = config.Name;
            _cmbType.SelectedItem = config.Type.ToString();
            
            // 如果有自定义连接字符串，使用高级模式
            if (!string.IsNullOrEmpty(config.ConnectionString))
            {
                _chkAdvanced.Checked = true;
                _txtConnectionString.Text = config.ConnectionString;
            }
            else
            {
                _chkAdvanced.Checked = false;
                _txtHost.Text = config.Host;
                _txtPort.Text = config.Port.ToString();
                _txtDatabase.Text = config.Database;
                _txtUsername.Text = config.Username;
                _txtPassword.Text = config.Password;
            }
        }

        private void OnTypeChanged(object? sender, EventArgs e)
        {
            if (Enum.TryParse<DatabaseType>(_cmbType.SelectedItem?.ToString(), out var type))
            {
                _txtPort.Text = DataSourceConfig.GetDefaultPort(type).ToString();

                // SQLite 特殊处理
                if (type == DatabaseType.Sqlite)
                {
                    _txtHost.Text = "";
                    _txtPort.Text = "0";
                    _txtUsername.Text = "";
                    _txtPassword.Text = "";
                    _txtHost.Enabled = !_chkAdvanced.Checked;
                    _txtPort.Enabled = !_chkAdvanced.Checked;
                    _txtUsername.Enabled = !_chkAdvanced.Checked;
                    _txtPassword.Enabled = !_chkAdvanced.Checked;
                }
                else
                {
                    _txtHost.Enabled = !_chkAdvanced.Checked;
                    _txtPort.Enabled = !_chkAdvanced.Checked;
                    _txtUsername.Enabled = !_chkAdvanced.Checked;
                    _txtPassword.Enabled = !_chkAdvanced.Checked;
                }
            }
        }

        private void OnAdvancedChanged(object? sender, EventArgs e)
        {
            var isAdvanced = _chkAdvanced.Checked;
            _txtConnectionString.Enabled = isAdvanced;
            _txtHost.Enabled = !isAdvanced;
            _txtPort.Enabled = !isAdvanced;
            _txtDatabase.Enabled = !isAdvanced;
            _txtUsername.Enabled = !isAdvanced;
            _txtPassword.Enabled = !isAdvanced;
        }

        private async void OnTestConnection(object? sender, EventArgs e)
        {
            var config = GetConfigFromUI();
            if (config == null) return;

            var provider = _providerFactory.CreateProvider(config.Type);
            var success = await provider.TestConnectionAsync(config.GetConnectionString());

            if (success)
            {
                UIMessageBox.Show("连接测试成功！", "成功", UIStyle.Green);
            }
            else
            {
                UIMessageBox.Show("连接测试失败！", "错误", UIStyle.Red);
            }
        }

        private void OnSave(object? sender, EventArgs e)
        {
            var config = GetConfigFromUI();
            if (config == null) return;

            if (_editingConfig != null)
            {
                config.Id = _editingConfig.Id;
                config.CreatedAt = _editingConfig.CreatedAt;
                _configManager.UpdateDataSource(config);
            }
            else
            {
                _configManager.AddDataSource(config);
            }

            this.DialogResult = DialogResult.OK;
        }

        private DataSourceConfig? GetConfigFromUI()
        {
            if (string.IsNullOrWhiteSpace(_txtName.Text))
            {
                UIMessageBox.Show("请输入连接名称", "提示", UIStyle.Orange);
                return null;
            }

            if (!Enum.TryParse<DatabaseType>(_cmbType.SelectedItem?.ToString(), out var type))
            {
                UIMessageBox.Show("请选择数据库类型", "提示", UIStyle.Orange);
                return null;
            }

            // 使用自定义连接字符串
            if (_chkAdvanced.Checked)
            {
                if (string.IsNullOrWhiteSpace(_txtConnectionString.Text))
                {
                    UIMessageBox.Show("请输入连接字符串", "提示", UIStyle.Orange);
                    return null;
                }

                return new DataSourceConfig
                {
                    Id = _editingConfig?.Id ?? Guid.NewGuid().ToString("N"),
                    Name = _txtName.Text.Trim(),
                    Type = type,
                    ConnectionString = _txtConnectionString.Text.Trim()
                };
            }

            // 使用表单输入
            if (!int.TryParse(_txtPort.Text, out var port))
            {
                port = DataSourceConfig.GetDefaultPort(type);
            }

            return new DataSourceConfig
            {
                Id = _editingConfig?.Id ?? Guid.NewGuid().ToString("N"),
                Name = _txtName.Text.Trim(),
                Type = type,
                Host = _txtHost.Text.Trim(),
                Port = port,
                Database = _txtDatabase.Text.Trim(),
                Username = _txtUsername.Text.Trim(),
                Password = _txtPassword.Text
            };
        }
    }
}