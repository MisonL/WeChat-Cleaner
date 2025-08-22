using Microsoft.Extensions.Logging;
using WeChatCleaner.Contracts.Models;
using WeChatCleaner.Contracts.Services;
using System.Runtime.InteropServices;

namespace WeChatCleaner.Service
{
    /// <summary>
    /// 系统垃圾清理服务实现
    /// </summary>
    public class SystemCleanerService : ISystemCleanerService
    {
        private readonly ILogger<SystemCleanerService> _logger;

        public SystemCleanerService(ILogger<SystemCleanerService> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// 执行系统垃圾清理操作
        /// </summary>
        /// <param name="options">系统清理选项</param>
        /// <param name="progress">进度报告器</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>清理结果</returns>
        public async Task<SystemCleanResult> ExecuteSystemCleanupAsync(
            SystemCleanupOptions options,
            IProgress<SystemCleanProgress> progress,
            CancellationToken cancellationToken = default)
        {
            var result = new SystemCleanResult
            {
                IsRunning = true,
                CleanedFilesCount = 0,
                CleanedSizeBytes = 0,
                CurrentOperation = "开始系统垃圾清理",
                ProgressPercentage = 0
            };

            var progressReport = new SystemCleanProgress
            {
                CurrentOperation = "开始系统垃圾清理",
                ProgressPercentage = 0,
                CleanedFilesCount = 0,
                CleanedSizeBytes = 0
            };

            try
            {
                // 检查是否在Windows系统上运行
                if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                {
                    result.CurrentOperation = "系统垃圾清理功能仅支持Windows系统";
                    result.IsRunning = false;
                    progress?.Report(progressReport);
                    _logger.LogWarning("系统垃圾清理功能仅支持Windows系统");
                    return result;
                }

                progress?.Report(progressReport);
                _logger.LogInformation("开始执行系统垃圾清理操作");

                var totalSteps = GetTotalSteps(options);
                var currentStep = 0;

                // 清理补丁备份文件
                if (options.CleanPatchBackup)
                {
                    currentStep++;
                    progressReport.CurrentOperation = "清理补丁备份文件";
                    progressReport.ProgressPercentage = (double)currentStep / totalSteps * 100;
                    progress?.Report(progressReport);

                    await CleanPatchBackupAsync(cancellationToken);
                }

                // 清理临时文件
                if (options.CleanTempFiles)
                {
                    currentStep++;
                    progressReport.CurrentOperation = "清理临时文件";
                    progressReport.ProgressPercentage = (double)currentStep / totalSteps * 100;
                    progress?.Report(progressReport);

                    await CleanTempFilesAsync(cancellationToken);
                }

                // 清理日志文件
                if (options.CleanLogFiles)
                {
                    currentStep++;
                    progressReport.CurrentOperation = "清理日志文件";
                    progressReport.ProgressPercentage = (double)currentStep / totalSteps * 100;
                    progress?.Report(progressReport);

                    await CleanLogFilesAsync(cancellationToken);
                }

                // 清理系统垃圾文件
                if (options.CleanSystemJunk)
                {
                    currentStep++;
                    progressReport.CurrentOperation = "清理系统垃圾文件";
                    progressReport.ProgressPercentage = (double)currentStep / totalSteps * 100;
                    progress?.Report(progressReport);

                    await CleanSystemJunkAsync(cancellationToken);
                }

                // 清理用户临时文件
                if (options.CleanUserTemp)
                {
                    currentStep++;
                    progressReport.CurrentOperation = "清理用户临时文件";
                    progressReport.ProgressPercentage = (double)currentStep / totalSteps * 100;
                    progress?.Report(progressReport);

                    await CleanUserTempFilesAsync(cancellationToken);
                }

                // 清理回收站
                if (options.CleanRecycleBin)
                {
                    currentStep++;
                    progressReport.CurrentOperation = "清理回收站";
                    progressReport.ProgressPercentage = (double)currentStep / totalSteps * 100;
                    progress?.Report(progressReport);

                    await CleanRecycleBinAsync(cancellationToken);
                }

                // 清理浏览器缓存
                if (options.CleanBrowserCache)
                {
                    currentStep++;
                    progressReport.CurrentOperation = "清理浏览器缓存";
                    progressReport.ProgressPercentage = (double)currentStep / totalSteps * 100;
                    progress?.Report(progressReport);

                    await CleanBrowserCacheAsync(cancellationToken);
                }

                // 清理访问记录
                if (options.CleanRecentFiles)
                {
                    currentStep++;
                    progressReport.CurrentOperation = "清理访问记录";
                    progressReport.ProgressPercentage = (double)currentStep / totalSteps * 100;
                    progress?.Report(progressReport);

                    await CleanRecentFilesAsync(cancellationToken);
                }

                progressReport.CurrentOperation = "系统垃圾清理完成";
                progressReport.ProgressPercentage = 100;
                progress?.Report(progressReport);

                result.CurrentOperation = "系统垃圾清理完成";
                result.IsRunning = false;
                result.ProgressPercentage = 100;
                _logger.LogInformation("系统垃圾清理操作已完成");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "系统垃圾清理过程中发生未预期的错误");
                result.CurrentOperation = $"清理错误: {ex.Message}";
                result.IsRunning = false;
            }

            return result;
        }

        private int GetTotalSteps(SystemCleanupOptions options)
        {
            var steps = 0;
            if (options.CleanPatchBackup) steps++;
            if (options.CleanTempFiles) steps++;
            if (options.CleanLogFiles) steps++;
            if (options.CleanSystemJunk) steps++;
            if (options.CleanUserTemp) steps++;
            if (options.CleanRecycleBin) steps++;
            if (options.CleanBrowserCache) steps++;
            if (options.CleanRecentFiles) steps++;
            return steps;
        }

        private async Task CleanPatchBackupAsync(CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogInformation("开始清理补丁备份文件");

                // 删除补丁备份目录
                var hfMigPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "$hf_mig$");
                if (Directory.Exists(hfMigPath))
                {
                    Directory.Delete(hfMigPath, true);
                    _logger.LogInformation("已删除补丁备份目录: {Path}", hfMigPath);
                }

                // 删除补丁卸载文件夹
                var windowsPath = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                var ntUninstallPattern = Path.Combine(windowsPath, "$NtUninstall*");
                var uninstallDirs = Directory.GetDirectories(Path.GetDirectoryName(ntUninstallPattern) ?? windowsPath, "$NtUninstall*");
                foreach (var dir in uninstallDirs)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (Directory.Exists(dir))
                    {
                        Directory.Delete(dir, true);
                        _logger.LogInformation("已删除补丁卸载目录: {Path}", dir);
                    }
                }

                // 删除补丁安装记录文件
                var kbLogPattern = Path.Combine(windowsPath, "KB*.log");
                var kbLogFiles = Directory.GetFiles(Path.GetDirectoryName(kbLogPattern) ?? windowsPath, "KB*.log");
                foreach (var file in kbLogFiles)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (File.Exists(file))
                    {
                        File.Delete(file);
                        _logger.LogInformation("已删除补丁安装记录文件: {File}", file);
                    }
                }

                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "清理补丁备份文件时发生错误");
            }
        }

        private async Task CleanTempFilesAsync(CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogInformation("开始清理临时文件");

                // 清理系统盘目录下的临时文件
                var systemDrive = Environment.GetEnvironmentVariable("SystemDrive") ?? "C:";
                
                // *.tmp 文件
                await DeleteFilesByPatternAsync($"{systemDrive}\\*.tmp", cancellationToken);
                
                // *._mp 文件
                await DeleteFilesByPatternAsync($"{systemDrive}\\*._mp", cancellationToken);
                
                // *.log 文件 (系统盘根目录)
                await DeleteFilesByPatternAsync($"{systemDrive}\\*.log", cancellationToken);
                
                // *.gid 文件
                await DeleteFilesByPatternAsync($"{systemDrive}\\*.gid", cancellationToken);
                
                // *.chk 文件
                await DeleteFilesByPatternAsync($"{systemDrive}\\*.chk", cancellationToken);
                
                // *.old 文件
                await DeleteFilesByPatternAsync($"{systemDrive}\\*.old", cancellationToken);
                
                // *.bak 文件 (Windows目录下)
                var bakPattern = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "*.bak");
                await DeleteFilesByPatternAsync(bakPattern, cancellationToken);

                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "清理临时文件时发生错误");
            }
        }

        private async Task CleanLogFilesAsync(CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogInformation("开始清理日志文件");

                // 删除系统盘目录下的日志文件
                var systemDrive = Environment.GetEnvironmentVariable("SystemDrive") ?? "C:";
                await DeleteFilesByPatternAsync($"{systemDrive}\\*.log", cancellationToken);

                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "清理日志文件时发生错误");
            }
        }

        private async Task CleanSystemJunkAsync(CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogInformation("开始清理系统垃圾文件");

                var systemDrive = Environment.GetEnvironmentVariable("SystemDrive") ?? "C:";

                // 删除scandisk（磁盘扫描）留下的无用文件
                await DeleteFilesByPatternAsync($"{systemDrive}\\*.chk", cancellationToken);

                // 删除old文件
                await DeleteFilesByPatternAsync($"{systemDrive}\\*.old", cancellationToken);

                // 删除备份文件
                var windowsPath = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                var bakPattern = Path.Combine(windowsPath, "*.bak");
                await DeleteFilesByPatternAsync(bakPattern, cancellationToken);

                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "清理系统垃圾文件时发生错误");
            }
        }

        private async Task CleanUserTempFilesAsync(CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogInformation("开始清理用户临时文件");

                // 删除应用程序临时文件
                var windowsPath = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                var prefetchPath = Path.Combine(windowsPath, "prefetch");
                if (Directory.Exists(prefetchPath))
                {
                    var prefetchFiles = Directory.GetFiles(prefetchPath, "*.*", SearchOption.TopDirectoryOnly);
                    foreach (var file in prefetchFiles)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        if (File.Exists(file))
                        {
                            File.Delete(file);
                            _logger.LogInformation("已删除预取文件: {File}", file);
                        }
                    }
                }

                // 删除系统维护等操作产生的临时文件
                var tempPath = Path.Combine(windowsPath, "temp");
                if (Directory.Exists(tempPath))
                {
                    Directory.Delete(tempPath, true);
                    Directory.CreateDirectory(tempPath);
                    _logger.LogInformation("已清空并重建临时目录: {Path}", tempPath);
                }

                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "清理用户临时文件时发生错误");
            }
        }

        private async Task CleanRecycleBinAsync(CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogInformation("开始清理回收站");

                var systemDrive = Environment.GetEnvironmentVariable("SystemDrive") ?? "C:";
                var recycledPath = Path.Combine(systemDrive, "recycled");
                
                if (Directory.Exists(recycledPath))
                {
                    await DeleteFilesByPatternAsync($"{recycledPath}\\*.*", cancellationToken);
                }

                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "清理回收站时发生错误");
            }
        }

        private async Task CleanBrowserCacheAsync(CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogInformation("开始清理浏览器缓存");

                // 删除当前用户的COOKIE（IE）
                var userProfilePath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                var cookiesPath = Path.Combine(userProfilePath, "Cookies");
                if (Directory.Exists(cookiesPath))
                {
                    await DeleteFilesByPatternAsync($"{cookiesPath}\\*.*", cancellationToken);
                }

                // 删除internet临时文件
                var tempInternetFilesPath = Path.Combine(
                    userProfilePath,
                    "Local Settings", "Temporary Internet Files");
                    
                if (Directory.Exists(tempInternetFilesPath))
                {
                    await DeleteFilesByPatternAsync($"{tempInternetFilesPath}\\*.*", cancellationToken);
                }

                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "清理浏览器缓存时发生错误");
            }
        }

        private async Task CleanRecentFilesAsync(CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogInformation("开始清理访问记录");

                // 删除当前用户日常操作临时文件
                var userProfilePath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                var tempPath = Path.Combine(userProfilePath, "Local Settings", "Temp");
                    
                if (Directory.Exists(tempPath))
                {
                    await DeleteFilesByPatternAsync($"{tempPath}\\*.*", cancellationToken);
                }

                // 删除访问记录
                var recentPath = Path.Combine(userProfilePath, "Recent");
                if (Directory.Exists(recentPath))
                {
                    await DeleteFilesByPatternAsync($"{recentPath}\\*.*", cancellationToken);
                }

                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "清理访问记录时发生错误");
            }
        }

        private async Task DeleteFilesByPatternAsync(string pattern, CancellationToken cancellationToken)
        {
            await Task.Run(() =>
            {
                try
                {
                    var directory = Path.GetDirectoryName(pattern);
                    var fileNamePattern = Path.GetFileName(pattern);

                    if (!string.IsNullOrEmpty(directory) && Directory.Exists(directory))
                    {
                        var files = Directory.GetFiles(directory, fileNamePattern, SearchOption.AllDirectories);
                        foreach (var file in files)
                        {
                            cancellationToken.ThrowIfCancellationRequested();
                            if (File.Exists(file))
                            {
                                try
                                {
                                    var fileInfo = new FileInfo(file);
                                    
                                    // 检查文件是否被锁定
                                    try
                                    {
                                        using (var stream = File.Open(file, FileMode.Open, FileAccess.Read, FileShare.None))
                                        {
                                            // 如果能打开文件，说明没有被锁定
                                        }
                                    }
                                    catch (IOException)
                                    {
                                        _logger.LogWarning("文件被其他进程锁定，无法删除: {File}", file);
                                        continue;
                                    }
                                    
                                    File.Delete(file);
                                    _logger.LogDebug("已删除文件: {File} (大小: {Size} 字节)", file, fileInfo.Length);
                                }
                                catch (UnauthorizedAccessException ex)
                                {
                                    _logger.LogWarning(ex, "没有权限删除文件: {File}", file);
                                }
                                catch (Exception ex)
                                {
                                    _logger.LogError(ex, "删除文件时发生错误: {File}", file);
                                }
                            }
                        }
                    }
                }
                catch (UnauthorizedAccessException ex)
                {
                    _logger.LogWarning(ex, "没有权限访问目录: {Pattern}", pattern);
                }
                catch (DirectoryNotFoundException ex)
                {
                    _logger.LogDebug(ex, "目录不存在: {Pattern}", pattern);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "根据模式删除文件时发生错误: {Pattern}", pattern);
                }
            }, cancellationToken);
        }
    }
}