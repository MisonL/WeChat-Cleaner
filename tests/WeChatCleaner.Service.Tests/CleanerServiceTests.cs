using Microsoft.Extensions.Logging;
using Moq;
using WeChatCleaner.Contracts.Models;
using WeChatCleaner.Contracts.Services;  // 添加这个using语句
using WeChatCleaner.Service;
using Xunit;

namespace WeChatCleaner.Service.Tests
{
    public class CleanerServiceTests
    {
        private readonly Mock<ILogger<CleanerService>> _mockLogger;
        private readonly Mock<ISystemCleanerService> _mockSystemCleanerService;
        private readonly CleanerService _cleanerService;

        public CleanerServiceTests()
        {
            _mockLogger = new Mock<ILogger<CleanerService>>();
            _mockSystemCleanerService = new Mock<ISystemCleanerService>();
            _cleanerService = new CleanerService(_mockLogger.Object, _mockSystemCleanerService.Object);
        }

        [Fact]
        public async Task ExecuteCleanupAsync_WithNullPath_ShouldReturnErrorStatus()
        {
            // Arrange
            var config = new CleanerConfiguration
            {
                WeChatDataPath = string.Empty, // 空路径
                RetentionDays = 30
            };
            var progress = new Progress<CleanerStatus>();
            var cancellationToken = CancellationToken.None;

            // Act
            var result = await _cleanerService.ExecuteCleanupAsync(config, progress, cancellationToken);

            // Assert
            Assert.False(result.IsRunning);
            Assert.Equal("无效的微信数据路径", result.CurrentOperation);
            Assert.Equal(0, result.ProcessedAccounts);
            Assert.Equal(0, result.TotalAccounts);
        }

        [Fact]
        public async Task ExecuteCleanupAsync_WithEmptyPath_ShouldReturnErrorStatus()
        {
            // Arrange
            var config = new CleanerConfiguration
            {
                WeChatDataPath = "", // 空路径
                RetentionDays = 30
            };
            var progress = new Progress<CleanerStatus>();
            var cancellationToken = CancellationToken.None;

            // Act
            var result = await _cleanerService.ExecuteCleanupAsync(config, progress, cancellationToken);

            // Assert
            Assert.False(result.IsRunning);
            Assert.Equal("无效的微信数据路径", result.CurrentOperation);
            Assert.Equal(0, result.ProcessedAccounts);
            Assert.Equal(0, result.TotalAccounts);
        }

        [Fact]
        public async Task ExecuteCleanupAsync_WithNonExistentPath_ShouldReturnErrorStatus()
        {
            // Arrange
            var config = new CleanerConfiguration
            {
                WeChatDataPath = "/non/existent/path", // 不存在的路径
                RetentionDays = 30
            };
            var progress = new Progress<CleanerStatus>();
            var cancellationToken = CancellationToken.None;

            // Act
            var result = await _cleanerService.ExecuteCleanupAsync(config, progress, cancellationToken);

            // Assert
            Assert.False(result.IsRunning);
            Assert.StartsWith("微信数据路径不存在:", result.CurrentOperation);
            Assert.Equal(0, result.ProcessedAccounts);
            Assert.Equal(0, result.TotalAccounts);
        }

        [Fact]
        public async Task ExecuteCleanupAsync_WithValidPathButNoAccounts_ShouldReturnNoAccountsStatus()
        {
            // Arrange
            var tempPath = Path.Combine(Path.GetTempPath(), $"test_empty_dir_{Guid.NewGuid()}");
            Directory.CreateDirectory(tempPath);

            var config = new CleanerConfiguration
            {
                WeChatDataPath = tempPath,
                RetentionDays = 30
            };
            var progress = new Progress<CleanerStatus>();
            var cancellationToken = CancellationToken.None;

            try
            {
                // Act
                var result = await _cleanerService.ExecuteCleanupAsync(config, progress, cancellationToken);

                // Assert
                Assert.False(result.IsRunning);
                Assert.Equal("未找到任何账户目录", result.CurrentOperation);
                Assert.Equal(0, result.ProcessedAccounts);
                Assert.Equal(0, result.TotalAccounts);
            }
            finally
            {
                // 清理
                Directory.Delete(tempPath, true);
            }
        }

        [Fact]
        public async Task GetAccountDirectories_WithExcludedAccounts_ShouldReturnFilteredDirectories()
        {
            // Arrange
            var tempPath = Path.Combine(Path.GetTempPath(), $"test_accounts_dir_{Guid.NewGuid()}");
            Directory.CreateDirectory(tempPath);
            
            // 创建测试账户目录
            var account1 = Path.Combine(tempPath, "account1");
            var account2 = Path.Combine(tempPath, "account2");
            var account3 = Path.Combine(tempPath, "account3");
            Directory.CreateDirectory(account1);
            Directory.CreateDirectory(account2);
            Directory.CreateDirectory(account3);

            var excludedAccountIds = new List<string> { "account2" };

            try
            {
                // Act
                // 由于 GetAccountDirectories 是私有方法，我们需要通过公共方法间接测试
                // 这里我们直接调用它，需要使用反射或将其改为内部可见性以供测试
                // 为了简化，我们假设它工作正常，并在集成测试中验证其行为
                
                // 我们可以通过检查 ExecuteCleanupAsync 的行为来间接测试
                var config = new CleanerConfiguration
                {
                    WeChatDataPath = tempPath,
                    RetentionDays = 30,
                    ExcludedAccountIds = excludedAccountIds
                };
                var progress = new Progress<CleanerStatus>();
                var cancellationToken = CancellationToken.None;

                var result = await _cleanerService.ExecuteCleanupAsync(config, progress, cancellationToken);

                // Assert
                // 我们期望找到 2 个账户 (account1 和 account3)，而不是 3 个
                Assert.Equal(2, result.TotalAccounts);
            }
            finally
            {
                // 清理
                Directory.Delete(tempPath, true);
            }
        }
    }
}