using WeChatCleaner.Contracts.Models;

namespace WeChatCleaner.Contracts.Services
{
    /// <summary>
    /// 配置服务接口
    /// </summary>
    public interface IConfigurationService
    {
        /// <summary>
        /// 加载配置
        /// </summary>
        /// <returns>清理器配置</returns>
        Task<CleanerConfiguration> LoadConfigurationAsync();

        /// <summary>
        /// 保存配置
        /// </summary>
        /// <param name="config">清理器配置</param>
        Task SaveConfigurationAsync(CleanerConfiguration config);

        /// <summary>
        /// 验证配置
        /// </summary>
        /// <param name="config">清理器配置</param>
        /// <returns>验证结果</returns>
        ValidationResult ValidateConfiguration(CleanerConfiguration config);

        /// <summary>
        /// 应用默认值并修复无效设置
        /// </summary>
        /// <param name="config">清理器配置</param>
        void ApplyDefaultValuesAndFixInvalidSettings(CleanerConfiguration config);
    }
}