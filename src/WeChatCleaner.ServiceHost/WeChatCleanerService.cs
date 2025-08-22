using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WeChatCleaner.Configuration;
using WeChatCleaner.Contracts.Models;
using WeChatCleaner.Contracts.Services;
using System.Timers;
using System.Diagnostics;
using System.IO.Compression;

namespace WeChatCleaner.ServiceHost
{
    public class WeChatCleanerService : IHostedService
    {
        private readonly ILogger<WeChatCleanerService> _logger;
        private readonly IConfigurationService _configurationService;
        private readonly ICleanerService _cleanerService;
        private System.Timers.Timer? _cleanupTimer;
        private System.Timers.Timer? _dailyTimer;

        public WeChatCleanerService(
            ILogger<WeChatCleanerService> logger,
            IConfigurationService configurationService,
            ICleanerService cleanerService)
        {
            _logger = logger;
            _configurationService = configurationService;
            _cleanerService = cleanerService;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("微信聊天数据清理服务正在启动...");

            try
            {
                // 加载配置
                _logger.LogInformation("正在加载配置...");
                var config = await _configurationService.LoadConfigurationAsync();
                _logger.LogInformation("配置加载完成");
                
                // 如果启用了自动清理，设置定时器
                if (config.AutoCleanupEnabled)
                {
                    _logger.LogInformation("自动清理已启用，设置清理定时器");
                    SetupCleanupTimer(config);
                }
                
                // 设置每日日志清理定时器
                _logger.LogInformation("设置日志清理定时器");
                SetupLogCleanupTimer(config);

                _logger.LogInformation("微信聊天数据清理服务已启动");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "启动微信聊天数据清理服务时发生错误");
                throw;
            }
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("微信聊天数据清理服务正在停止...");
            
            _cleanupTimer?.Stop();
            _cleanupTimer?.Dispose();
            
            _dailyTimer?.Stop();
            _dailyTimer?.Dispose();

            _logger.LogInformation("微信聊天数据清理服务已停止");
            return Task.CompletedTask;
        }

        private void SetupCleanupTimer(CleanerConfiguration config)
        {
            // 计算到下一个清理时间的间隔
            var now = DateTime.Now;
            var cleanupTime = config.CleanupTime;
            var nextCleanup = new DateTime(now.Year, now.Month, now.Day, 
                cleanupTime.Hours, cleanupTime.Minutes, cleanupTime.Seconds);
            
            // 如果今天的时间已过，设置为明天
            if (nextCleanup <= now)
            {
                nextCleanup = nextCleanup.AddDays(1);
            }

            var interval = nextCleanup - now;
            
            _cleanupTimer = new System.Timers.Timer(interval.TotalMilliseconds);
            _cleanupTimer.Elapsed += async (sender, e) => await PerformCleanupAsync(config);
            _cleanupTimer.AutoReset = false; // 只执行一次
            _cleanupTimer.Start();

            _logger.LogInformation("已设置自动清理任务，下次执行时间: {NextCleanupTime}", nextCleanup);

            // 设置每日检查定时器，确保时间设置正确
            _dailyTimer = new System.Timers.Timer(TimeSpan.FromHours(1).TotalMilliseconds); // 每小时检查一次
            _dailyTimer.Elapsed += (sender, e) => CheckAndResetCleanupTimer(config);
            _dailyTimer.AutoReset = true;
            _dailyTimer.Start();
        }

        private async Task PerformCleanupAsync(CleanerConfiguration config)
        {
            try
            {
                _logger.LogInformation("开始执行自动清理任务");
                
                var progress = new Progress<CleanerStatus>(status =>
                {
                    _logger.LogInformation("清理进度: {ProgressPercentage:F2}% - {CurrentOperation}", 
                        status.ProgressPercentage, status.CurrentOperation);
                });
                
                using var cancellationTokenSource = new CancellationTokenSource(TimeSpan.FromHours(2)); // 设置2小时超时
                var result = await _cleanerService.ExecuteCleanupAsync(config, progress, cancellationTokenSource.Token);
                
                if (result.IsRunning)
                {
                    _logger.LogWarning("清理任务未正常完成");
                }
                else
                {
                    _logger.LogInformation("清理任务已完成 - 处理账户数: {ProcessedAccounts}/{TotalAccounts}, 删除文件数: {CleanedFilesCount}, 释放空间: {CleanedSizeBytes} 字节",
                        result.ProcessedAccounts, result.TotalAccounts, result.CleanedFilesCount, result.CleanedSizeBytes);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "执行自动清理任务时发生错误");
            }
            finally
            {
                // 重新设置定时器以在第二天同一时间执行
                if (_cleanupTimer != null)
                {
                    var configReloaded = await _configurationService.LoadConfigurationAsync();
                    SetupCleanupTimer(configReloaded);
                }
            }
        }

        private void CheckAndResetCleanupTimer(CleanerConfiguration config)
        {
            // 这里可以添加检查逻辑，例如检查配置是否更改
            // 目前我们保持简单实现
            try
            {
                _logger.LogDebug("检查自动清理定时器");
                // 可以在这里添加配置变更检测逻辑
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "检查自动清理定时器时发生错误");
            }
        }

        private void SetupLogCleanupTimer(CleanerConfiguration config)
        {
            // 设置每日日志清理定时器，在凌晨3点执行
            var now = DateTime.Now;
            var logCleanupTime = new DateTime(now.Year, now.Month, now.Day, 3, 0, 0);
            
            // 如果今天的时间已过，设置为明天
            if (logCleanupTime <= now)
            {
                logCleanupTime = logCleanupTime.AddDays(1);
            }

            var interval = logCleanupTime - now;
            
            _dailyTimer = new System.Timers.Timer(interval.TotalMilliseconds);
            _dailyTimer.Elapsed += async (sender, e) => await PerformLogCleanupAsync(config);
            _dailyTimer.AutoReset = false; // 只执行一次，然后重新设置
            _dailyTimer.Start();

            _logger.LogInformation("已设置日志清理任务，下次执行时间: {LogCleanupTime}", logCleanupTime);
        }

        private async Task PerformLogCleanupAsync(CleanerConfiguration config)
        {
            try
            {
                _logger.LogInformation("开始执行日志清理任务");
                
                // 清理日志文件
                var logDirectory = Path.Combine(AppContext.BaseDirectory, "logs");
                await _cleanerService.CleanLogFilesAsync(logDirectory, config.MaxLogSizeInMB);
                
                // 轮转日志文件（压缩7天前的日志）
                await RotateLogFilesAsync(logDirectory, 7);
                
                _logger.LogInformation("日志清理任务已完成");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "执行日志清理任务时发生错误");
            }
            finally
            {
                // 重新设置定时器以在第二天同一时间执行
                if (_dailyTimer != null)
                {
                    var configReloaded = await _configurationService.LoadConfigurationAsync();
                    SetupLogCleanupTimer(configReloaded);
                }
            }
        }

        /// <summary>
        /// 轮转日志文件，压缩旧的日志文件以节省空间
        /// </summary>
        /// <param name="logDirectory">日志目录</param>
        /// <param name="maxLogAgeInDays">日志文件最大保留天数</param>
        private async Task RotateLogFilesAsync(string logDirectory, int maxLogAgeInDays = 7)
        {
            await Task.Run(() =>
            {
                try
                {
                    if (!Directory.Exists(logDirectory))
                    {
                        _logger.LogDebug("日志目录不存在: {LogDirectory}", logDirectory);
                        return;
                    }

                    _logger.LogInformation("开始轮转日志文件，最大保留天数: {MaxAge} 天", maxLogAgeInDays);
                    
                    // 获取所有日志文件
                    var logFiles = Directory.GetFiles(logDirectory, "*.log", SearchOption.TopDirectoryOnly)
                        .Select(f => new FileInfo(f))
                        .Where(f => f.LastWriteTime < DateTime.Now.AddDays(-maxLogAgeInDays))
                        .OrderBy(f => f.LastWriteTime)
                        .ToList();

                    if (logFiles.Count == 0)
                    {
                        _logger.LogDebug("没有找到需要轮转的日志文件");
                        return;
                    }

                    _logger.LogDebug("找到 {Count} 个需要轮转的日志文件", logFiles.Count);

                    var rotatedCount = 0;
                    foreach (var fileInfo in logFiles)
                    {
                        try
                        {
                            // 检查是否已经有同名的压缩文件
                            var zipFileName = Path.ChangeExtension(fileInfo.FullName, ".log.zip");
                            if (File.Exists(zipFileName))
                            {
                                // 如果存在则跳过
                                _logger.LogDebug("压缩文件已存在，跳过: {File}", zipFileName);
                                continue;
                            }

                            // 创建压缩文件
                            using (var archive = System.IO.Compression.ZipFile.Open(zipFileName, System.IO.Compression.ZipArchiveMode.Create))
                            {
                                archive.CreateEntryFromFile(fileInfo.FullName, Path.GetFileName(fileInfo.FullName));
                            }

                            // 删除原始文件
                            File.Delete(fileInfo.FullName);
                            rotatedCount++;

                            _logger.LogDebug("轮转日志文件: {File} -> {ZipFile}", fileInfo.FullName, zipFileName);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "轮转日志文件 {File} 时发生错误", fileInfo.FullName);
                        }
                    }

                    _logger.LogInformation("日志轮转完成，处理了 {Count} 个文件", rotatedCount);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "轮转日志文件时发生错误");
                }
            });
        }
    }
}