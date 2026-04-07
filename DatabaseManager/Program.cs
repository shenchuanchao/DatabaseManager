using DatabaseManager.DatabaseProviders;
using DatabaseManager.Forms;
using DatabaseManager.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using Sunny.UI;

namespace DatabaseManager
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            // 配置 Serilog
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.Console()
                .WriteTo.File(
                    Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                        "DatabaseManager",
                        "logs",
                        "log-.txt"),
                    rollingInterval: RollingInterval.Day)
                .CreateLogger();

            // 配置依赖注入
            var services = new ServiceCollection();
            ConfigureServices(services);
            var serviceProvider = services.BuildServiceProvider();

            // 设置 SunnyUI 主题
            UIStyles.SetStyle(UIStyle.Blue);

            // 运行主窗体
            var mainForm = serviceProvider.GetRequiredService<MainForm>();
            Application.Run(mainForm);

            Log.CloseAndFlush();
        }

        private static void ConfigureServices(IServiceCollection services)
        {
            // 日志
            services.AddLogging(builder =>
            {
                builder.AddSerilog();
            });

            // 单例服务
            services.AddSingleton<ConfigManager>();
            services.AddSingleton<DatabaseProviderFactory>();
            services.AddSingleton<DataHelper>();

            // 窗体
            services.AddTransient<MainForm>();
            services.AddTransient<ConnectionDialog>();
        }
    }
}