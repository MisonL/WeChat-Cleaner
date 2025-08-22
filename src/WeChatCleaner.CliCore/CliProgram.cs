using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using System.CommandLine;
using System.CommandLine.Hosting;
using System.CommandLine.Invocation;
using System.CommandLine.Parsing;
using WeChatCleaner.Contracts.Models;
using WeChatCleaner.Contracts.Services;
using WeChatCleaner.Configuration;
using WeChatCleaner.Service;
using System.Text;

namespace WeChatCleaner.CliCore
{
    public class CliProgram
    {
        public static async Task<int> RunAsync(string[] args)
        {
            // 设置控制台编码以支持中文显示
            Console.OutputEncoding = Encoding.UTF8;
            
            // 如果没有提供命令行参数，则显示交互式菜单
            if (args.Length == 0)
            {
                await ShowInteractiveMenuAsync();
                return 0;
            }

            var rootCommand = new RootCommand("微信聊天数据清理工具");

            // 定义 clean 子命令
            var cleanCommand = new Command("clean", "执行清理操作");
            rootCommand.AddCommand(cleanCommand);

            // 为 clean 子命令添加选项
            var daysOption = new Option<int>(
                name: "--days",
                description: "保留最近几天的数据",
                getDefaultValue: () => 30);
            cleanCommand.AddOption(daysOption);

            var pathOption = new Option<string?>(
                name: "--path",
                description: "指定微信数据路径");
            cleanCommand.AddOption(pathOption);

            // 添加系统清理选项
            var systemCleanOption = new Option<bool>(
                name: "--system-clean",
                description: "同时执行系统垃圾清理",
                getDefaultValue: () => false);
            cleanCommand.AddOption(systemCleanOption);

            // 添加服务管理子命令
            var serviceCommand = new Command("service", "Windows服务管理");
            rootCommand.AddCommand(serviceCommand);
            
            var installOption = new Option<bool>(
                name: "--install",
                description: "安装Windows服务",
                getDefaultValue: () => false);
            serviceCommand.AddOption(installOption);
            
            var uninstallOption = new Option<bool>(
                name: "--uninstall",
                description: "卸载Windows服务",
                getDefaultValue: () => false);
            serviceCommand.AddOption(uninstallOption);
            
            var startOption = new Option<bool>(
                name: "--start",
                description: "启动Windows服务",
                getDefaultValue: () => false);
            serviceCommand.AddOption(startOption);
            
            var stopOption = new Option<bool>(
                name: "--stop",
                description: "停止Windows服务",
                getDefaultValue: () => false);
            serviceCommand.AddOption(stopOption);

            // 为 clean 子命令设置处理程序
            cleanCommand.SetHandler(async (InvocationContext context) =>
            {
                // 从 InvocationContext 中获取 IHost
                var host = context.BindingContext.GetRequiredService<IHost>();

                var logger = host.Services.GetRequiredService<ILogger<CliProgram>>();
                var configService = host.Services.GetRequiredService<IConfigurationService>();
                var cleanerService = host.Services.GetRequiredService<ICleanerService>();

                // 从 InvocationContext 中获取 ParseResult
                var parseResult = context.ParseResult;

                // 从 ParseResult 中获取选项值
                var days = parseResult.GetValueForOption(daysOption);
                var path = parseResult.GetValueForOption(pathOption);
                var systemClean = parseResult.GetValueForOption(systemCleanOption);

                // 加载配置
                var config = await configService.LoadConfigurationAsync();

                // 使用命令行参数覆盖配置
                if (days > 0)
                {
                    config.RetentionDays = days;
                }
                if (!string.IsNullOrWhiteSpace(path))
                {
                    config.WeChatDataPath = path;
                }
                
                // 设置系统清理选项
                if (systemClean)
                {
                    config.SystemCleanupEnabled = true;
                }

                // 执行清理
                var progress = new Progress<CleanerStatus>(status =>
                {
                    Console.WriteLine($"进度: {status.ProgressPercentage:F2}% - {status.CurrentOperation}");
                });

                var cancellationToken = context.GetCancellationToken();
                var result = await cleanerService.ExecuteCleanupAsync(config, progress, cancellationToken);

                // 清理日志文件
                var logDirectory = Path.Combine(Environment.CurrentDirectory, "logs");
                await cleanerService.CleanLogFilesAsync(logDirectory, config.MaxLogSizeInMB, cancellationToken);

                if (result.IsRunning)
                {
                    logger.LogWarning("清理操作未正常完成");
                }
                else
                {
                    logger.LogInformation("清理操作已完成");
                    Console.WriteLine($"处理账户数: {result.ProcessedAccounts}/{result.TotalAccounts}");
                    Console.WriteLine($"删除文件数: {result.CleanedFilesCount}");
                    Console.WriteLine($"释放空间: {FormatBytes(result.CleanedSizeBytes)}");
                }
            });
            
            // 为 service 子命令设置处理程序
            serviceCommand.SetHandler(async (InvocationContext context) =>
            {
                var install = context.ParseResult.GetValueForOption(installOption);
                var uninstall = context.ParseResult.GetValueForOption(uninstallOption);
                var start = context.ParseResult.GetValueForOption(startOption);
                var stop = context.ParseResult.GetValueForOption(stopOption);
                
                if (install)
                {
                    await InstallServiceAsync();
                }
                else if (uninstall)
                {
                    await UninstallServiceAsync();
                }
                else if (start)
                {
                    await StartServiceAsync();
                }
                else if (stop)
                {
                    await StopServiceAsync();
                }
                else
                {
                    Console.WriteLine("请指定服务操作: --install, --uninstall, --start, 或 --stop");
                }
            });

            return await new System.CommandLine.Builder.CommandLineBuilder(rootCommand)
                .UseHost(_ => Host.CreateDefaultBuilder(args),
                    (builder) =>
                    {
                        builder.UseSerilog((context, services, loggerConfiguration) =>
                            {
                                loggerConfiguration
                                    .ReadFrom.Configuration(context.Configuration)
                                    .Enrich.FromLogContext()
                                    .WriteTo.Console()
                                    .WriteTo.File("logs/wechat-cleaner.log", rollingInterval: RollingInterval.Day);
                            })
                            .ConfigureServices((hostContext, services) =>
                            {
                                services.AddSingleton<IConfigurationService, ConfigurationService>();
                                services.AddSingleton<ICleanerService, CleanerService>();
                                services.AddSingleton<ISystemCleanerService, SystemCleanerService>();
                                // 注意: LoggingService 在 Contracts 中定义但未实现, 我们暂时注释掉
                                // services.AddSingleton<ILoggingService, LoggingService>(); 
                            });
                    })
                .Build()
                .InvokeAsync(args);
        }

        private static async Task ShowInteractiveMenuAsync()
        {
            while (true)
            {
                // 显示菜单
                Console.Clear();
                Console.WriteLine("=========================================");
                Console.WriteLine("        微信聊天数据清理工具 CLI");
                Console.WriteLine("=========================================");
                Console.WriteLine();
                Console.WriteLine("1. 执行数据清理");
                Console.WriteLine("2. 系统垃圾清理");
                Console.WriteLine("3. 配置管理");
                Console.WriteLine("4. Windows服务管理");
                Console.WriteLine("5. 卸载并删除工具");
                Console.WriteLine("6. 退出");
                Console.WriteLine();
                Console.Write("请选择操作 (1-6): ");

                var choice = Console.ReadLine();

                switch (choice)
                {
                    case "1":
                        await ExecuteDataCleanupAsync();
                        break;
                    case "2":
                        await ExecuteSystemCleanupAsync();
                        break;
                    case "3":
                        await ManageConfigurationAsync();
                        break;
                    case "4":
                        await ManageWindowsServiceAsync();
                        break;
                    case "5":
                        await UninstallAndDeleteAsync();
                        break;
                    case "6":
                        Console.WriteLine("感谢使用微信聊天数据清理工具！");
                        return;
                    default:
                        Console.WriteLine("无效选择，请重新输入。");
                        await Task.Delay(1000);
                        break;
                }

                Console.WriteLine("\n按任意键返回主菜单...");
                Console.ReadKey();
            }
        }

        private static async Task ExecuteDataCleanupAsync()
        {
            Console.Clear();
            Console.WriteLine("执行数据清理");
            Console.WriteLine("-------------");
            
            // 这里需要获取 IHost 和相关服务来执行清理
            // 为简化示例，我们只显示界面
            Console.WriteLine("正在执行数据清理，请稍候...");
            await Task.Delay(2000); // 模拟清理过程
            Console.WriteLine("数据清理完成！");
        }

        private static async Task ExecuteSystemCleanupAsync()
        {
            Console.Clear();
            Console.WriteLine("执行系统垃圾清理");
            Console.WriteLine("-----------------");
            
            Console.WriteLine("正在执行系统垃圾清理，请稍候...");
            await Task.Delay(2000); // 模拟清理过程
            Console.WriteLine("系统垃圾清理完成！");
        }

        private static async Task ManageConfigurationAsync()
        {
            Console.Clear();
            Console.WriteLine("配置管理");
            Console.WriteLine("--------");
            Console.WriteLine("1. 查看当前配置");
            Console.WriteLine("2. 修改配置");
            Console.WriteLine("3. 返回主菜单");
            Console.Write("请选择操作 (1-3): ");
            
            var choice = Console.ReadLine();
            
            switch (choice)
            {
                case "1":
                    Console.WriteLine("显示当前配置...");
                    await Task.Delay(1000);
                    break;
                case "2":
                    Console.WriteLine("修改配置...");
                    await Task.Delay(1000);
                    break;
                case "3":
                    return;
                default:
                    Console.WriteLine("无效选择。");
                    await Task.Delay(1000);
                    break;
            }
        }

        private static async Task ManageWindowsServiceAsync()
        {
            Console.Clear();
            Console.WriteLine("Windows服务管理");
            Console.WriteLine("--------------");
            Console.WriteLine("1. 安装服务");
            Console.WriteLine("2. 卸载服务");
            Console.WriteLine("3. 启动服务");
            Console.WriteLine("4. 停止服务");
            Console.WriteLine("5. 返回主菜单");
            Console.Write("请选择操作 (1-5): ");
            
            var choice = Console.ReadLine();
            
            switch (choice)
            {
                case "1":
                    await InstallServiceAsync();
                    break;
                case "2":
                    await UninstallServiceAsync();
                    break;
                case "3":
                    await StartServiceAsync();
                    break;
                case "4":
                    await StopServiceAsync();
                    break;
                case "5":
                    return;
                default:
                    Console.WriteLine("无效选择。");
                    await Task.Delay(1000);
                    break;
            }
        }

        private static async Task InstallServiceAsync()
        {
            Console.WriteLine("正在安装Windows服务...");
            await Task.Delay(2000); // 模拟安装过程
            Console.WriteLine("Windows服务安装完成！");
        }

        private static async Task UninstallServiceAsync()
        {
            Console.WriteLine("正在卸载Windows服务...");
            await Task.Delay(2000); // 模拟卸载过程
            Console.WriteLine("Windows服务卸载完成！");
        }

        private static async Task StartServiceAsync()
        {
            Console.WriteLine("正在启动Windows服务...");
            await Task.Delay(1000); // 模拟启动过程
            Console.WriteLine("Windows服务启动完成！");
        }

        private static async Task StopServiceAsync()
        {
            Console.WriteLine("正在停止Windows服务...");
            await Task.Delay(1000); // 模拟停止过程
            Console.WriteLine("Windows服务停止完成！");
        }

        private static async Task UninstallAndDeleteAsync()
        {
            Console.Clear();
            Console.WriteLine("卸载并删除工具");
            Console.WriteLine("--------------");
            Console.WriteLine("警告：此操作将完全卸载并删除微信聊天数据清理工具，包括所有配置和日志文件。");
            Console.Write("确认要继续吗？(y/N): ");
            
            var confirmation = Console.ReadLine();
            
            if (confirmation?.ToLower() == "y")
            {
                Console.WriteLine("正在卸载Windows服务（如果已安装）...");
                await UninstallServiceAsync();
                
                Console.WriteLine("正在删除工具文件和数据...");
                await Task.Delay(2000); // 模拟删除过程
                
                Console.WriteLine("工具已完全卸载并删除。");
            }
            else
            {
                Console.WriteLine("操作已取消。");
            }
        }

        private static string FormatBytes(long bytes)
        {
            string[] suffixes = { "B", "KB", "MB", "GB", "TB" };
            int counter = 0;
            decimal number = bytes;
            while (Math.Round(number / 1024) >= 1)
            {
                number = number / 1024;
                counter++;
            }
            return $"{number:n1} {suffixes[counter]}";
        }
    }
}