using Microsoft.Extensions.Logging;
using WeChatCleaner.Contracts.Models;
using WeChatCleaner.Contracts.Services;

namespace WeChatCleaner.Service
{
    /// <summary>
    /// 清理服务实现
    /// </summary>
    public class CleanerService : ICleanerService
    {
        private readonly ILogger<CleanerService> _logger;
        private readonly ISystemCleanerService _systemCleanerService;
        // 可删除的文件扩展名列表
        private static readonly HashSet<string> DeletableExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            // 图片文件
            ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".tiff", ".tif",
            // 视频文件
            ".mp4", ".avi", ".mkv", ".mov", ".wmv", ".flv", ".mpg", ".mpeg", ".3gp", ".webm",
            // 音频文件
            ".mp3", ".wav", ".flac", ".aac", ".m4a", ".wma", ".ogg",
            // 文档文件
            ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".txt",
            // 压缩文件
            ".zip", ".rar", ".7z", ".tar", ".gz",
            // 其他可删除文件
            ".log", ".tmp", ".temp"
        };

        // 关键文件名列表（不应删除的文件）
        private static readonly HashSet<string> CriticalFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "index.db", "chat.db", "config.ini", "metadata.json", "MsgAttach.ini"
        };

        public CleanerService(ILogger<CleanerService> logger, ISystemCleanerService systemCleanerService)
        {
            _logger = logger;
            _systemCleanerService = systemCleanerService;
        }

        public async Task<CleanerStatus> ExecuteCleanupAsync(
            CleanerConfiguration config,
            IProgress<CleanerStatus> progress,
            CancellationToken cancellationToken = default)
        {
            var status = new CleanerStatus
            {
                IsRunning = true,
                ProcessedAccounts = 0,
                TotalAccounts = 0,
                CleanedFilesCount = 0,
                CleanedSizeBytes = 0,
                CurrentOperation = "开始清理",
                ProgressPercentage = 0
            };

            try
            {
                progress?.Report(status);
                _logger.LogInformation("开始执行清理操作");

                // 验证配置
                if (string.IsNullOrWhiteSpace(config.WeChatDataPath))
                {
                    status.CurrentOperation = "无效的微信数据路径";
                    status.IsRunning = false;
                    progress?.Report(status);
                    _logger.LogWarning("无效的微信数据路径: {Path}", config.WeChatDataPath);
                    return status;
                }

                if (!Directory.Exists(config.WeChatDataPath))
                {
                    status.CurrentOperation = $"微信数据路径不存在: {config.WeChatDataPath}";
                    status.IsRunning = false;
                    progress?.Report(status);
                    _logger.LogWarning("微信数据路径不存在: {Path}", config.WeChatDataPath);
                    return status;
                }

                _logger.LogInformation("使用微信数据路径: {Path}", config.WeChatDataPath);
                _logger.LogInformation("保留最近 {Days} 天的数据", config.RetentionDays);

                // 获取所有账户目录（支持包含列表和排除列表）
                var accountDirectories = GetAccountDirectories(config.WeChatDataPath, config.ExcludedAccountIds, config.IncludedAccountIds);
                status.TotalAccounts = accountDirectories.Count;

                if (status.TotalAccounts == 0)
                {
                    status.CurrentOperation = "未找到任何账户目录";
                    status.IsRunning = false;
                    progress?.Report(status);
                    _logger.LogWarning("在路径 {Path} 下未找到任何账户目录", config.WeChatDataPath);
                    return status;
                }

                // 更新状态
                status.CurrentOperation = $"发现 {status.TotalAccounts} 个账户";
                progress?.Report(status);
                _logger.LogInformation("发现 {Count} 个账户目录", status.TotalAccounts);

                // 并发处理账户目录
                var semaphore = new SemaphoreSlim(config.MaxConcurrentFiles, config.MaxConcurrentFiles);
                var tasks = new List<Task<(int processedAccounts, long cleanedFilesCount, long cleanedSizeBytes)>>();

                foreach (var accountDir in accountDirectories)
                {
                    // 检查取消请求
                    if (cancellationToken.IsCancellationRequested)
                    {
                        status.CurrentOperation = "清理操作被取消";
                        _logger.LogInformation("清理操作被用户取消");
                        break;
                    }

                    var accountDirCopy = accountDir; // 避免闭包问题
                    var task = Task.Run(async () =>
                    {
                        await semaphore.WaitAsync(cancellationToken);
                        try
                        {
                            _logger.LogDebug("开始处理账户目录: {AccountDir}", accountDirCopy);
                            return await ProcessAccountDirectoryAsync(accountDirCopy, config, cancellationToken);
                        }
                        finally
                        {
                            semaphore.Release();
                        }
                    }, cancellationToken);

                    tasks.Add(task);
                }

                // 等待所有任务完成
                var results = await Task.WhenAll(tasks);
                
                // 汇总结果
                foreach (var result in results)
                {
                    status.ProcessedAccounts += result.processedAccounts;
                    status.CleanedFilesCount += result.cleanedFilesCount;
                    status.CleanedSizeBytes += result.cleanedSizeBytes;
                }

                // 计算进度
                status.ProgressPercentage = status.TotalAccounts > 0 ? 
                    (double)status.ProcessedAccounts / status.TotalAccounts * 100 : 0;
                
                status.CurrentOperation = "清理完成";
                _logger.LogInformation(
                    "清理完成: 处理了 {ProcessedAccounts} 个账户, 删除了 {CleanedFilesCount} 个文件, " +
                    "释放了 {CleanedSizeBytes} 字节空间",
                    status.ProcessedAccounts, status.CleanedFilesCount, status.CleanedSizeBytes);
                    
                // 如果启用了系统清理，执行系统垃圾清理
                if (config.SystemCleanupEnabled)
                {
                    status.CurrentOperation = "开始系统垃圾清理";
                    progress?.Report(status);
                    _logger.LogInformation("开始执行系统垃圾清理");

                    var systemProgress = new Progress<SystemCleanProgress>(systemStatus =>
                    {
                        status.CurrentOperation = systemStatus.CurrentOperation;
                        status.ProgressPercentage = systemStatus.ProgressPercentage;
                        progress?.Report(status);
                    });

                    var systemResult = await _systemCleanerService.ExecuteSystemCleanupAsync(
                        config.SystemCleanupOptions, 
                        systemProgress, 
                        cancellationToken);

                    _logger.LogInformation(
                        "系统垃圾清理完成: 删除了 {CleanedFilesCount} 个文件, 释放了 {CleanedSizeBytes} 字节空间",
                        systemResult.CleanedFilesCount, systemResult.CleanedSizeBytes);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "清理过程中发生未预期的错误");
                status.CurrentOperation = $"清理错误: {ex.Message}";
            }
            finally
            {
                status.IsRunning = false;
                progress?.Report(status);
                _logger.LogInformation("清理操作结束");
            }

            return status;
        }

        /// <summary>
        /// 清理日志文件
        /// </summary>
        /// <param name="logDirectory">日志文件目录</param>
        /// <param name="maxLogSizeInMB">最大日志文件大小(MB)</param>
        /// <param name="cancellationToken">取消令牌</param>
        public async Task CleanLogFilesAsync(string logDirectory, long maxLogSizeInMB, CancellationToken cancellationToken = default)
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

                    _logger.LogInformation("开始清理日志文件，最大保留大小: {MaxSize} MB", maxLogSizeInMB);
                    
                    // 获取所有日志文件
                    var logFiles = Directory.GetFiles(logDirectory, "*.log", SearchOption.TopDirectoryOnly)
                        .Select(f => new FileInfo(f))
                        .OrderBy(f => f.LastWriteTime)
                        .ToList();

                    if (logFiles.Count == 0)
                    {
                        _logger.LogDebug("日志目录中没有找到日志文件");
                        return;
                    }

                    // 计算总大小
                    var totalSize = logFiles.Sum(f => f.Length);
                    var maxSizeInBytes = maxLogSizeInMB * 1024 * 1024;
                    
                    _logger.LogDebug("找到 {Count} 个日志文件，总大小: {TotalSize} 字节", logFiles.Count, totalSize);

                    // 如果总大小超过限制，删除旧文件
                    if (totalSize > maxSizeInBytes)
                    {
                        var bytesToDelete = totalSize - maxSizeInBytes;
                        var deletedSize = 0L;
                        var deletedCount = 0;

                        foreach (var fileInfo in logFiles)
                        {
                            if (cancellationToken.IsCancellationRequested)
                            {
                                _logger.LogInformation("日志清理被取消");
                                break;
                            }

                            try
                            {
                                // 删除文件
                                File.Delete(fileInfo.FullName);
                                deletedSize += fileInfo.Length;
                                deletedCount++;
                                _logger.LogDebug("删除日志文件: {File} (大小: {Size} 字节)", fileInfo.FullName, fileInfo.Length);

                                // 如果已删除足够的数据，停止删除
                                if (deletedSize >= bytesToDelete)
                                {
                                    break;
                                }
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "删除日志文件 {File} 时发生错误", fileInfo.FullName);
                            }
                        }

                        _logger.LogInformation("日志清理完成，删除了 {Count} 个文件，释放了 {Size} 字节空间", deletedCount, deletedSize);
                    }
                    else
                    {
                        _logger.LogDebug("日志文件总大小 {TotalSize} 字节，未超过限制 {MaxSize} 字节", totalSize, maxSizeInBytes);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "清理日志文件时发生错误");
                }
            }, cancellationToken);
        }

        private List<string> GetAccountDirectories(string weChatDataPath, List<string> excludedAccountIds, List<string> includedAccountIds)
        {
            try
            {
                _logger.LogDebug("开始获取账户目录");
                
                // 获取所有账户目录
                var allDirectories = Directory.GetDirectories(weChatDataPath);
                
                // 如果指定了包含列表，则只返回包含列表中的账户
                if (includedAccountIds != null && includedAccountIds.Any())
                {
                    var includedDirectories = allDirectories
                        .Where(dir => includedAccountIds.Contains(Path.GetFileName(dir)))
                        .ToList();
                    _logger.LogDebug("根据包含列表获取到 {Count} 个账户目录", includedDirectories.Count);
                    return includedDirectories;
                }
                
                // 否则，返回所有非排除的账户目录
                var excludedDirectories = allDirectories
                    .Where(dir => !excludedAccountIds.Contains(Path.GetFileName(dir)))
                    .ToList();
                _logger.LogDebug("根据排除列表获取到 {Count} 个账户目录", excludedDirectories.Count);
                return excludedDirectories;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "获取账户目录时发生错误");
                return new List<string>();
            }
        }

        private async Task<(int processedAccounts, long cleanedFilesCount, long cleanedSizeBytes)> ProcessAccountDirectoryAsync(
            string accountDir, CleanerConfiguration config, CancellationToken cancellationToken)
        {
            var processedAccounts = 0;
            var cleanedFilesCount = 0L;
            var cleanedSizeBytes = 0L;

            try
            {
                _logger.LogDebug("开始处理账户目录: {AccountDir}", accountDir);
                // 处理聊天记录目录
                var chatDirs = Directory.GetDirectories(accountDir, "Chat*", SearchOption.TopDirectoryOnly);
                _logger.LogDebug("在账户 {AccountDir} 中找到 {Count} 个聊天目录", accountDir, chatDirs.Length);
                
                // 使用并行处理聊天目录
                IEnumerable<string> chatDirsToProcess = chatDirs;
                
                // 如果指定了包含列表，则只处理包含列表中的聊天室
                if (config.IncludedChatRoomIds != null && config.IncludedChatRoomIds.Any())
                {
                    chatDirsToProcess = chatDirs
                        .Where(chatDir => config.IncludedChatRoomIds.Contains(Path.GetFileName(chatDir)));
                }
                // 否则，排除指定的聊天室
                else
                {
                    chatDirsToProcess = chatDirs
                        .Where(chatDir => !config.ExcludedChatRoomIds.Contains(Path.GetFileName(chatDir)));
                }
                
                var tasks = chatDirsToProcess
                    .Select(chatDir => CleanDirectoryAsync(chatDir, config.RetentionDays, cancellationToken))
                    .ToList();

                if (tasks.Any())
                {
                    var results = await Task.WhenAll(tasks);
                    foreach (var (filesCount, sizeBytes) in results)
                    {
                        cleanedFilesCount += filesCount;
                        cleanedSizeBytes += sizeBytes;
                    }
                }
                else
                {
                    _logger.LogDebug("账户 {AccountDir} 中没有需要处理的聊天目录", accountDir);
                }

                processedAccounts = 1;
                _logger.LogDebug("完成处理账户目录: {AccountDir}", accountDir);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "处理账户目录 {AccountDir} 时发生错误", accountDir);
            }

            return (processedAccounts, cleanedFilesCount, cleanedSizeBytes);
        }

        private async Task<(long filesCount, long sizeBytes)> CleanDirectoryAsync(
            string directory, int retentionDays, CancellationToken cancellationToken)
        {
            var filesCount = 0L;
            var sizeBytes = 0L;

            try
            {
                _logger.LogInformation("开始清理目录: {Directory}，保留 {RetentionDays} 天内的文件", directory, retentionDays);
                var cutoffDate = DateTime.Now.AddDays(-retentionDays);
                _logger.LogDebug("删除修改时间早于 {CutoffDate} 的文件", cutoffDate);
                
                // 使用异步方式遍历目录
                await foreach (var file in EnumerateFilesAsync(directory, cancellationToken))
                {
                    // 检查取消请求
                    if (cancellationToken.IsCancellationRequested)
                    {
                        _logger.LogInformation("清理目录 {Directory} 被取消", directory);
                        break;
                    }

                    try
                    {
                        var fileName = Path.GetFileName(file);
                        var extension = Path.GetExtension(file);
                        
                        // 检查是否为关键文件
                        if (CriticalFiles.Contains(fileName))
                        {
                            _logger.LogDebug("跳过关键文件: {File}", file);
                            continue;
                        }
                        
                        // 检查文件扩展名是否在可删除列表中
                        if (!DeletableExtensions.Contains(extension))
                        {
                            _logger.LogDebug("跳过不可删除文件: {File} (扩展名: {Extension})", file, extension);
                            continue;
                        }
                        
                        var fileInfo = new FileInfo(file);
                        if (fileInfo.LastWriteTime < cutoffDate)
                        {
                            sizeBytes += fileInfo.Length;
                            // 使用异步方式删除文件
                            await DeleteFileAsync(file, cancellationToken);
                            filesCount++;
                            _logger.LogInformation("删除文件: {File} (修改时间: {LastWriteTime}, 大小: {Size} 字节)", 
                                file, fileInfo.LastWriteTime, fileInfo.Length);
                        }
                        else
                        {
                            _logger.LogDebug("保留文件: {File} (修改时间: {LastWriteTime})", file, fileInfo.LastWriteTime);
                        }
                    }
                    catch (UnauthorizedAccessException ex)
                    {
                        _logger.LogWarning(ex, "没有权限访问或删除文件: {File}", file);
                    }
                    catch (IOException ex)
                    {
                        _logger.LogWarning(ex, "IO错误，无法处理文件: {File}", file);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "处理文件 {File} 时发生未预期的错误", file);
                    }
                }
                _logger.LogInformation("完成清理目录: {Directory}. 删除了 {FilesCount} 个文件, 释放了 {SizeBytes} 字节空间", directory, filesCount, sizeBytes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "清理目录 {Directory} 时发生错误", directory);
            }

            return (filesCount, sizeBytes);
        }

        private async IAsyncEnumerable<string> EnumerateFilesAsync(string directory, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            // 在迭代器块中使用 Task.Yield() 来确保它是一个真正的异步迭代器
            await Task.Yield();
            
            var queue = new Queue<string>();
            queue.Enqueue(directory);

            while (queue.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var currentDir = queue.Dequeue();
                _logger.LogTrace("遍历目录: {Directory}", currentDir);
                
                // 获取当前目录下的文件
                string[] files;
                try
                {
                    files = Directory.GetFiles(currentDir);
                }
                catch (UnauthorizedAccessException ex)
                {
                    _logger.LogWarning(ex, "没有权限访问目录: {Directory}", currentDir);
                    continue;
                }
                catch (DirectoryNotFoundException ex)
                {
                    _logger.LogWarning(ex, "目录不存在: {Directory}", currentDir);
                    continue;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "无法访问目录 {Directory}", currentDir);
                    continue;
                }

                foreach (var file in files)
                {
                    yield return file;
                }

                // 获取子目录并加入队列
                string[] subDirs;
                try
                {
                    subDirs = Directory.GetDirectories(currentDir);
                }
                catch (UnauthorizedAccessException ex)
                {
                    _logger.LogWarning(ex, "没有权限访问目录 {Directory} 的子目录", currentDir);
                    continue;
                }
                catch (DirectoryNotFoundException ex)
                {
                    _logger.LogWarning(ex, "目录不存在: {Directory}", currentDir);
                    continue;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "无法获取目录 {Directory} 的子目录", currentDir);
                    continue;
                }

                foreach (var subDir in subDirs)
                {
                    queue.Enqueue(subDir);
                }
            }
        }

        private async Task DeleteFileAsync(string filePath, CancellationToken cancellationToken)
        {
            // File.Delete本身没有异步版本，但我们可以在Task.Run中执行以避免阻塞
            await Task.Run(() => 
            {
                try
                {
                    // 检查文件是否存在
                    if (!File.Exists(filePath))
                    {
                        _logger.LogWarning("尝试删除不存在的文件: {File}", filePath);
                        return;
                    }
                    
                    // 检查文件是否被锁定
                    try
                    {
                        using (var stream = File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.None))
                        {
                            // 如果能打开文件，说明没有被锁定
                        }
                    }
                    catch (IOException)
                    {
                        _logger.LogWarning("文件被其他进程锁定，无法删除: {File}", filePath);
                        return;
                    }
                    
                    File.Delete(filePath);
                    _logger.LogDebug("成功删除文件: {File}", filePath);
                }
                catch (UnauthorizedAccessException ex)
                {
                    _logger.LogWarning(ex, "没有权限删除文件: {File}", filePath);
                }
                catch (Exception ex)
                {
                    // 重新抛出异常，让调用者处理
                    throw new IOException($"无法删除文件: {filePath}", ex);
                }
            }, cancellationToken);
        }
    }
}