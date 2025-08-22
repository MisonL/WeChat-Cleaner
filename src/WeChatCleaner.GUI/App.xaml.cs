using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using System;
using System.IO;
using System.Windows;
using WeChatCleaner.Configuration;
using WeChatCleaner.Contracts.Services;
using WeChatCleaner.Service;

namespace WeChatCleaner.GUI
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public static IHost? Host { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            // 配置Serilog
            Log.Logger = new LoggerConfiguration()
                .WriteTo.Console()
                .WriteTo.File(Path.Combine("logs", "gui-.log"), rollingInterval: RollingInterval.Day)
                .CreateLogger();

            try
            {
                // 创建主机
                Host = Microsoft.Extensions.Hosting.Host.CreateDefaultBuilder()
                    .UseSerilog()
                    .ConfigureServices((hostContext, services) =>
                    {
                        // 注册Serilog
                        services.AddLogging(builder =>
                        {
                            builder.AddSerilog(Log.Logger, dispose: true);
                        });
                        
                        // 注册服务
                        services.AddSingleton<IConfigurationService, ConfigurationService>();
                        services.AddSingleton<ICleanerService, CleanerService>();
                        services.AddSingleton<ISystemCleanerService, SystemCleanerService>();
                        services.AddTransient<MainWindow>();
                    })
                    .Build();

                // 启动主机
                Host.Start();

                // 显示主窗口
                var mainWindow = Host.Services.GetRequiredService<MainWindow>();
                mainWindow.Show();

                base.OnStartup(e);
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "应用程序启动时发生致命错误");
                throw;
            }
        }

        protected override async void OnExit(ExitEventArgs e)
        {
            // 停止并释放主机
            if (Host != null)
            {
                await Host.StopAsync();
                Host.Dispose();
            }

            Log.CloseAndFlush();
            base.OnExit(e);
        }
    }
}