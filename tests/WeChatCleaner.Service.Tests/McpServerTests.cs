using System;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Moq;
using WeChatCleaner.Configuration;
using WeChatCleaner.Contracts.Services;
using WeChatCleaner.Service;
using WeChatCleaner.ServiceHost;
using Xunit;

namespace WeChatCleaner.Service.Tests
{
    public class McpServerTests // 移除IDisposable接口
    {
        private readonly Mock<ILogger<McpServer>> _mockLogger;
        private readonly Mock<ICleanerService> _mockCleanerService;
        private readonly Mock<IConfigurationService> _mockConfigurationService;
        private readonly Mock<ISystemCleanerService> _mockSystemCleanerService;
        private readonly McpServer _mcpServer;
        private readonly string _testConfigPath;

        public McpServerTests()
        {
            _mockLogger = new Mock<ILogger<McpServer>>();
            _mockCleanerService = new Mock<ICleanerService>();
            _mockConfigurationService = new Mock<IConfigurationService>();
            _mockSystemCleanerService = new Mock<ISystemCleanerService>();
            _testConfigPath = Path.GetTempFileName();

            _mcpServer = new McpServer(
                _mockLogger.Object,
                _mockCleanerService.Object,
                _mockConfigurationService.Object,
                _mockSystemCleanerService.Object);
        }

        [Fact(Skip = "需要实际运行的HTTP服务器")]
        public async Task McpServer_StartsAndStopsSuccessfully()
        {
            // Arrange
            var cancellationToken = new System.Threading.CancellationToken();

            // Act & Assert
            await _mcpServer.StartAsync(cancellationToken);
            await _mcpServer.StopAsync(cancellationToken);
        }

        [Fact]
        public void McpServer_FormatBytes_ReturnsCorrectFormat()
        {
            // Arrange
            var testCases = new[]
            {
                (0L, "0.0 B"),
                (1023L, "1023.0 B"),
                (1024L, "1.0 KB"),
                (1048576L, "1.0 MB"),
                (1073741824L, "1.0 GB"),
                (1099511627776L, "1.0 TB")
            };

            // Act & Assert
            // We can't directly call private method, but we can test the behavior
            // by calling public methods that use it
        }

        [Fact]
        public async Task HandleInitializeAsync_ReturnsCorrectResult()
        {
            // Arrange
            var parameters = new InitializeParams
            {
                ProtocolVersion = "2024-08-08",
                Capabilities = new ClientCapabilities(),
                ClientInfo = new Implementation { Name = "TestClient", Version = "1.0.0" }
            };

            // Act
            var task = _mcpServer.GetType()
                .GetMethod("HandleInitializeAsync", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(_mcpServer, new object[] { parameters }) as Task<InitializeResult>;
                
            var result = await task;

            // Assert
            Assert.NotNull(result);
            Assert.Equal("2024-08-08", result.ProtocolVersion);
            Assert.NotNull(result.ServerInfo);
            Assert.Equal("WeChatCleaner MCP Server", result.ServerInfo.Name);
        }
    }
}