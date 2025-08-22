using Microsoft.Extensions.Logging;
using System.Text.Json;
using WeChatCleaner.Contracts.Models;
using WeChatCleaner.Contracts.Services;

namespace WeChatCleaner.Configuration
{
    /// <summary>
    /// 配置服务实现
    /// </summary>
    public class ConfigurationService : IConfigurationService
    {
        private readonly string _configFilePath;
        private readonly ILogger<ConfigurationService> _logger;

        public ConfigurationService(ILogger<ConfigurationService> logger, string configFilePath = "cleaner_config.json")
        {
            _logger = logger;
            _configFilePath = configFilePath;
        }

        public async Task<CleanerConfiguration> LoadConfigurationAsync()
        {
            try
            {
                if (!File.Exists(_configFilePath))
                {
                    _logger.LogInformation("配置文件不存在，创建默认配置");
                    var defaultConfig = new CleanerConfiguration();
                    ApplyDefaultValuesAndFixInvalidSettings(defaultConfig);
                    await SaveConfigurationAsync(defaultConfig);
                    return defaultConfig;
                }

                var json = await File.ReadAllTextAsync(_configFilePath);
                var config = JsonSerializer.Deserialize<CleanerConfiguration>(json) ?? new CleanerConfiguration();
                
                // 加载后应用默认值并修复无效设置
                ApplyDefaultValuesAndFixInvalidSettings(config);
                
                return config;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "加载配置文件时出错: {ConfigFilePath}", _configFilePath);
                throw;
            }
        }

        public async Task SaveConfigurationAsync(CleanerConfiguration config)
        {
            try
            {
                // 保存前验证配置
                var validationResult = ValidateConfiguration(config);
                if (!validationResult.IsValid)
                {
                    throw new InvalidOperationException($"无效的配置: {string.Join("; ", validationResult.Errors)}");
                }

                var json = JsonSerializer.Serialize(config, new JsonSerializerOptions 
                { 
                    WriteIndented = true
                });
                await File.WriteAllTextAsync(_configFilePath, json);
                _logger.LogInformation("配置已成功保存到: {ConfigFilePath}", _configFilePath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "保存配置文件时出错: {ConfigFilePath}", _configFilePath);
                throw;
            }
        }

        public ValidationResult ValidateConfiguration(CleanerConfiguration config)
        {
            var result = new ValidationResult();
            
            // 验证微信数据路径
            if (string.IsNullOrWhiteSpace(config.WeChatDataPath))
            {
                result.IsValid = false;
                result.Errors.Add("微信数据路径不能为空");
            }
            // 注意: 我们不在此处验证路径是否存在，因为配置文件可能在创建时指向一个尚不存在的路径
            // else if (config.WeChatDataPath != null && !Directory.Exists(config.WeChatDataPath))
            // {
            //     result.IsValid = false;
            //     result.Errors.Add($"微信数据路径 '{config.WeChatDataPath}' 不存在");
            // }
            
            // 验证保留天数
            if (config.RetentionDays < 1)
            {
                result.IsValid = false;
                result.Errors.Add("保留天数必须大于0");
            }
            
            // 验证最大日志大小
            if (config.MaxLogSizeInMB < 1)
            {
                result.IsValid = false;
                result.Errors.Add("最大日志大小必须大于0");
            }
            
            // 验证清理时间
            if (config.CleanupTime < TimeSpan.Zero || config.CleanupTime >= TimeSpan.FromDays(1))
            {
                result.IsValid = false;
                result.Errors.Add("清理时间必须在00:00:00到23:59:59之间");
            }
            
            // 验证包含列表和排除列表不能同时使用
            if (config.IncludedAccountIds != null && config.IncludedAccountIds.Any() && 
                config.ExcludedAccountIds != null && config.ExcludedAccountIds.Any())
            {
                result.IsValid = false;
                result.Errors.Add("不能同时指定包含的账户列表和排除的账户列表");
            }
            
            if (config.IncludedChatRoomIds != null && config.IncludedChatRoomIds.Any() && 
                config.ExcludedChatRoomIds != null && config.ExcludedChatRoomIds.Any())
            {
                result.IsValid = false;
                result.Errors.Add("不能同时指定包含的聊天室列表和排除的聊天室列表");
            }
            
            return result;
        }

        public void ApplyDefaultValuesAndFixInvalidSettings(CleanerConfiguration config)
        {
            // 为缺失或无效的设置应用默认值
            if (string.IsNullOrWhiteSpace(config.WeChatDataPath))
            {
                // 使用Windows默认路径
                config.WeChatDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Documents", "WeChat Files");
                _logger.LogInformation("微信数据路径设置为默认值: {WeChatDataPath}", config.WeChatDataPath);
            }
            
            if (config.RetentionDays <= 0)
            {
                config.RetentionDays = 30;
                _logger.LogInformation("保留天数设置为默认值: {RetentionDays}", config.RetentionDays);
            }
            
            if (config.MaxLogSizeInMB <= 0)
            {
                config.MaxLogSizeInMB = 100;
                _logger.LogInformation("最大日志大小设置为默认值: {MaxLogSizeInMB}", config.MaxLogSizeInMB);
            }
            
            if (config.CleanupTime < TimeSpan.Zero || config.CleanupTime >= TimeSpan.FromDays(1))
            {
                config.CleanupTime = new TimeSpan(2, 0, 0); // 凌晨2点
                _logger.LogInformation("清理时间设置为默认值: {CleanupTime}", config.CleanupTime);
            }
            
            // 如果为空则初始化账户ID和聊天室ID列表
            if (config.ExcludedAccountIds == null)
            {
                config.ExcludedAccountIds = new List<string>();
                _logger.LogInformation("排除的账户ID初始化为空列表");
            }
            
            if (config.IncludedAccountIds == null)
            {
                config.IncludedAccountIds = new List<string>();
                _logger.LogInformation("包含的账户ID初始化为空列表");
            }
            
            if (config.ExcludedChatRoomIds == null)
            {
                config.ExcludedChatRoomIds = new List<string>();
                _logger.LogInformation("排除的聊天室ID初始化为空列表");
            }
            
            if (config.IncludedChatRoomIds == null)
            {
                config.IncludedChatRoomIds = new List<string>();
                _logger.LogInformation("包含的聊天室ID初始化为空列表");
            }
            
            // 修复包含列表和排除列表冲突的问题
            if (config.IncludedAccountIds.Any() && config.ExcludedAccountIds.Any())
            {
                _logger.LogWarning("同时指定了包含的账户列表和排除的账户列表，将清除排除列表");
                config.ExcludedAccountIds.Clear();
            }
            
            if (config.IncludedChatRoomIds.Any() && config.ExcludedChatRoomIds.Any())
            {
                _logger.LogWarning("同时指定了包含的聊天室列表和排除的聊天室列表，将清除排除列表");
                config.ExcludedChatRoomIds.Clear();
            }
            
            // MCP Server配置默认值
            if (config.McpServer == null)
            {
                config.McpServer = new McpServerOptions();
                _logger.LogInformation("MCP Server配置初始化为默认值");
            }
            else
            {
                if (config.McpServer.Port <= 0 || config.McpServer.Port >= 65536)
                {
                    config.McpServer.Port = 33287;
                    _logger.LogInformation("MCP Server端口设置为默认值: {McpPort}", config.McpServer.Port);
                }
            // MCP Server配置默认值
            if (config.McpServer == null)
            {
                config.McpServer = new McpServerOptions();
                _logger.LogInformation("MCP Server配置初始化为默认值");
            }
            else
            {
                if (config.McpServer.Port <= 0 || config.McpServer.Port >= 65536)
                {
                    config.McpServer.Port = 33287;
                    _logger.LogInformation("MCP Server端口设置为默认值: {McpPort}", config.McpServer.Port);
                }
            }
        }
    }
}
}