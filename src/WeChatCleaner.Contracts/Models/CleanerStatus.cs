namespace WeChatCleaner.Contracts.Models
{
    /// <summary>
    /// 清理器状态模型
    /// </summary>
    public class CleanerStatus
    {
        /// <summary>
        /// 是否正在运行
        /// </summary>
        public bool IsRunning { get; set; }

        /// <summary>
        /// 已处理的账户数
        /// </summary>
        public int ProcessedAccounts { get; set; }

        /// <summary>
        /// 总账户数
        /// </summary>
        public int TotalAccounts { get; set; }

        /// <summary>
        /// 已清理的文件数
        /// </summary>
        public long CleanedFilesCount { get; set; }

        /// <summary>
        /// 已清理的大小(字节)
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
}