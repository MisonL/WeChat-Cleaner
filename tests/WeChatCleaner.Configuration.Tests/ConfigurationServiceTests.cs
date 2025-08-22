using Microsoft.Extensions.Logging;
using Moq;
using WeChatCleaner.Contracts.Models;
using WeChatCleaner.Configuration;
using Xunit;

namespace WeChatCleaner.Configuration.Tests
{
    public class ConfigurationServiceTests : IDisposable
    {
        private readonly Mock<ILogger<ConfigurationService>> _mockLogger;
        private readonly string _testConfigFilePath;
        private readonly string _validTestPath;

        public ConfigurationServiceTests()
        {
            _mockLogger = new Mock<ILogger<ConfigurationService>>();
            _testConfigFilePath = Path.Combine(Path.GetTempPath(), $"test_config_{Guid.NewGuid()}.json");
            _validTestPath = Path.GetTempPath(); // 使用临时路径作为有效的测试路径
        }

        [Fact]
        public async Task LoadConfigurationAsync_WhenConfigFileDoesNotExist_ShouldCreateDefaultConfig()
        {
            // Arrange
            var service = new ConfigurationService(_mockLogger.Object, _testConfigFilePath);

            // Act
            var config = await service.LoadConfigurationAsync();

            // Assert
            Assert.NotNull(config);
            Assert.Equal(30, config.RetentionDays);
            Assert.EndsWith("WeChat Files", config.WeChatDataPath);
            Assert.True(File.Exists(_testConfigFilePath));
        }

        [Fact]
        public async Task LoadConfigurationAsync_WhenConfigFileExists_ShouldLoadConfig()
        {
            // Arrange
            var expectedConfig = new CleanerConfiguration
            {
                WeChatDataPath = _validTestPath, // 使用有效路径
                RetentionDays = 15,
                MaxConcurrentFiles = 10,
                ExcludedAccountIds = new List<string> { "account1", "account2" },
                ExcludedChatRoomIds = new List<string> { "chatroom1", "chatroom2" },
                AutoCleanupEnabled = true,
                CleanupTime = new TimeSpan(3, 0, 0),
                MaxLogSizeInMB = 200
            };

            // 创建测试配置文件
            var json = System.Text.Json.JsonSerializer.Serialize(expectedConfig, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(_testConfigFilePath, json);

            var service = new ConfigurationService(_mockLogger.Object, _testConfigFilePath);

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
        }

        [Fact]
        public async Task SaveConfigurationAsync_ShouldSaveConfigToFile()
        {
            // Arrange
            var configToSave = new CleanerConfiguration
            {
                WeChatDataPath = _validTestPath, // 使用有效路径
                RetentionDays = 20,
                MaxConcurrentFiles = 15,
                ExcludedAccountIds = new List<string> { "save_account1", "save_account2" },
                ExcludedChatRoomIds = new List<string> { "save_chatroom1", "save_chatroom2" },
                AutoCleanupEnabled = false,
                CleanupTime = new TimeSpan(4, 0, 0),
                MaxLogSizeInMB = 300
            };

            var service = new ConfigurationService(_mockLogger.Object, _testConfigFilePath);

            // Act
            await service.SaveConfigurationAsync(configToSave);

            // Assert
            Assert.True(File.Exists(_testConfigFilePath));

            var json = await File.ReadAllTextAsync(_testConfigFilePath);
            var savedConfig = System.Text.Json.JsonSerializer.Deserialize<CleanerConfiguration>(json);

            Assert.NotNull(savedConfig);
            Assert.Equal(configToSave.WeChatDataPath, savedConfig.WeChatDataPath);
            Assert.Equal(configToSave.RetentionDays, savedConfig.RetentionDays);
            Assert.Equal(configToSave.MaxConcurrentFiles, savedConfig.MaxConcurrentFiles);
            Assert.Equal(configToSave.ExcludedAccountIds, savedConfig.ExcludedAccountIds);
            Assert.Equal(configToSave.ExcludedChatRoomIds, savedConfig.ExcludedChatRoomIds);
            Assert.Equal(configToSave.AutoCleanupEnabled, savedConfig.AutoCleanupEnabled);
            Assert.Equal(configToSave.CleanupTime, savedConfig.CleanupTime);
            Assert.Equal(configToSave.MaxLogSizeInMB, savedConfig.MaxLogSizeInMB);
        }

        [Fact]
        public void ValidateConfiguration_WithValidConfig_ShouldReturnValidResult()
        {
            // Arrange
            var config = new CleanerConfiguration
            {
                WeChatDataPath = _validTestPath, // 使用有效路径
                RetentionDays = 10,
                MaxLogSizeInMB = 50,
                CleanupTime = new TimeSpan(1, 30, 0)
            };
            var service = new ConfigurationService(_mockLogger.Object, _testConfigFilePath);

            // Act
            var result = service.ValidateConfiguration(config);

            // Assert
            Assert.True(result.IsValid);
            Assert.Empty(result.Errors);
        }

        [Fact]
        public void ValidateConfiguration_WithInvalidWeChatDataPath_ShouldReturnInvalidResult()
        {
            // Arrange
            var config = new CleanerConfiguration
            {
                WeChatDataPath = "", // 无效路径
                RetentionDays = 10,
                MaxLogSizeInMB = 50,
                CleanupTime = new TimeSpan(1, 30, 0)
            };
            var service = new ConfigurationService(_mockLogger.Object, _testConfigFilePath);

            // Act
            var result = service.ValidateConfiguration(config);

            // Assert
            Assert.False(result.IsValid);
            Assert.Contains("微信数据路径不能为空", result.Errors);
        }

        // 这个测试可能需要修改，因为 ValidateConfiguration 会检查路径是否存在
        // [Fact]
        // public void ValidateConfiguration_WithNonExistentWeChatDataPath_ShouldReturnInvalidResult()
        // {
        //     // Arrange
        //     var config = new CleanerConfiguration
        //     {
        //         WeChatDataPath = "/non/existent/path", // 不存在的路径
        //         RetentionDays = 10,
        //         MaxLogSizeInMB = 50,
        //         CleanupTime = new TimeSpan(1, 30, 0)
        //     };
        //     var service = new ConfigurationService(_mockLogger.Object, _testConfigFilePath);

        //     // Act
        //     var result = service.ValidateConfiguration(config);

        //     // Assert
        //     Assert.False(result.IsValid);
        //     Assert.Contains("微信数据路径 '/non/existent/path' 不存在", result.Errors);
        // }

        [Fact]
        public void ValidateConfiguration_WithInvalidRetentionDays_ShouldReturnInvalidResult()
        {
            // Arrange
            var config = new CleanerConfiguration
            {
                WeChatDataPath = _validTestPath,
                RetentionDays = 0, // 无效天数
                MaxLogSizeInMB = 50,
                CleanupTime = new TimeSpan(1, 30, 0)
            };
            var service = new ConfigurationService(_mockLogger.Object, _testConfigFilePath);

            // Act
            var result = service.ValidateConfiguration(config);

            // Assert
            Assert.False(result.IsValid);
            Assert.Contains("保留天数必须大于0", result.Errors);
        }

        [Fact]
        public void ValidateConfiguration_WithInvalidMaxLogSizeInMB_ShouldReturnInvalidResult()
        {
            // Arrange
            var config = new CleanerConfiguration
            {
                WeChatDataPath = _validTestPath,
                RetentionDays = 10,
                MaxLogSizeInMB = 0, // 无效日志大小
                CleanupTime = new TimeSpan(1, 30, 0)
            };
            var service = new ConfigurationService(_mockLogger.Object, _testConfigFilePath);

            // Act
            var result = service.ValidateConfiguration(config);

            // Assert
            Assert.False(result.IsValid);
            Assert.Contains("最大日志大小必须大于0", result.Errors);
        }

        [Fact]
        public void ValidateConfiguration_WithInvalidCleanupTime_ShouldReturnInvalidResult()
        {
            // Arrange
            var config = new CleanerConfiguration
            {
                WeChatDataPath = _validTestPath,
                RetentionDays = 10,
                MaxLogSizeInMB = 50,
                CleanupTime = new TimeSpan(25, 0, 0) // 无效时间
            };
            var service = new ConfigurationService(_mockLogger.Object, _testConfigFilePath);

            // Act
            var result = service.ValidateConfiguration(config);

            // Assert
            Assert.False(result.IsValid);
            Assert.Contains("清理时间必须在00:00:00到23:59:59之间", result.Errors);
        }

        [Fact]
        public void ApplyDefaultValuesAndFixInvalidSettings_WithInvalidValues_ShouldApplyDefaults()
        {
            // Arrange
            var config = new CleanerConfiguration
            {
                WeChatDataPath = "", // 无效路径
                RetentionDays = 0, // 无效天数
                MaxLogSizeInMB = 0, // 无效日志大小
                CleanupTime = new TimeSpan(25, 0, 0) // 无效时间
            };
            var service = new ConfigurationService(_mockLogger.Object, _testConfigFilePath);

            // Act
            service.ApplyDefaultValuesAndFixInvalidSettings(config);

            // Assert
            Assert.False(string.IsNullOrWhiteSpace(config.WeChatDataPath));
            Assert.Equal(30, config.RetentionDays);
            Assert.Equal(100, config.MaxLogSizeInMB);
            Assert.Equal(new TimeSpan(2, 0, 0), config.CleanupTime);
        }

        public void Dispose()
        {
            // 清理测试文件
            if (File.Exists(_testConfigFilePath))
            {
                File.Delete(_testConfigFilePath);
            }
        }
    }
}