using WeChatCleaner.Contracts.Models;

namespace WeChatCleaner.Contracts.Services
{
    /// <summary>
    /// 清理服务接口
    /// </summary>
    public interface ICleanerService
    {
        /// <summary>
        /// 执行清理操作
        /// </summary>
        /// <param name="config">清理配置</param>
        /// <param name="progress">进度报告器</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>清理状态</returns>
        Task<CleanerStatus> ExecuteCleanupAsync(
            CleanerConfiguration config,
            IProgress<CleanerStatus> progress,
            CancellationToken cancellationToken = default);
            
        /// <summary>
        /// 清理日志文件
        /// </summary>
        /// <param name="logDirectory">日志文件目录</param>
        /// <param name="maxLogSizeInMB">最大日志文件大小(MB)</param>
        /// <param name="cancellationToken">取消令牌</param>
        Task CleanLogFilesAsync(
            string logDirectory, 
            long maxLogSizeInMB, 
            CancellationToken cancellationToken = default);
    }
}