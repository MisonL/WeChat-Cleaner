using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Moq;
using WeChatCleaner.Configuration;
using WeChatCleaner.Contracts.Models;
using WeChatCleaner.Contracts.Services;
using Xunit;

namespace WeChatCleaner.Configuration.Tests
{
    public class ConfigurationTests
    {
        private readonly Mock<ILogger<ConfigurationService>> _mockLogger;
        private readonly string _testConfigPath;

        public ConfigurationTests()
        {
            _mockLogger = new Mock<ILogger<ConfigurationService>>();
            _testConfigPath = Path.GetTempFileName();
        }

        [Fact]
        public async Task LoadConfigurationAsync_WhenConfigFileDoesNotExist_CreatesDefaultConfig()
        {
            // Arrange
            // 确保文件不存在
            if (File.Exists(_testConfigPath))
            {
                File.Delete(_testConfigPath);
            }

            var service = new ConfigurationService(_mockLogger.Object, _testConfigPath);

            // Act
            var config = await service.LoadConfigurationAsync();

            // Assert
            Assert.NotNull(config);
            Assert.NotEmpty(config.WeChatDataPath);
            Assert.Equal(30, config.RetentionDays);
            Assert.NotNull(config.ExcludedAccountIds);
            Assert.NotNull(config.IncludedAccountIds);
            Assert.NotNull(config.ExcludedChatRoomIds);
            Assert.NotNull(config.IncludedChatRoomIds);
        }

        [Fact]
        public async Task LoadConfigurationAsync_WhenConfigFileExists_LoadsConfig()
        {
            // Arrange
            var expectedConfig = new CleanerConfiguration
            {
                WeChatDataPath = @"C:\Test\WeChat Files",
                RetentionDays = 60,
                MaxConcurrentFiles = 10,
                ExcludedAccountIds = new() { "account1", "account2" },
                // 移除IncludedAccountIds以避免冲突
                ExcludedChatRoomIds = new() { "chatroom1", "chatroom2" },
                // 移除IncludedChatRoomIds以避免冲突
                AutoCleanupEnabled = true,
                CleanupTime = new TimeSpan(3, 0, 0),
                MaxLogSizeInMB = 200,
                SystemCleanupEnabled = true
            };

            var json = System.Text.Json.JsonSerializer.Serialize(expectedConfig, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(_testConfigPath, json);

            var service = new ConfigurationService(_mockLogger.Object, _testConfigPath);

            // Act
            var config = await service.LoadConfigurationAsync();

            // Assert
            Assert.NotNull(config);
            Assert.Equal(expectedConfig.WeChatDataPath, config.WeChatDataPath);
            Assert.Equal(expectedConfig.RetentionDays, config.RetentionDays);
            Assert.Equal(expectedConfig.MaxConcurrentFiles, config.MaxConcurrentFiles);
            Assert.Equal(expectedConfig.ExcludedAccountIds, config.ExcludedAccountIds);
            Assert.Equal(expectedConfig.ExcludedChatRoomIds, config.ExcludedChatRoomIds);
            Assert.Equal(expectedConfig.AutoCleanupEnabled, config.AutoCleanupEnabled);
            Assert.Equal(expectedConfig.CleanupTime, config.CleanupTime);
            Assert.Equal(expectedConfig.MaxLogSizeInMB, config.MaxLogSizeInMB);
            Assert.Equal(expectedConfig.SystemCleanupEnabled, config.SystemCleanupEnabled);
        }

        [Fact]
        public async Task SaveConfigurationAsync_SavesConfigToFile()
        {
            // Arrange
            var config = new CleanerConfiguration
            {
                WeChatDataPath = @"C:\Test\WeChat Files",
                RetentionDays = 45,
                MaxConcurrentFiles = 8,
                ExcludedAccountIds = new() { "account1" },
                // 移除IncludedAccountIds以避免冲突
                ExcludedChatRoomIds = new() { "chatroom1" },
                // 移除IncludedChatRoomIds以避免冲突
                AutoCleanupEnabled = false,
                CleanupTime = new TimeSpan(1, 30, 0),
                MaxLogSizeInMB = 150,
                SystemCleanupEnabled = false
            };

            var service = new ConfigurationService(_mockLogger.Object, _testConfigPath);

            // Act
            await service.SaveConfigurationAsync(config);

            // Assert
            Assert.True(File.Exists(_testConfigPath));

            var json = await File.ReadAllTextAsync(_testConfigPath);
            var loadedConfig = System.Text.Json.JsonSerializer.Deserialize<CleanerConfiguration>(json);

            Assert.NotNull(loadedConfig);
            Assert.Equal(config.WeChatDataPath, loadedConfig.WeChatDataPath);
            Assert.Equal(config.RetentionDays, loadedConfig.RetentionDays);
            Assert.Equal(config.ExcludedAccountIds, loadedConfig.ExcludedAccountIds);
            Assert.Equal(config.ExcludedChatRoomIds, loadedConfig.ExcludedChatRoomIds);
        }

        [Fact]
        public void ValidateConfiguration_WithValidConfig_ReturnsValidResult()
        {
            // Arrange
            var config = new CleanerConfiguration
            {
                WeChatDataPath = @"C:\Test\WeChat Files",
                RetentionDays = 30,
                MaxLogSizeInMB = 100,
                CleanupTime = new TimeSpan(2, 0, 0)
            };

            var service = new ConfigurationService(_mockLogger.Object, _testConfigPath);

            // Act
            var result = service.ValidateConfiguration(config);

            // Assert
            Assert.True(result.IsValid);
            Assert.Empty(result.Errors);
        }

        [Fact]
        public void ValidateConfiguration_WithInvalidRetentionDays_ReturnsInvalidResult()
        {
            // Arrange
            var config = new CleanerConfiguration
            {
                WeChatDataPath = @"C:\Test\WeChat Files",
                RetentionDays = 0, // Invalid
                MaxLogSizeInMB = 100,
                CleanupTime = new TimeSpan(2, 0, 0)
            };

            var service = new ConfigurationService(_mockLogger.Object, _testConfigPath);

            // Act
            var result = service.ValidateConfiguration(config);

            // Assert
            Assert.False(result.IsValid);
            Assert.Contains("保留天数必须大于0", result.Errors);
        }

        [Fact]
        public void ValidateConfiguration_WithBothIncludeAndExcludeLists_ReturnsInvalidResult()
        {
            // Arrange
            var config = new CleanerConfiguration
            {
                WeChatDataPath = @"C:\Test\WeChat Files",
                RetentionDays = 30,
                MaxLogSizeInMB = 100,
                CleanupTime = new TimeSpan(2, 0, 0),
                ExcludedAccountIds = new() { "account1" },
                IncludedAccountIds = new() { "account2" }
            };

            var service = new ConfigurationService(_mockLogger.Object, _testConfigPath);

            // Act
            var result = service.ValidateConfiguration(config);

            // Assert
            Assert.False(result.IsValid);
            Assert.Contains("不能同时指定包含的账户列表和排除的账户列表", result.Errors);
        }

        [Fact]
        public void ApplyDefaultValuesAndFixInvalidSettings_FixesInvalidSettings()
        {
            // Arrange
            var config = new CleanerConfiguration
            {
                WeChatDataPath = "", // Invalid
                RetentionDays = 0, // Invalid
                MaxLogSizeInMB = 0, // Invalid
                CleanupTime = TimeSpan.FromDays(1), // Invalid
                ExcludedAccountIds = new() { "account1" },
                IncludedAccountIds = new() { "account2" } // Conflict with excluded
            };

            var service = new ConfigurationService(_mockLogger.Object, _testConfigPath);

            // Act
            service.ApplyDefaultValuesAndFixInvalidSettings(config);

            // Assert
            Assert.NotEmpty(config.WeChatDataPath);
            Assert.Equal(30, config.RetentionDays);
            Assert.Equal(100, config.MaxLogSizeInMB);
            Assert.Equal(new TimeSpan(2, 0, 0), config.CleanupTime);
            Assert.Empty(config.ExcludedAccountIds); // Should be cleared due to conflict
            Assert.NotEmpty(config.IncludedAccountIds); // Should be preserved
        }

        public void Dispose()
        {
            if (File.Exists(_testConfigPath))
            {
                File.Delete(_testConfigPath);
            }
        }
    }
}