using WeChatCleaner.Contracts.Models;

namespace WeChatCleaner.Contracts.Services
{
    /// <summary>
    /// 日志服务接口
    /// </summary>
    public interface ILoggingService
    {
        /// <summary>
        /// 获取日志
        /// </summary>
        /// <param name="lines">要返回的日志行数</param>
        /// <returns>日志条目列表</returns>
        Task<List<LogEntry>> GetLogsAsync(int lines);
    }

    /// <summary>
    /// 日志条目模型
    /// </summary>
    public class LogEntry
    {
        /// <summary>
        /// 时间戳
        /// </summary>
        public string Timestamp { get; set; } = string.Empty;

        /// <summary>
        /// 日志级别
        /// </summary>
        public string Level { get; set; } = string.Empty;

        /// <summary>
        /// 日志消息
        /// </summary>
        public string Message { get; set; } = string.Empty;
    }
}