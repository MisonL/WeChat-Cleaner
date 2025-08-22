using WeChatCleaner.Contracts.Models;

namespace WeChatCleaner.Contracts.Services
{
    /// <summary>
    /// 系统垃圾清理服务接口
    /// </summary>
    public interface ISystemCleanerService
    {
        /// <summary>
        /// 执行系统垃圾清理操作
        /// </summary>
        /// <param name="options">系统清理选项</param>
        /// <param name="progress">进度报告器</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>清理结果</returns>
        Task<SystemCleanResult> ExecuteSystemCleanupAsync(
            SystemCleanupOptions options,
            IProgress<SystemCleanProgress> progress,
            CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// 系统清理结果
    /// </summary>
    public class SystemCleanResult
    {
        /// <summary>
        /// 是否正在运行
        /// </summary>
        public bool IsRunning { get; set; }

        /// <summary>
        /// 清理的文件总数
        /// </summary>
        public long CleanedFilesCount { get; set; }

        /// <summary>
        /// 清理的总大小(字节)
        /// </summary>
        public long CleanedSizeBytes { get; set; }

        /// <summary>
        /// 当前操作
        /// </summary>
        public string CurrentOperation { get; set; } = string.Empty;

        /// <summary>
        /// 进度百分比
        /// </summary>
        public double ProgressPercentage { get; set; }
    }

    /// <summary>
    /// 系统清理进度
    /// </summary>
    public class SystemCleanProgress
    {
        /// <summary>
        /// 当前操作
        /// </summary>
        public string CurrentOperation { get; set; } = string.Empty;

        /// <summary>
        /// 进度百分比
        /// </summary>
        public double ProgressPercentage { get; set; }

        /// <summary>
        /// 已清理文件数
        /// </summary>
        public long CleanedFilesCount { get; set; }

        /// <summary>
        /// 已清理大小(字节)
        /// </summary>
        public long CleanedSizeBytes { get; set; }
    }
}