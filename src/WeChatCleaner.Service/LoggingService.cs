using Microsoft.Extensions.Logging;
using WeChatCleaner.Contracts.Services;

namespace WeChatCleaner.Service
{
    /// <summary>
    /// 日志服务实现
    /// </summary>
    public class LoggingService : ILoggingService
    {
        private readonly ILogger<LoggingService> _logger;
        private readonly string _logFilePath;

        public LoggingService(ILogger<LoggingService> logger, string logFilePath = "logs/WeChatCleaner.log")
        {
            _logger = logger;
            _logFilePath = logFilePath;
        }

        public async Task<List<LogEntry>> GetLogsAsync(int lines)
        {
            try
            {
                if (!File.Exists(_logFilePath))
                {
                    return new List<LogEntry>();
                }

                var logEntries = new List<LogEntry>();
                using var reader = new StreamReader(_logFilePath);
                var fileLines = new List<string>();
                
                // 读取所有行
                string? line;
                while ((line = await reader.ReadLineAsync()) != null)
                {
                    fileLines.Add(line);
                }

                // 获取最后N行
                var startLine = Math.Max(0, fileLines.Count - lines);
                for (int i = startLine; i < fileLines.Count; i++)
                {
                    // 简单解析日志行格式 (假设格式为: timestamp [level] message)
                    var parts = fileLines[i].Split(new[] { ' ' }, 3);
                    if (parts.Length >= 3)
                    {
                        logEntries.Add(new LogEntry
                        {
                            Timestamp = parts[0],
                            Level = parts[1].Trim('[', ']'),
                            Message = parts[2]
                        });
                    }
                }

                return logEntries;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "读取日志文件时出错: {LogFilePath}", _logFilePath);
                return new List<LogEntry>();
            }
        }
    }
}