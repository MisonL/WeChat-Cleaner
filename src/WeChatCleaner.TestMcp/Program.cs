using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using WeChatCleaner.Configuration;
using WeChatCleaner.Contracts.Services;
using WeChatCleaner.Service;
using WeChatCleaner.ServiceHost;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Diagnostics;

namespace WeChatCleaner.TestMcp
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            // 配置Serilog
            Log.Logger = new LoggerConfiguration()
                .WriteTo.Console()
                .WriteTo.File("logs/test-mcp-.log", rollingInterval: RollingInterval.Day)
                .CreateBootstrapLogger();

            try
            {
                Log.Information("正在启动MCP测试...");

                // 创建主机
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
                builder.Services.AddHostedService<McpServer>();

                // 构建主机
                var host = builder.Build();

                // 启动主机（但不等待它完成）
                Log.Information("正在启动主机...");
                var hostTask = host.StartAsync();

                // 等待几秒钟让MCP服务器启动
                Log.Information("等待5秒让MCP服务器启动...");
                await Task.Delay(5000);

                // 测试MCP服务器
                await TestMcpServer();

                // 停止主机
                Log.Information("正在停止主机...");
                await host.StopAsync();
                Log.Information("测试完成");
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "测试MCP时发生错误");
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }

        private static async Task TestMcpServer()
        {
            try
            {
                using var client = new HttpClient();
                var url = "http://localhost:33287/mcp/";

                Log.Information($"正在测试MCP服务器，URL: {url}");

                // 测试ping方法
                var pingRequest = new
                {
                    jsonrpc = "2.0",
                    id = "1",
                    method = "ping"
                };

                var json = JsonSerializer.Serialize(pingRequest);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                Log.Information("正在测试MCP服务器ping方法...");
                var response = await client.PostAsync(url, content);
                var responseContent = await response.Content.ReadAsStringAsync();

                Log.Information($"Ping响应状态: {response.StatusCode}");
                Log.Information($"Ping响应内容: {responseContent}");

                // 测试initialize方法
                var initializeRequest = new
                {
                    jsonrpc = "2.0",
                    id = "2",
                    method = "initialize",
                    @params = new
                    {
                        protocolVersion = "2024-08-08",
                        capabilities = new { },
                        clientInfo = new
                        {
                            name = "TestClient",
                            version = "1.0.0"
                        }
                    }
                };

                json = JsonSerializer.Serialize(initializeRequest);
                content = new StringContent(json, Encoding.UTF8, "application/json");

                Log.Information("正在测试MCP服务器initialize方法...");
                response = await client.PostAsync(url, content);
                responseContent = await response.Content.ReadAsStringAsync();

                Log.Information($"Initialize响应状态: {response.StatusCode}");
                Log.Information($"Initialize响应内容: {responseContent}");
            }
            catch (Exception ex)
            {
                Log.Error(ex, "测试MCP服务器时发生错误");
            }
        }
    }
}