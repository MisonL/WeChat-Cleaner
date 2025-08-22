using Microsoft.Extensions.Logging;
using WeChatCleaner.Configuration;
using WeChatCleaner.Contracts.Services;
using WeChatCleaner.Service;
using WeChatCleaner.ServiceHost;
using System.Net;
using System.Text;
using System.Text.Json;

namespace WeChatCleaner.TestMcpSimple
{
    public class SimpleMcpTest
    {
        private readonly ILogger<SimpleMcpTest> _logger;
        private readonly McpServer _mcpServer;

        public SimpleMcpTest()
        {
            // 创建日志记录器
            var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
            _logger = loggerFactory.CreateLogger<SimpleMcpTest>();
            
            // 创建服务实例
            var configService = new ConfigurationService(loggerFactory.CreateLogger<ConfigurationService>());
            var systemCleanerService = new SystemCleanerService(
                loggerFactory.CreateLogger<SystemCleanerService>());
            var cleanerService = new CleanerService(
                loggerFactory.CreateLogger<CleanerService>(),
                systemCleanerService);
            
            // 创建MCP服务器
            _mcpServer = new McpServer(
                loggerFactory.CreateLogger<McpServer>(),
                cleanerService,
                configService,
                systemCleanerService);
        }

        public async Task RunTestAsync()
        {
            try
            {
                _logger.LogInformation("开始测试MCP服务器...");
                
                // 启动MCP服务器
                _logger.LogInformation("启动MCP服务器...");
                await _mcpServer.StartAsync(CancellationToken.None);
                
                _logger.LogInformation("MCP服务器启动完成，等待5秒...");
                await Task.Delay(5000);
                
                // 测试HTTP连接
                _logger.LogInformation("测试HTTP连接...");
                await TestHttpConnection();
                
                _logger.LogInformation("测试完成");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "测试过程中发生错误");
            }
        }

        private async Task TestHttpConnection()
        {
            try
            {
                using var client = new HttpClient();
                var url = "http://localhost:33287/mcp/";
                
                // 测试ping方法
                _logger.LogInformation($"向 {url} 发送ping请求...");
                var pingRequest = new
                {
                    jsonrpc = "2.0",
                    id = "1",
                    method = "ping"
                };
                
                var json = JsonSerializer.Serialize(pingRequest);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                
                var response = await client.PostAsync(url, content);
                var responseContent = await response.Content.ReadAsStringAsync();
                
                _logger.LogInformation($"Ping响应状态: {response.StatusCode}");
                _logger.LogInformation($"Ping响应内容: {responseContent}");
                
                // 测试initialize方法
                _logger.LogInformation($"向 {url} 发送initialize请求...");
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
                
                response = await client.PostAsync(url, content);
                responseContent = await response.Content.ReadAsStringAsync();
                
                _logger.LogInformation($"Initialize响应状态: {response.StatusCode}");
                _logger.LogInformation($"Initialize响应内容: {responseContent}");
                
                // 测试listTools方法
                _logger.LogInformation($"向 {url} 发送listTools请求...");
                var listToolsRequest = new
                {
                    jsonrpc = "2.0",
                    id = "3",
                    method = "listTools"
                };
                
                json = JsonSerializer.Serialize(listToolsRequest);
                content = new StringContent(json, Encoding.UTF8, "application/json");
                
                response = await client.PostAsync(url, content);
                responseContent = await response.Content.ReadAsStringAsync();
                
                _logger.LogInformation($"ListTools响应状态: {response.StatusCode}");
                _logger.LogInformation($"ListTools响应内容: {responseContent}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "HTTP连接测试失败");
            }
        }
    }

    public class Program
    {
        public static async Task Main(string[] args)
        {
            var test = new SimpleMcpTest();
            await test.RunTestAsync();
        }
    }
}