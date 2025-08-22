using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using WeChatCleaner.Configuration;
using WeChatCleaner.Contracts.Services;
using WeChatCleaner.Service;
using WeChatCleaner.ServiceHost;

// 配置Serilog
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File("logs/service-host-.log", rollingInterval: RollingInterval.Day)
    .CreateBootstrapLogger();

try
{
    Log.Information("正在启动微信聊天数据清理服务...");

    var builder = Host.CreateApplicationBuilder(args);

    // 配置Serilog
    builder.Services.AddSerilog((services, loggerConfiguration) =>
    {
        loggerConfiguration
            .ReadFrom.Configuration(builder.Configuration)
            .Enrich.FromLogContext();
    });

    // 注册服务
    builder.Services.AddSingleton<IConfigurationService, ConfigurationService>();
    builder.Services.AddSingleton<ICleanerService, CleanerService>();
    builder.Services.AddSingleton<ISystemCleanerService, SystemCleanerService>();
    builder.Services.AddHostedService<WeChatCleanerService>();
    builder.Services.AddHostedService<McpServer>();

    // 配置全局异常处理
    builder.Services.Configure<HostOptions>(options =>
    {
        options.BackgroundServiceExceptionBehavior = BackgroundServiceExceptionBehavior.StopHost;
    });

    // 构建并运行主机
    var host = builder.Build();
    
    // 添加应用程序域级别的异常处理
    AppDomain.CurrentDomain.UnhandledException += (sender, eventArgs) =>
    {
        Log.Fatal((Exception)eventArgs.ExceptionObject, "应用程序域中发生未处理的异常");
    };
    
    // 添加任务级别的异常处理
    TaskScheduler.UnobservedTaskException += (sender, eventArgs) =>
    {
        Log.Error(eventArgs.Exception, "发生未观察的任务异常");
        eventArgs.SetObserved(); // 防止应用程序崩溃
    };
    
    await host.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "微信聊天数据清理服务启动时发生致命错误");
    return 1;
}
finally
{
    Log.CloseAndFlush();
}

return 0;