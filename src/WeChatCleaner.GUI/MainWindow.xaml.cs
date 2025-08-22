using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using WeChatCleaner.Contracts.Models;
using WeChatCleaner.Contracts.Services;
using WeChatCleaner.Configuration;
using System.Windows;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Controls;

namespace WeChatCleaner.GUI
{
    public partial class MainWindow : System.Windows.Window
    {
        private readonly ILogger<MainWindow> _logger;
        private readonly IConfigurationService _configService;
        private readonly ICleanerService _cleanerService;
        private readonly ISystemCleanerService _systemCleanerService;
        private CancellationTokenSource? _cancellationTokenSource;

        public MainWindow(ILogger<MainWindow> logger, IConfigurationService configService, ICleanerService cleanerService, ISystemCleanerService systemCleanerService)
        {
            InitializeComponent();
            
            _logger = logger;
            _configService = configService;
            _cleanerService = cleanerService;
            _systemCleanerService = systemCleanerService;
            
            Loaded += MainWindow_Loaded;
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadConfigurationAsync();
        }

        private async Task LoadConfigurationAsync()
        {
            try
            {
                var config = await _configService.LoadConfigurationAsync();
                txtWeChatPath.Text = config.WeChatDataPath;
                txtRetentionDays.Text = config.RetentionDays.ToString();
                chkAutoCleanup.IsChecked = config.AutoCleanupEnabled;
                txtCleanupTime.Text = config.CleanupTime.ToString(@"hh\:mm");
                
                // 加载系统清理设置
                chkSystemCleanup.IsChecked = config.SystemCleanupEnabled;
                chkCleanTempFiles.IsChecked = config.SystemCleanupOptions.CleanTempFiles;
                chkCleanLogFiles.IsChecked = config.SystemCleanupOptions.CleanLogFiles;
                chkCleanBrowserCache.IsChecked = config.SystemCleanupOptions.CleanBrowserCache;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "加载配置时发生错误");
                System.Windows.MessageBox.Show($"加载配置时发生错误: {ex.Message}", "错误", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }

        private void btnSelectPath_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "选择微信数据路径",
                ShowNewFolderButton = false
            };
            
            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                txtWeChatPath.Text = dialog.SelectedPath;
            }
        }

        private async void btnStartCleanup_Click(object sender, RoutedEventArgs e)
        {
            if (_cancellationTokenSource != null && !_cancellationTokenSource.IsCancellationRequested)
            {
                System.Windows.MessageBox.Show("清理操作正在进行中，请先停止当前操作。", "提示", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                return;
            }

            // 验证输入
            if (string.IsNullOrWhiteSpace(txtWeChatPath.Text))
            {
                System.Windows.MessageBox.Show("请选择微信数据路径。", "提示", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(txtRetentionDays.Text, out int retentionDays) || retentionDays <= 0)
            {
                System.Windows.MessageBox.Show("请输入有效的保留天数。", "提示", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }

            // 创建配置对象
            var config = new CleanerConfiguration
            {
                WeChatDataPath = txtWeChatPath.Text,
                RetentionDays = retentionDays,
                AutoCleanupEnabled = chkAutoCleanup.IsChecked == true,
                MaxConcurrentFiles = 5,
                ExcludedAccountIds = new List<string>(),
                ExcludedChatRoomIds = new List<string>()
            };

            if (chkAutoCleanup.IsChecked == true)
            {
                if (!TimeSpan.TryParse(txtCleanupTime.Text, out TimeSpan cleanupTime))
                {
                    System.Windows.MessageBox.Show("请输入有效的清理时间 (格式: HH:mm)。", "提示", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                    return;
                }
                config.CleanupTime = cleanupTime;
            }
            
            // 设置系统清理选项
            config.SystemCleanupEnabled = chkSystemCleanup.IsChecked == true;
            config.SystemCleanupOptions = new SystemCleanupOptions
            {
                CleanTempFiles = chkCleanTempFiles.IsChecked == true,
                CleanLogFiles = chkCleanLogFiles.IsChecked == true,
                CleanBrowserCache = chkCleanBrowserCache.IsChecked == true,
                CleanPatchBackup = true,
                CleanSystemJunk = true,
                CleanUserTemp = true,
                CleanRecycleBin = false, // 默认禁用回收站清理，因为可能存在风险
                CleanRecentFiles = true
            };

            // 禁用按钮，启用取消按钮
            btnStartCleanup.IsEnabled = false;
            btnCancel.IsEnabled = true;
            progressBar.Value = 0;
            txtStatus.Text = "开始清理...";
            txtResult.Text = "";

            _cancellationTokenSource = new CancellationTokenSource();

            try
            {
                // 执行清理操作
                var progress = new Progress<CleanerStatus>(status =>
                {
                    // 在UI线程上更新进度
                    Dispatcher.Invoke(() =>
                    {
                        progressBar.Value = status.ProgressPercentage;
                        txtStatus.Text = status.CurrentOperation;
                        
                        if (!status.IsRunning)
                        {
                            // 清理完成
                            btnStartCleanup.IsEnabled = true;
                            btnCancel.IsEnabled = false;
                            
                            // 显示清理结果
                            var resultText = $"清理完成!\n\n" +
                                           $"处理账户数: {status.ProcessedAccounts}/{status.TotalAccounts}\n" +
                                           $"删除文件数: {status.CleanedFilesCount}\n" +
                                           $"释放空间: {FormatBytes(status.CleanedSizeBytes)}";
                            
                            txtResult.Text = resultText;
                            
                            System.Windows.MessageBox.Show(
                                resultText,
                                "清理完成", 
                                System.Windows.MessageBoxButton.OK, 
                                System.Windows.MessageBoxImage.Information);
                        }
                    });
                });

                await _cleanerService.ExecuteCleanupAsync(config, progress, _cancellationTokenSource.Token);
                
                // 清理日志文件
                var logDirectory = Path.Combine(Environment.CurrentDirectory, "logs");
                await _cleanerService.CleanLogFilesAsync(logDirectory, config.MaxLogSizeInMB, _cancellationTokenSource.Token);
            }
            catch (OperationCanceledException)
            {
                txtStatus.Text = "清理已取消";
                txtResult.Text = "用户取消了清理操作";
                System.Windows.MessageBox.Show("清理操作已取消。", "已取消", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "清理过程中发生错误");
                txtStatus.Text = "清理失败";
                txtResult.Text = $"错误: {ex.Message}";
                System.Windows.MessageBox.Show($"清理过程中发生错误: {ex.Message}", "错误", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
            finally
            {
                // 恢复按钮状态
                btnStartCleanup.IsEnabled = true;
                btnCancel.IsEnabled = false;
                _cancellationTokenSource = null;
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            _cancellationTokenSource?.Cancel();
            txtStatus.Text = "正在取消...";
        }

        private void btnRunAsCli_Click(object sender, RoutedEventArgs e)
        {
            // 构建CLI命令
            var args = new List<string> { "clean" };
            
            // 添加保留天数参数
            if (int.TryParse(txtRetentionDays.Text, out int days) && days > 0)
            {
                args.Add("--days");
                args.Add(days.ToString());
            }
            
            // 添加路径参数
            if (!string.IsNullOrWhiteSpace(txtWeChatPath.Text))
            {
                args.Add("--path");
                args.Add($"\"{txtWeChatPath.Text}\"");
            }
            
            // 添加系统清理参数
            if (chkSystemCleanup.IsChecked == true)
            {
                args.Add("--system-clean");
            }

            // 在新窗口中运行CLI命令
            RunCliCommand(string.Join(" ", args));
        }

        // Windows服务管理按钮事件处理
        private void btnInstallService_Click(object sender, RoutedEventArgs e)
        {
            RunCliCommand("service --install");
        }

        private void btnUninstallService_Click(object sender, RoutedEventArgs e)
        {
            RunCliCommand("service --uninstall");
        }

        private void btnStartService_Click(object sender, RoutedEventArgs e)
        {
            RunCliCommand("service --start");
        }

        private void btnStopService_Click(object sender, RoutedEventArgs e)
        {
            RunCliCommand("service --stop");
        }

        // 高级功能按钮事件处理
        private void btnUninstallTool_Click(object sender, RoutedEventArgs e)
        {
            // 显示确认对话框
            var result = System.Windows.MessageBox.Show(
                "警告：此操作将完全卸载并删除微信聊天数据清理工具，包括所有配置和日志文件。\n\n确认要继续吗？",
                "卸载并删除工具",
                System.Windows.MessageBoxButton.YesNo,
                System.Windows.MessageBoxImage.Warning);

            if (result == System.Windows.MessageBoxResult.Yes)
            {
                // 先尝试卸载服务
                RunCliCommand("service --uninstall");
                
                // 显示卸载完成信息
                System.Windows.MessageBox.Show(
                    "工具已完全卸载并删除。",
                    "卸载完成",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Information);
                
                // 关闭应用程序
                Application.Current.Shutdown();
            }
        }

        private void btnViewConfig_Click(object sender, RoutedEventArgs e)
        {
            // 这里可以显示当前配置的详细信息
            System.Windows.MessageBox.Show("此功能将在后续版本中实现。", "提示", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
        }

        private void btnEditConfig_Click(object sender, RoutedEventArgs e)
        {
            // 这里可以打开配置编辑窗口
            System.Windows.MessageBox.Show("此功能将在后续版本中实现。", "提示", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
        }

        private void RunCliCommand(string arguments)
        {
            try
            {
                // 获取当前应用程序的路径
                var exePath = Process.GetCurrentProcess().MainModule?.FileName;
                if (string.IsNullOrEmpty(exePath))
                {
                    System.Windows.MessageBox.Show("无法获取应用程序路径。", "错误", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                    return;
                }

                // 启动命令行窗口并运行CLI命令
                var processInfo = new ProcessStartInfo
                {
                    FileName = exePath,
                    Arguments = arguments,
                    UseShellExecute = true,
                    WindowStyle = ProcessWindowStyle.Normal
                };

                Process.Start(processInfo);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "运行CLI命令时发生错误");
                System.Windows.MessageBox.Show($"运行CLI命令时发生错误: {ex.Message}", "错误", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }

        private string FormatBytes(long bytes)
        {
            string[] suffixes = { "B", "KB", "MB", "GB", "TB" };
            int counter = 0;
            decimal number = bytes;
            while (Math.Round(number / 1024) >= 1)
            {
                number = number / 1024;
                counter++;
            }
            return $"{number:n1} {suffixes[counter]}";
        }
    }
}