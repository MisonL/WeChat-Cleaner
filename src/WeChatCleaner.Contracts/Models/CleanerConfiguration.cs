namespace WeChatCleaner.Contracts.Models
{
    /// <summary>
    /// 清理器配置模型
    /// </summary>
    public class CleanerConfiguration
    {
        /// <summary>
        /// 微信数据路径
        /// </summary>
        public string WeChatDataPath { get; set; } = string.Empty;

        /// <summary>
        /// 保留天数
        /// </summary>
        public int RetentionDays { get; set; } = 30;

        /// <summary>
        /// 最大并发文件数
        /// </summary>
        public int MaxConcurrentFiles { get; set; } = 5;

        /// <summary>
        /// 排除的账户ID列表
        /// </summary>
        public List<string> ExcludedAccountIds { get; set; } = new List<string>();

        /// <summary>
        /// 包含的账户ID列表（如果指定，则只清理这些账户）
        /// </summary>
        public List<string> IncludedAccountIds { get; set; } = new List<string>();

        /// <summary>
        /// 排除的聊天室ID列表
        /// </summary>
        public List<string> ExcludedChatRoomIds { get; set; } = new List<string>();

        /// <summary>
        /// 包含的聊天室ID列表（如果指定，则只清理这些聊天室）
        /// </summary>
        public List<string> IncludedChatRoomIds { get; set; } = new List<string>();

        /// <summary>
        /// 是否启用自动清理
        /// </summary>
        public bool AutoCleanupEnabled { get; set; } = false;

        /// <summary>
        /// 清理时间
        /// </summary>
        public TimeSpan CleanupTime { get; set; } = new TimeSpan(2, 0, 0); // 2:00 AM

        /// <summary>
        /// 最大日志大小(MB)
        /// </summary>
        public long MaxLogSizeInMB { get; set; } = 100;

        /// <summary>
        /// 是否启用系统垃圾清理
        /// </summary>
        public bool SystemCleanupEnabled { get; set; } = false;

        /// <summary>
        /// 系统垃圾清理选项
        /// </summary>
        public SystemCleanupOptions SystemCleanupOptions { get; set; } = new SystemCleanupOptions();

        /// <summary>
        /// MCP Server配置
        /// </summary>
        public McpServerOptions McpServer { get; set; } = new McpServerOptions();
    }

    /// <summary>
    /// 系统垃圾清理选项
    /// </summary>
    public class SystemCleanupOptions
    {
        /// <summary>
        /// 清理补丁备份文件
        /// </summary>
        public bool CleanPatchBackup { get; set; } = true;

        /// <summary>
        /// 清理临时文件
        /// </summary>
        public bool CleanTempFiles { get; set; } = true;

        /// <summary>
        /// 清理日志文件
        /// </summary>
        public bool CleanLogFiles { get; set; } = true;

        /// <summary>
        /// 清理系统垃圾文件
        /// </summary>
        public bool CleanSystemJunk { get; set; } = true;

        /// <summary>
        /// 清理用户临时文件
        /// </summary>
        public bool CleanUserTemp { get; set; } = true;

        /// <summary>
        /// 清理回收站
        /// </summary>
        public bool CleanRecycleBin { get; set; } = false; // 默认禁用，因为可能有风险

        /// <summary>
        /// 清理浏览器缓存
        /// </summary>
        public bool CleanBrowserCache { get; set; } = true;

        /// <summary>
        /// 清理访问记录
        /// </summary>
        public bool CleanRecentFiles { get; set; } = true;
    }

    /// <summary>
    /// MCP Server配置选项
    /// </summary>
    public class McpServerOptions
    {
        /// <summary>
        /// 是否启用MCP Server
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// MCP Server端口
        /// </summary>
        public int Port { get; set; } = 33287;
    }
}